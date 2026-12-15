using System;

namespace CK.Core;

/// <summary>
/// Declares that a property of a configuration model (see <see cref="IConfigurationModel"/>) is required in the
/// configuration: a section that doesn't give it (nor a <c>"Defaults"</c> above it, unless the property is
/// <see cref="ConfigurationNoDefaultsAttribute"/>) is an error. This is what the C# <c>required</c> keyword says too, for a
/// model created by its reader; this attribute says it without the C# rule on its creation (a <c>required</c> member must
/// be set by the code that writes <c>new</c>): a model whose instance is created by others than its reader (a configurable
/// real object, that the engine creates before it receives its values) uses it.
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationRequiredAttribute : Attribute
{
}
