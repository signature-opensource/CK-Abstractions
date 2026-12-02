using System;

namespace CK.Core;

/// <summary>
/// Declares a section of the host's configuration (a root key of an App, outside its parties and its singletons) that the
/// code of this assembly reads: <c>[assembly: ConfigurationHostSection( "CK-Monitoring" )]</c>. The tools read it from the packages
/// of the host (whatever the set of the App: the host project, the packages that a deployment adds) and know the root keys
/// of an App from it.
/// <para>
/// Without <see cref="SchemaUri"/> the section is free JSON. With it, it is described by an external JSON Schema (the
/// schemastore's logging definition for <c>"Logging"</c>, as <see cref="ConfigurationSchemaAttribute"/> does for an opaque
/// property). <see cref="ConfigurationHostSectionAttribute{TModel}"/> describes it with a configuration model.
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Assembly, AllowMultiple = true, Inherited = false )]
public class ConfigurationHostSectionAttribute : Attribute
{
    /// <summary>
    /// Initializes a new host section declaration.
    /// </summary>
    /// <param name="name">The name of the section (a root key of the App).</param>
    public ConfigurationHostSectionAttribute( string name )
    {
        Name = name;
    }

    /// <summary>
    /// Gets the name of the section.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets or sets the URI of the JSON Schema that describes the section (with its fragment when it is a part of a
    /// document). Null for a free JSON section, or when the section has a model (see <see cref="ConfigurationHostSectionAttribute{TModel}"/>).
    /// </summary>
    public string? SchemaUri { get; set; }
}

/// <summary>
/// Declares a section of the host's configuration described by a configuration model (see <see cref="IConfigurationModel"/>):
/// the model must be the one that the code of this assembly reads the section with, never a second description of it.
/// See <see cref="ConfigurationHostSectionAttribute"/>.
/// </summary>
/// <typeparam name="TModel">The configuration model of the section.</typeparam>
[AttributeUsage( AttributeTargets.Assembly, AllowMultiple = true, Inherited = false )]
public sealed class ConfigurationHostSectionAttribute<TModel> : ConfigurationHostSectionAttribute where TModel : class
{
    /// <summary>
    /// Initializes a new host section declaration.
    /// </summary>
    /// <param name="name">The name of the section (a root key of the App).</param>
    public ConfigurationHostSectionAttribute( string name )
        : base( name )
    {
    }
}
