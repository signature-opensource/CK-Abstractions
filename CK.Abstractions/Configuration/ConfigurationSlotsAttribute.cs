using System;

namespace CK.Core;

/// <summary>
/// Declares the slots of a configuration model (see <see cref="IConfigurationModel"/>): the decorated property receives the
/// keys of the model's section that the model doesn't describe, instead of their being unknown keys. Its type is the
/// <c>ConfigurationSlots</c> of CK.ConfigurationModel (by key, case insensitive): a slot is <c>true</c>, <c>false</c> or a
/// section.
/// <para>
/// A slot is filled by a configurable type (see <see cref="IConfigurableTypeAttribute"/>) whose
/// <see cref="IConfigurableTypeAttribute.SlotKind"/> is one of the <see cref="Kinds"/>, by its
/// <see cref="IConfigurableTypeAttribute.SlotKey"/>: the section of a slot is read with the model of that type. The model
/// that declares the slots doesn't read them: their owner does (a party reads its features). Any reader can check them
/// without knowing the owner: a key is the key of a configurable type of the set whose kind is one of the slot's.
/// </para>
/// <para>
/// A model has at most one slots property, and no slots with entries (see <see cref="ConfigurationEntriesAttribute"/>).
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationSlotsAttribute : Attribute
{
    /// <summary>
    /// Initializes a new slots declaration.
    /// </summary>
    /// <param name="kinds">The kinds of the configurable types that fill the slots (see <see cref="IConfigurableTypeAttribute.SlotKind"/>).</param>
    public ConfigurationSlotsAttribute( params string[] kinds )
    {
        Kinds = kinds;
    }

    /// <summary>
    /// Gets the kinds of the configurable types that fill the slots.
    /// </summary>
    public string[] Kinds { get; }
}
