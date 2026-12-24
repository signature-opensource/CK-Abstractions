using System;

namespace CK.Core;

/// <summary>
/// Declares how the <c>"Defaults"</c> above a section complete one property of its configuration model, when it is not the
/// <see cref="ConfigurationModelAttribute.Defaults"/> of the model: a value that a <c>"Defaults"</c> can give in a
/// <see cref="DefaultsMode.None"/> model, an identity in a <see cref="DefaultsMode.MergeKeyByKey"/> one.
/// <para>
/// It is an error on a property of a <see cref="DefaultsMode.Nearest"/> model (its section is taken whole) and on the slots
/// of a model (see <see cref="ConfigurationSectionKindsAttribute"/>: each one has its own <c>"Defaults"</c>).
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationDefaultsAttribute : Attribute
{
    /// <summary>
    /// Initializes a new <see cref="ConfigurationDefaultsAttribute"/>.
    /// </summary>
    /// <param name="mode">How the <c>"Defaults"</c> complete the property.</param>
    public ConfigurationDefaultsAttribute( DefaultsMode mode )
    {
        Mode = mode;
    }

    /// <summary>
    /// Gets how the <c>"Defaults"</c> complete the property.
    /// </summary>
    public DefaultsMode Mode { get; }
}
