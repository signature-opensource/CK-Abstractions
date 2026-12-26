using System;

namespace CK.Core;

/// <summary>
/// Declares that a property of a configuration model (see <see cref="IConfigurationModel"/>) is written by the build, never
/// by the configuration: an engine computes its value and burns it (<see cref="CompiledConfiguration"/>) in the section of
/// the model, where the run time reads it like any other value. The build refuses a configuration that writes it, and the
/// tools don't show it. It is a <see cref="CompileAttribute"/> property.
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationBuildOutputAttribute : Attribute
{
}
