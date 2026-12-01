namespace CK.Core;

/// <summary>
/// Names the section of the configuration of a type that has no activation: an App singleton
/// (<see cref="ConfigurationSectionAttribute"/>, a key of the <c>"Singletons"</c> of an App) or a configurable real object
/// (<see cref="ConfigurableRealObjectAttribute"/>, a key of the <c>"RealObjects"</c> of an AppContext). The level of the
/// section comes from the kind of the attribute.
/// </summary>
public interface IConfigurationSectionAttribute
{
    /// <summary>
    /// Gets the name of the section: its key under the structural key of its level.
    /// </summary>
    string Name { get; }
}
