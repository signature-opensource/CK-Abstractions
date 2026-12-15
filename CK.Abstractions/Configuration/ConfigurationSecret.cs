using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json;

namespace CK.Core;

/// <summary>
/// The secrets of the configuration. A secret is never written in a configuration file: its place holds a handle, the
/// name of the secret, that the host resolves when it starts:
/// <code>
/// "ClientSecret": { "$SECRET": "Duende:ClientSecret" }
/// </code>
/// In the flattened configuration, a handle is the key <c>"&lt;path&gt;:$SECRET"</c> whose value is the name: the
/// projections carry it like any other value. Its value is the configuration key <c>"Secrets:&lt;Name&gt;"</c>, read from
/// any source of the host (environment variables, a vault, a folder of secrets: <see cref="TryReadDirectory"/>); in
/// development, the <see cref="DevFileName"/> file of the solution's "#Dev" folder holds them.
/// <para>
/// A secret of the Compile level (a <c>[Compile]</c> property, a <c>"$LOCK"</c> to Compile) is resolved by the build and
/// its value is burnt in the binary: whoever has the binary has the secret, and changing it needs a build. The build of
/// a deployment reads it from the folder of secrets named by the "CK_SECRETS_DIRECTORY" environment variable.
/// </para>
/// <para>
/// A name is a configuration path: segments separated by ':' made of letters, digits, '_' and '-' (an environment variable
/// can name it: "Secrets__Duende__ClientSecret").
/// </para>
/// <para>
/// An optional handle (<see cref="OptionalHandleKey"/>, <c>{ "$SECRET?": "Enlist:Worker2" }</c>) names a secret that may be
/// missing: its path is then absent (as if nothing were configured there), the feature behaves as when it is not
/// configured (a one-time enlistment ticket, an optional activation).
/// </para>
/// <para>
/// A handle may have a development default (<see cref="DevDefaultKey"/>,
/// <c>{ "$SECRET": "Duende:ClientSecret", "$DEV_DEFAULT": "secret" }</c>): a known, risk-free value (a public test secret,
/// an Integrated Security connection string) that the development uses when no source gives the secret, so that a fresh
/// clone runs without its "#Dev/Secrets.json". It is used where this file is read only (the development host and the
/// development build); a deployment never uses it (the secret stays required) and its build removes it from what it
/// writes. Never a real secret: it is in clear in a committed file. A <see cref="ConfigurationSecretValue"/> property may
/// declare a template of it (<see cref="ConfigurationDevDefaultAttribute"/>): the builder writes it for a handle that has
/// none.
/// </para>
/// <para>
/// In the configuration of a solution, the name of a handle is usually automatic (<see cref="AutoName"/>,
/// <c>{ "$SECRET": "(auto)" }</c>): the builder replaces it by the name that <see cref="TryGetAutomaticName"/> derives from
/// the environment, the domain and the path of the property, unique on a machine. A chosen name shares a secret between
/// properties. Whether a secret may be missing is the code's decision, not the configuration's: the builder writes the
/// optional handle for a nullable property (<c>ConfigurationSecretValue?</c>), the required one otherwise; a solution's
/// configuration writes <see cref="HandleKey"/> only.
/// </para>
/// </summary>
public static class ConfigurationSecret
{
    /// <summary>
    /// The key of a handle: <c>{ "$SECRET": "&lt;Name&gt;" }</c>.
    /// </summary>
    public const string HandleKey = "$SECRET";

    /// <summary>
    /// The key of an optional handle: <c>{ "$SECRET?": "&lt;Name&gt;" }</c>. A missing secret leaves its path absent.
    /// </summary>
    public const string OptionalHandleKey = "$SECRET?";

    /// <summary>
    /// The key of the development default of a handle: <c>{ "$SECRET": "&lt;Name&gt;", "$DEV_DEFAULT": "&lt;value&gt;" }</c>.
    /// The lowest priority: any source that gives the secret wins.
    /// </summary>
    public const string DevDefaultKey = "$DEV_DEFAULT";

    /// <summary>
    /// The automatic name of a handle: <c>{ "$SECRET": "(auto)" }</c>. It is not a valid name: the builder replaces it by
    /// the name that <see cref="TryGetAutomaticName"/> derives from the place of the handle.
    /// </summary>
    public const string AutoName = "(auto)";

    /// <summary>
    /// The configuration section that holds the values of the secrets, by name.
    /// </summary>
    public const string SectionName = "Secrets";

    /// <summary>
    /// The file of the solution's "#Dev" folder that holds the secrets of the development: its root is the content of
    /// the <see cref="SectionName"/> section (<c>{ "Duende": { "ClientSecret": "..." } }</c>).
    /// </summary>
    public const string DevFileName = "Secrets.json";

    /// <summary>
    /// Gets whether a name of secret is valid: segments separated by ':' made of letters, digits, '_' and '-'.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <returns>True when the name is valid.</returns>
    public static bool IsValidName( [NotNullWhen( true )] string? name )
    {
        if( string.IsNullOrEmpty( name ) ) return false;
        foreach( var segment in name.Split( ':' ) )
        {
            if( segment.Length == 0 ) return false;
            foreach( var c in segment )
            {
                if( !char.IsAsciiLetterOrDigit( c ) && c != '_' && c != '-' ) return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Gets whether a name of handle is the automatic one (<see cref="AutoName"/>, case insensitive).
    /// </summary>
    /// <param name="name">The name of the handle.</param>
    /// <returns>True when the name is <see cref="AutoName"/>.</returns>
    public static bool IsAutoName( [NotNullWhen( true )] string? name ) => string.Equals( name, AutoName, StringComparison.OrdinalIgnoreCase );

    /// <summary>
    /// Gets the automatic name of a secret (<see cref="AutoName"/>): the environment, the parts of the domain, then the
    /// path of the property in the configuration of the solution without its first "AppContexts":
    /// <c>"Dev:Sample:Auth3:Control:SqlServer:Databases:histoDB:ConnectionString"</c>. The environment comes first: the
    /// secrets of an environment share a prefix (what its vault holds). A '$' is dropped (the name of an App), another
    /// character that a name can't hold becomes '_'.
    /// </summary>
    /// <param name="environment">The environment ("Dev" for the development, "Production", "Staging"...).</param>
    /// <param name="domain">The domain ('/' separated: "Sample/Auth3"), null when there is none.</param>
    /// <param name="path">The path of the property in the configuration of the solution (':' separated).</param>
    /// <param name="name">The automatic name.</param>
    /// <returns>True on success, false when the parts give no valid name (an empty part).</returns>
    public static bool TryGetAutomaticName( string environment, string? domain, string path, [NotNullWhen( true )] out string? name )
    {
        var parts = new List<string> { environment };
        if( !string.IsNullOrEmpty( domain ) ) parts.AddRange( domain.Split( '/' ) );
        var segments = path.Split( ':' );
        int start = segments.Length > 1 && segments[0].Equals( "AppContexts", StringComparison.OrdinalIgnoreCase ) ? 1 : 0;
        for( int i = start; i < segments.Length; ++i ) parts.Add( segments[i] );
        var b = new System.Text.StringBuilder();
        foreach( var p in parts )
        {
            if( b.Length > 0 ) b.Append( ':' );
            foreach( var c in p )
            {
                if( c == '$' ) continue;
                b.Append( char.IsAsciiLetterOrDigit( c ) || c == '_' || c == '-' ? c : '_' );
            }
        }
        name = b.ToString();
        if( IsValidName( name ) ) return true;
        name = null;
        return false;
    }

    /// <summary>
    /// Expands a template of development default (<see cref="ConfigurationDevDefaultAttribute"/>): <c>{Domain}</c> (its '/'
    /// become '_'), <c>{AppContext}</c>, <c>{App}</c> (without its '$') and <c>{Entry}</c> (the key of the dictionary entry
    /// that holds the property), case insensitive. A placeholder without value and any other <c>{...}</c> are left as is: the
    /// placeholders of a template of the configuration (<c>{Name}</c>, <c>{Index}</c>) are replaced when it is instantiated.
    /// </summary>
    /// <param name="template">The template.</param>
    /// <param name="domain">The domain ('/' separated), if any.</param>
    /// <param name="appContext">The name of the AppContext, if any.</param>
    /// <param name="app">The name of the App, if any.</param>
    /// <param name="entry">The key of the dictionary entry that holds the property, if any.</param>
    /// <returns>The expanded value.</returns>
    public static string ExpandDevDefault( string template, string? domain, string? appContext, string? app, string? entry )
    {
        var r = template;
        if( domain != null ) r = Replace( r, "{Domain}", domain.Replace( '/', '_' ) );
        if( appContext != null ) r = Replace( r, "{AppContext}", appContext );
        if( app != null ) r = Replace( r, "{App}", app.Replace( "$", "" ) );
        if( entry != null ) r = Replace( r, "{Entry}", entry );
        return r;

        static string Replace( string s, string placeholder, string value ) => s.Replace( placeholder, value, StringComparison.OrdinalIgnoreCase );
    }

    /// <summary>
    /// Gets whether a configuration key is the key of a handle (<see cref="HandleKey"/> or <see cref="OptionalHandleKey"/>).
    /// </summary>
    /// <param name="key">The key (the last segment of a path).</param>
    /// <param name="isOptional">True for an optional handle.</param>
    /// <returns>True when the key is the key of a handle.</returns>
    public static bool IsHandleKey( string key, out bool isOptional )
    {
        isOptional = key.Equals( OptionalHandleKey, StringComparison.OrdinalIgnoreCase );
        return isOptional || key.Equals( HandleKey, StringComparison.OrdinalIgnoreCase );
    }

    /// <summary>
    /// Gets whether a configuration key is the key of the development default of a handle (<see cref="DevDefaultKey"/>).
    /// </summary>
    /// <param name="key">The key (the last segment of a path).</param>
    /// <returns>True when the key is <see cref="DevDefaultKey"/>.</returns>
    public static bool IsDevDefaultKey( string key ) => key.Equals( DevDefaultKey, StringComparison.OrdinalIgnoreCase );

    /// <summary>
    /// Gets whether a path of the flattened configuration is the development default of a handle
    /// (<c>"&lt;path&gt;:$DEV_DEFAULT"</c>).
    /// </summary>
    /// <param name="path">The configuration path.</param>
    /// <param name="valuePath">The path of the value that the handle replaces.</param>
    /// <returns>True when the path is a development default.</returns>
    public static bool IsDevDefaultPath( string path, [NotNullWhen( true )] out string? valuePath )
    {
        var i = path.LastIndexOf( ':' );
        if( i > 0 && IsDevDefaultKey( path[(i + 1)..] ) )
        {
            valuePath = path[..i];
            return true;
        }
        valuePath = null;
        return false;
    }

    /// <summary>
    /// Gets whether a path of the flattened configuration is a handle (<c>"&lt;path&gt;:$SECRET"</c> or
    /// <c>"&lt;path&gt;:$SECRET?"</c>).
    /// </summary>
    /// <param name="path">The configuration path.</param>
    /// <param name="valuePath">The path of the value that the handle replaces.</param>
    /// <returns>True when the path is a handle.</returns>
    public static bool IsHandlePath( string path, [NotNullWhen( true )] out string? valuePath ) => IsHandlePath( path, out valuePath, out _ );

    /// <summary>
    /// Gets whether a path of the flattened configuration is a handle (<c>"&lt;path&gt;:$SECRET"</c> or
    /// <c>"&lt;path&gt;:$SECRET?"</c>).
    /// </summary>
    /// <param name="path">The configuration path.</param>
    /// <param name="valuePath">The path of the value that the handle replaces.</param>
    /// <param name="isOptional">True for an optional handle.</param>
    /// <returns>True when the path is a handle.</returns>
    public static bool IsHandlePath( string path, [NotNullWhen( true )] out string? valuePath, out bool isOptional )
    {
        var i = path.LastIndexOf( ':' );
        if( i > 0 && IsHandleKey( path[(i + 1)..], out isOptional ) )
        {
            valuePath = path[..i];
            return true;
        }
        valuePath = null;
        isOptional = false;
        return false;
    }

    /// <summary>
    /// Reads a file of secrets (see <see cref="DevFileName"/>): a JSON object (comments and trailing commas are allowed)
    /// whose members are flattened into names (<c>{ "Duende": { "ClientSecret": "..." } }</c> is "Duende:ClientSecret").
    /// The values are strings, numbers or booleans. A missing file is an empty set.
    /// </summary>
    /// <param name="filePath">The path of the file.</param>
    /// <param name="secrets">The secrets by name (case insensitive).</param>
    /// <param name="error">The error when the file is invalid.</param>
    /// <returns>True on success, false when the file is invalid.</returns>
    public static bool TryReadFile( string filePath, out IReadOnlyDictionary<string, string> secrets, [NotNullWhen( false )] out string? error )
    {
        var result = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
        secrets = result;
        error = null;
        if( !File.Exists( filePath ) ) return true;
        try
        {
            using var doc = JsonDocument.Parse( File.ReadAllText( filePath ),
                                                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true } );
            if( doc.RootElement.ValueKind != JsonValueKind.Object )
            {
                error = $"'{filePath}' must be a JSON object.";
                return false;
            }
            return Flatten( doc.RootElement, null, result, filePath, ref error );
        }
        catch( Exception ex ) when( ex is JsonException or IOException or UnauthorizedAccessException )
        {
            error = $"Unable to read '{filePath}': {ex.Message}";
            return false;
        }

        static bool Flatten( JsonElement o, string? prefix, Dictionary<string, string> result, string filePath, ref string? error )
        {
            foreach( var p in o.EnumerateObject() )
            {
                var name = prefix == null ? p.Name : $"{prefix}:{p.Name}";
                switch( p.Value.ValueKind )
                {
                    case JsonValueKind.Object:
                        if( !Flatten( p.Value, name, result, filePath, ref error ) ) return false;
                        break;
                    case JsonValueKind.String:
                    case JsonValueKind.Number:
                    case JsonValueKind.True:
                    case JsonValueKind.False:
                        if( !IsValidName( name ) )
                        {
                            error = $"Invalid secret name '{name}' in '{filePath}': segments separated by ':' made of letters, digits, '_' and '-' are expected.";
                            return false;
                        }
                        result[name] = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString()! : p.Value.GetRawText();
                        break;
                    default:
                        error = $"Invalid value of '{name}' in '{filePath}': a secret is a string, a number or a boolean.";
                        return false;
                }
            }
            return true;
        }
    }

    /// <summary>
    /// Reads a folder of secrets (a mounted secret volume, the credentials of a systemd unit): each file is a secret named
    /// after it, "__" separating the segments of the name (as in an environment variable: "Enlist__Worker2" is the secret
    /// "Enlist:Worker2"), its value is its content without one final line break. The files whose name starts with a '.'
    /// are ignored (the "..data" of a Kubernetes volume), so are the sub folders. A missing folder, an invalid name, an
    /// empty value are errors.
    /// </summary>
    /// <param name="folderPath">The path of the folder.</param>
    /// <param name="secrets">The secrets by name (case insensitive).</param>
    /// <param name="error">The error when the folder is invalid.</param>
    /// <returns>True on success, false when the folder is missing or invalid.</returns>
    public static bool TryReadDirectory( string folderPath, out IReadOnlyDictionary<string, string> secrets, [NotNullWhen( false )] out string? error )
    {
        var result = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );
        secrets = result;
        error = null;
        if( !Directory.Exists( folderPath ) )
        {
            error = $"The folder of secrets '{folderPath}' doesn't exist.";
            return false;
        }
        try
        {
            var files = Directory.GetFiles( folderPath );
            Array.Sort( files, StringComparer.Ordinal );
            foreach( var file in files )
            {
                var fileName = Path.GetFileName( file );
                if( fileName.StartsWith( '.' ) ) continue;
                var name = fileName.Replace( "__", ":" );
                if( !IsValidName( name ) )
                {
                    error = $"Invalid secret file '{fileName}' in '{folderPath}': its name is the name of the secret, segments separated by \"__\" made of letters, digits, '_' and '-'.";
                    return false;
                }
                var value = File.ReadAllText( file );
                if( value.EndsWith( "\r\n", StringComparison.Ordinal ) ) value = value[..^2];
                else if( value.EndsWith( '\n' ) ) value = value[..^1];
                if( value.Length == 0 )
                {
                    error = $"The secret file '{fileName}' in '{folderPath}' is empty.";
                    return false;
                }
                result[name] = value;
            }
            return true;
        }
        catch( Exception ex ) when( ex is IOException or UnauthorizedAccessException )
        {
            error = $"Unable to read the folder of secrets '{folderPath}': {ex.Message}";
            return false;
        }
    }
}
