using System;

namespace CK.Core;

/// <summary>
/// The attribute of an <see cref="IConfigurableOption{TOwner}"/>. Each level of the configuration specializes it for its
/// kind of owner. It is also the embedded resource attribute that the ordering of the options requires.
/// <para>
/// An option is a configurable package: its <see cref="IConfigurableTypeAttribute.Name"/> is its key in the section of its
/// owner (unique among the options of an owner), its <see cref="IConfigurablePackageAttribute.OptOut"/> says whether it
/// is enabled when the owner's configuration doesn't say (an opt-out option) or only when it says (an opt-in option,
/// the default).
/// </para>
/// </summary>
public interface IConfigurableOptionAttribute : IEmbeddedResourceTypeAttribute, IConfigurablePackageAttribute
{
    /// <summary>
    /// Gets the kind of owner of the options decorated by this attribute: the owner type of the option must be
    /// assignable to it.
    /// </summary>
    Type OwnerKind { get; }
}
