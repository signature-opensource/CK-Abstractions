using System;

namespace CK.Core;

/// <summary>
/// Decorates a configuration model: a class that implements <see cref="IConfigurationModel"/>, that remains the only marker
/// of a model. This attribute holds the options of the model.
/// <para>
/// By convention, every model has it, without argument when the default options suit it. A configurable real object and a
/// configurable singleton already have their <see cref="ConfigurableRealObjectAttribute"/> or
/// <see cref="ConfigurableSingletonAttribute"/>: they have this one only for an option. Its absence is not an error (the
/// default options), but it is an error on a class that is not an <see cref="IConfigurationModel"/>.
/// </para>
/// <para>
/// It is inherited: a specialized model has the options of its base, unless it is decorated.
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Class, AllowMultiple = false, Inherited = true )]
public sealed class ConfigurationModelAttribute : Attribute
{
    /// <summary>
    /// Gets or sets how the <c>"Defaults"</c> above the section of the model complete it, wherever the model is read (the
    /// section of a type, a nested model, an entry of a dictionary). A property can differ
    /// (<see cref="ConfigurationDefaultsAttribute"/>). Defaults to <see cref="DefaultsMode.MergeKeyByKey"/>.
    /// </summary>
    public DefaultsMode Defaults { get; set; }
}
