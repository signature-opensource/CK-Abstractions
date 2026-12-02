using System;

namespace CK.Core;

/// <summary>
/// Declares that a property of a configuration model (see <see cref="IConfigurationModel"/>) is read on the
/// owner's own section only, never from the <c>"Defaults"</c> above it: an identity (a name, an address), a structure, or
/// a setting that must be configured on each section (a security setting: its trust anchors, its keys...). A value in a
/// <c>"Defaults"</c> above the section is an error, not silently ignored. Without it, a property is looked up in the
/// <c>"Defaults"</c> of the ancestors of its section (the nearest wins).
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationNoDefaultsAttribute : Attribute
{
}
