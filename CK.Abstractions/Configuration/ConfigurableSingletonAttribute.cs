using System;

namespace CK.Core;

/// <summary>
/// Declares a configurable singleton (an <see cref="IConfigurableSingletonAutoService"/>): a singleton auto service that is
/// its own configuration model, configured at the App level. Its section is a root key of its App in "ckonf.json"
/// (<c>"CrisExecutionHost": { "ParallelRunnerCount": 4 }</c>), and the same root key in the configuration of the host.
/// <para>
/// The rules (checked by the App builder and the engine):
/// <list type="bullet">
///   <item>The decorated class is an <see cref="IConfigurableSingletonAutoService"/>, and such a class carries this
///   attribute: one without the other is an error.</item>
///   <item>Its defaults are its property initializers. It has no activation: it applies when its type is in the type set
///   of the App, with its defaults without a section; <c>"X": false</c> is an error.</item>
///   <item>The name is read on the base that declares it (this attribute is inherited): a specialization keeps the name of
///   its base, and declaring the attribute again on it is an error.</item>
///   <item>Its model is its most specialized type in the type set of the App: the only leaf class derived from the
///   decorated one (two leaves are an error). The App has one instance, of this type.</item>
///   <item>The name can't be a structural key of an App nor the name of another configurable type of the App (a
///   configurable real object included: they share the root of the host's configuration).</item>
/// </list>
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Class, AllowMultiple = false, Inherited = true )]
public sealed class ConfigurableSingletonAttribute : Attribute, IConfigurableTypeAttribute
{
    /// <summary>
    /// Initializes a new configurable singleton declaration.
    /// </summary>
    /// <param name="name">The name of its section: a root key of its App.</param>
    public ConfigurableSingletonAttribute( string name )
    {
        Name = name;
    }

    /// <summary>
    /// Gets the name of the section.
    /// </summary>
    public string Name { get; }
}
