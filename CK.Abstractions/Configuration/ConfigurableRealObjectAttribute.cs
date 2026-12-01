using System;

namespace CK.Core;

/// <summary>
/// Declares a configurable real object: a real object (<see cref="IRealObject"/>) that is its own configuration model
/// (<see cref="IConfigurationModel"/>), configured at the AppContext level. It models the external world that the Apps of
/// an AppContext share (a database server): its section is a key of the <c>"RealObjects"</c> at the root of the "ckonf.json"
/// of the AppContext (<c>"RealObjects": { "SqlServer": { … } }</c>), and the same path (<c>"RealObjects:SqlServer"</c>) in
/// the configuration of each host whose App contains it.
/// <para>
/// The rules (checked by the App builder and the engine):
/// <list type="bullet">
///   <item>The decorated class is a real object and a configuration model; the class that is instantiated must be concrete
///   (an abstract one is an error, for now).</item>
///   <item>Its defaults are its property initializers. It has no activation: it applies when its type is in the type set,
///   with its defaults without a section; <c>"X": false</c> is an error.</item>
///   <item>The name is read on the base that declares it (this attribute is inherited): a specialization keeps the name of
///   its base, and declaring the attribute again on it is an error.</item>
///   <item>Its model is its most specialized type in a type set: the only leaf class derived from the decorated one (two
///   leaves are an error). The section is read and validated with the most specialized type of the whole AppContext (the
///   leaves of its Apps must be on one chain of specializations), each host receives the keys of its own type only.</item>
/// </list>
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Class, AllowMultiple = false, Inherited = true )]
public sealed class ConfigurableRealObjectAttribute : Attribute, IConfigurationSectionAttribute
{
    /// <summary>
    /// Initializes a new configurable real object declaration.
    /// </summary>
    /// <param name="name">The name of its section (a key of the <c>"RealObjects"</c> of the AppContext).</param>
    public ConfigurableRealObjectAttribute( string name )
    {
        Name = name;
    }

    /// <summary>
    /// Gets the name of the section.
    /// </summary>
    public string Name { get; }
}
