using System;

namespace CK.Core;

/// <summary>
/// Declares a configurable real object (an <see cref="IConfigurableRealObject"/>): a real object that is its own
/// configuration model, configured at the AppContext level. It models the external world that the Apps of an AppContext
/// share (a database server): its section is a root key of the "ckonf.json" of the AppContext
/// (<c>"SqlServer": { "DefaultDatabaseConnectionString": "..." }</c>, next to its <c>"App"</c> or <c>"Apps"</c>), and
/// the same root key in the configuration of each host whose App contains it.
/// <para>
/// The rules (checked by the App builder and the engine):
/// <list type="bullet">
///   <item>The decorated class is an <see cref="IConfigurableRealObject"/>, and such a class carries this attribute: one
///   without the other is an error. The class that is instantiated must be concrete (an abstract one is an error, for
///   now).</item>
///   <item>Its defaults are its property initializers. It has no activation: it applies when its type is in the type set,
///   with its defaults without a section; <c>"X": false</c> is an error.</item>
///   <item>The name is read on the base that declares it (this attribute is inherited): a specialization keeps the name of
///   its base, and declaring the attribute again on it is an error.</item>
///   <item>Its model is its most specialized type in a type set: the only leaf class derived from the decorated one (two
///   leaves are an error). The section is read and validated with the most specialized type of the whole AppContext (the
///   leaves of its Apps must be on one chain of specializations), each host receives the keys of its own type only.</item>
///   <item>The name can't be a structural key of an AppContext (<c>"App"</c>, <c>"Apps"</c>...), nor a structural key of
///   an App or the name of a configurable singleton of an App that holds it (they share the root of the host's
///   configuration).</item>
/// </list>
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Class, AllowMultiple = false, Inherited = true )]
public sealed class ConfigurableRealObjectAttribute : Attribute, IConfigurableTypeAttribute
{
    /// <summary>
    /// Initializes a new configurable real object declaration.
    /// </summary>
    /// <param name="name">The name of its section: a root key of its AppContext.</param>
    public ConfigurableRealObjectAttribute( string name )
    {
        Name = name;
    }

    /// <summary>
    /// Gets the name of the section.
    /// </summary>
    public string Name { get; }
}
