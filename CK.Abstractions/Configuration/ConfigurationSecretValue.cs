using System;

namespace CK.Core;

/// <summary>
/// The value of a secret of a configuration model that is read before the handles are resolved (a configurable real object
/// that the build reads from the configuration files): either the value itself, or the name of the secret of its handle
/// (<c>{ "$SECRET": "&lt;Name&gt;" }</c> or the optional <c>{ "$SECRET?": "&lt;Name&gt;" }</c>, see <see cref="ConfigurationSecret"/>).
/// The consumer resolves a handle when it needs the value, or projects it as a handle. At run time, the handles are
/// resolved: it is a <see cref="Value"/>.
/// <para>
/// The development default of a handle (<see cref="ConfigurationSecret.DevDefaultKey"/>) is never here: only whether it
/// has one (<see cref="HasDevDefault"/>). The default is applied where the configuration is resolved, in development only.
/// </para>
/// <para>
/// A property of this type is a secret: the type says it (<c>public ConfigurationSecretValue? ConnectionString { get;
/// init; }</c>), no attribute is needed.
/// </para>
/// </summary>
public readonly struct ConfigurationSecretValue : IEquatable<ConfigurationSecretValue>
{
    readonly string? _value;
    readonly string? _secretName;
    readonly bool _isOptional;
    readonly bool _hasDevDefault;

    ConfigurationSecretValue( string? value, string? secretName, bool isOptional, bool hasDevDefault )
    {
        _value = value;
        _secretName = secretName;
        _isOptional = isOptional;
        _hasDevDefault = hasDevDefault;
    }

    /// <summary>
    /// Creates a value written in the configuration.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The secret value.</returns>
    public static ConfigurationSecretValue FromValue( string value )
    {
        ArgumentNullException.ThrowIfNull( value );
        return new ConfigurationSecretValue( value, null, false, false );
    }

    /// <summary>
    /// Creates a handle: the name of the secret.
    /// </summary>
    /// <param name="secretName">The name of the secret (see <see cref="ConfigurationSecret.IsValidName(string?)"/>).</param>
    /// <param name="isOptional">True for an optional handle (<see cref="ConfigurationSecret.OptionalHandleKey"/>).</param>
    /// <param name="hasDevDefault">True when the handle has a development default (<see cref="ConfigurationSecret.DevDefaultKey"/>).</param>
    /// <returns>The secret value.</returns>
    public static ConfigurationSecretValue FromHandle( string secretName, bool isOptional = false, bool hasDevDefault = false )
    {
        if( !ConfigurationSecret.IsValidName( secretName ) ) throw new ArgumentException( $"Invalid secret name '{secretName}'.", nameof( secretName ) );
        return new ConfigurationSecretValue( null, secretName, isOptional, hasDevDefault );
    }

    /// <summary>
    /// Gets the value. Null when this is a handle.
    /// </summary>
    public string? Value => _value;

    /// <summary>
    /// Gets the name of the secret. Null when this is a value.
    /// </summary>
    public string? SecretName => _secretName;

    /// <summary>
    /// Gets whether this is an optional handle (<see cref="ConfigurationSecret.OptionalHandleKey"/>): a missing secret
    /// leaves its path absent.
    /// </summary>
    public bool IsOptional => _isOptional;

    /// <summary>
    /// Gets whether this handle has a development default (<see cref="ConfigurationSecret.DevDefaultKey"/>). Its value is
    /// never here.
    /// </summary>
    public bool HasDevDefault => _hasDevDefault;

    /// <summary>
    /// Gets whether this is a handle: the value is the one of the secret <see cref="SecretName"/>.
    /// </summary>
    public bool IsHandle => _secretName != null;

    /// <inheritdoc />
    public bool Equals( ConfigurationSecretValue other ) => _value == other._value && _secretName == other._secretName && _isOptional == other._isOptional && _hasDevDefault == other._hasDevDefault;

    /// <inheritdoc />
    public override bool Equals( object? obj ) => obj is ConfigurationSecretValue v && Equals( v );

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine( _value, _secretName, _isOptional, _hasDevDefault );

    /// <summary>
    /// Gets the handle, or "***" for a value: a secret is never displayed.
    /// </summary>
    /// <returns>A display string.</returns>
    public override string ToString() => _secretName != null
                                            ? $"{{ \"{(_isOptional ? ConfigurationSecret.OptionalHandleKey : ConfigurationSecret.HandleKey)}\": \"{_secretName}\" }}"
                                            : "***";
}
