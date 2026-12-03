using System;

namespace CK.Core;

/// <summary>
/// Declares the section kinds of a configuration model (see <see cref="IConfigurationModel"/>): the section of the model is
/// a section of these kinds ("Party", "Local"...), it holds the sections of the configurable types whose
/// <see cref="IConfigurableTypeAttribute.ParentSectionKind"/> is one of them. The decorated property receives these keys
/// (its slots: the keys of the model's section that the model doesn't describe, instead of their being unknown keys). Its
/// type is the <c>ConfigurationSlots</c> of CK.ConfigurationReader (by key, case insensitive): a slot is <c>true</c>,
/// <c>false</c> or a section.
/// <para>
/// A slot is the section of a configurable type (see <see cref="IConfigurableTypeAttribute"/>) whose
/// <see cref="IConfigurableTypeAttribute.ParentSectionKind"/> is one of the <see cref="Kinds"/>, at its
/// <see cref="IConfigurableTypeAttribute.SectionKey"/>: it is read with the model of that type. The model that declares
/// the kinds doesn't read its slots: their owner does (a party reads its features). Any reader can check them without
/// knowing the owner: a key is the section key of a configurable type of the set whose parent section kind is one of the
/// model's.
/// </para>
/// <para>
/// A model has at most one slots property, and no slots with entries (see <see cref="ConfigurationEntriesAttribute"/>).
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationSectionKindsAttribute : Attribute
{
    /// <summary>
    /// Initializes a new section kinds declaration.
    /// </summary>
    /// <param name="kinds">The section kinds of the model (see <see cref="IConfigurableTypeAttribute.ParentSectionKind"/>).</param>
    public ConfigurationSectionKindsAttribute( params string[] kinds )
    {
        Kinds = kinds;
    }

    /// <summary>
    /// Gets the section kinds of the model.
    /// </summary>
    public string[] Kinds { get; }
}
