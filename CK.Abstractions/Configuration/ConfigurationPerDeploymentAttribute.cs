using System;

namespace CK.Core;

/// <summary>
/// Declares that values of the section of a configurable type (see <see cref="IConfigurablePackageAttribute"/>) are "per
/// deployment": an address, a public URL... Each deployment of a solution (a folder of its "Deployment/" folder, an overlay
/// of its central configuration) must write them itself: inheriting them from the development configuration, or from
/// another deployment, is a build error.
/// <para>
/// On a property of a configuration model (see <see cref="IConfigurationModel"/>), it has no path: the property
/// is written by each deployment wherever its model is read, its path is derived from the model.
/// </para>
/// <para>
/// On a configurable type, it restricts its section by where it is, as <see cref="ConfigurationLockAttribute"/> does:
/// the <see cref="Path"/> starts with the kind of the anchors (the kinds that the builder contributors declare), the rest
/// is relative to the section of the type, and may contain the patterns of the configuration paths (<c>*</c> for any
/// member, <c>[*]</c> for any item).
/// </para>
/// <para>
/// On an assembly, it is declared by the builder contributor that declares the anchors: the path is the kind of the
/// anchors, then the path in the anchor itself, not in the section of a type:
/// <c>[assembly: ConfigurationPerDeployment( "Remote:Address" )]</c> (AppIdentity: the address of a remote party). The
/// App builder reads it on the assemblies of its contributors.
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Assembly | AttributeTargets.Property, AllowMultiple = true, Inherited = false )]
public sealed class ConfigurationPerDeploymentAttribute : Attribute
{
    /// <summary>
    /// Initializes a new "per deployment" declaration.
    /// </summary>
    /// <param name="path">The kind of the anchors, then the path in the section of the type, or in the anchor for an assembly (':' separated).</param>
    public ConfigurationPerDeploymentAttribute( string path )
    {
        Path = path;
    }

    /// <summary>
    /// Initializes a new "per deployment" declaration on a property of a configuration model.
    /// </summary>
    public ConfigurationPerDeploymentAttribute()
    {
        Path = string.Empty;
    }

    /// <summary>
    /// Gets the kind of the anchors, then the path in the section of the type, or in the anchor for an assembly (':' separated).
    /// Empty on a property of a configuration model.
    /// </summary>
    public string Path { get; }
}
