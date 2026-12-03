namespace CK.Core;

/// <summary>
/// This interface must be implemented by the attributes that make a type a configurable type: the configuration names
/// it (its <see cref="Name"/> is the key of its section) and configures it. The configurable types are:
/// <list type="bullet">
///     <item>
///     the two core kinds, that have no activation: a configurable real object (<see cref="ConfigurableRealObjectAttribute"/>,
///     configured by its AppContext) and a configurable singleton (<see cref="ConfigurableSingletonAttribute"/>,
///     configured by its App);
///     </item>
///     <item>
///     the configurable packages (<see cref="IConfigurablePackageAttribute"/>), that the configuration also switches
///     (opt-in or opt-out): the configurable types of the levels that a component defines below an App (the features of
///     a party, the features of a client, their options).
///     </item>
/// </list>
/// <para>
/// The <see cref="Name"/> is an alias of the type <b>in the configuration only</b>: it is never a reference to the type
/// in a relation (Requires, RequiredBy, etc.), nor a type name in an export or an import. The types drive: a name is
/// valid only when its type is a member of the configured set, the name never brings its type in.
/// </para>
/// <para>
/// Rules that the engine checks:
/// <list type="bullet">
///     <item>A type has at most one configurable type attribute.</item>
///     <item>
///     A name is an identifier (letters, digits and dots, starting with a letter), compared case insensitively.
///     It is unique in its scope: the root of an AppContext for its configurable real objects, the root of an App for
///     its configurable singletons, and for the configurable packages the scopes (a party, a client, the section of an
///     owner, etc.) that the engine of the model that defines them defines and checks.
///     </item>
/// </list>
/// </para>
/// </summary>
public interface IConfigurableTypeAttribute
{
    /// <summary>
    /// Gets the configuration name of the decorated type: the key of its section in its scope.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the section kind of the parent of the section of the decorated type (see <see cref="ConfigurationSectionKindsAttribute"/>):
    /// the configuration of a component is a slot of its owner's model ("Local" for a feature of a local party). Null by
    /// default: a configurable real object, a configurable singleton or an option fills no slot.
    /// </summary>
    string? ParentSectionKind => null;

    /// <summary>
    /// Gets the key of the section of the decorated type in its parent section. Defaults to the <see cref="Name"/> (a level may derive another one:
    /// the Remote side of an asymmetric feature of a party is "{Name}Remote").
    /// </summary>
    string SectionKey => Name;
}
