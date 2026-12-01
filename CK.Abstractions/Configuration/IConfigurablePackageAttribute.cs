namespace CK.Core;

/// <summary>
/// This interface must be implemented by the attributes that make a package (a concrete <see cref="IResourceGroup"/>) a
/// configurable type that the configuration also switches: a configurable package is opt-in, or opt-out when its
/// <see cref="OptOut"/> is true. The levels of the configuration that a component defines below an App have such types:
/// the features of a party, the features of a client, their options (see <see cref="IConfigurableOptionAttribute"/>).
/// <para>
/// Rules that the engine checks (with the ones of <see cref="IConfigurableTypeAttribute"/>):
/// <list type="bullet">
///     <item>A decorated type must be a package: not an abstraction and an <see cref="IResourceGroup"/>.</item>
///     <item>
///     The attribute is read on the decorated type only (not on its base classes): each configurable package declares
///     its name explicitly, the name is a contract of the configuration that must not depend on a type name.
///     </item>
///     <item>
///     The optionality of a configurable package is its <see cref="OptOut"/>: this attribute is an
///     <see cref="IOptionalResourceGroupAttribute"/> that is optional when the package is opt-in
///     (an implementation must not override <see cref="IOptionalResourceGroupAttribute.IsOptional"/>).
///     </item>
/// </list>
/// </para>
/// </summary>
public interface IConfigurablePackageAttribute : IConfigurableTypeAttribute, IOptionalResourceGroupAttribute
{
    /// <summary>
    /// Gets whether the decorated package is opt-out: a member of a set by default, on unless the configuration says
    /// <c>"X": false</c> (<c>"X": true</c> is redundant: a warning).
    /// <para>
    /// False by default: an opt-in package is a member of a set only when it is rooted (declared by the set or required by
    /// a member), off unless the configuration says <c>"X": {}</c> or <c>"X": true</c> (<c>"X": false</c> is redundant:
    /// a warning). Only the attributes whose packages can be opt-out expose it (an always opt-in kind keeps this default).
    /// </para>
    /// </summary>
    bool OptOut => false;

    /// <summary>
    /// Gets whether the package is opt-in (<see cref="OptOut"/> is false): the optionality of a configurable package is
    /// its <see cref="OptOut"/>.
    /// </summary>
    bool IOptionalResourceGroupAttribute.IsOptional => !OptOut;
}
