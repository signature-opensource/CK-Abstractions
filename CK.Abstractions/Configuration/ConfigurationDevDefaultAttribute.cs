using System;

namespace CK.Core;

/// <summary>
/// Declares the template of the development default of a secret (see <see cref="ConfigurationSecret.DevDefaultKey"/>) on a
/// <see cref="ConfigurationSecretValue"/> property of a configuration model: the builder of the development writes it,
/// expanded (<see cref="ConfigurationSecret.ExpandDevDefault"/>), for a handle that has no <c>"$DEV_DEFAULT"</c>. A
/// deployment never uses a development default.
/// <para>
/// Its placeholders: <c>{Domain}</c> (the domain of the solution, its '/' become '_'), <c>{AppContext}</c>, <c>{App}</c> and
/// <c>{Entry}</c> (the key of the dictionary entry that holds the property). The placeholders of a template of the
/// configuration (<c>{Name}</c>, <c>{Index}</c> of a fleet App) are kept: they are replaced for each instance.
/// </para>
/// <para>
/// Like any development default, it must be a known, risk-free value (an Integrated Security connection string to a
/// local server): it is in clear in the code.
/// <code>
/// [ConfigurationRequired]
/// [ConfigurationDevDefault( "Server=.;Database={Domain}_{AppContext};Integrated Security=True;TrustServerCertificate=true" )]
/// public ConfigurationSecretValue DefaultDatabaseConnectionString { get; init; }
/// </code>
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationDevDefaultAttribute : Attribute
{
    /// <summary>
    /// Initializes a new template of development default.
    /// </summary>
    /// <param name="template">The template of the development default.</param>
    public ConfigurationDevDefaultAttribute( string template )
    {
        Template = template;
    }

    /// <summary>
    /// Gets the template of the development default.
    /// </summary>
    public string Template { get; }
}
