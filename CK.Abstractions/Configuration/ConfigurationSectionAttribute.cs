using System;

namespace CK.Core;

/// <summary>
/// Declares the section of the configuration of an App singleton: a key of the <c>"Singletons"</c> of the App in
/// "ckonf.json" (<c>"Singletons": { "CrisExecutionHost": { "ParallelRunnerCount": 4 } }</c>), at the same path in its
/// host's configuration: its run time code reads <c>"Singletons:CrisExecutionHost"</c>. A singleton has no activation:
/// it applies in every App whose type set holds it, with its defaults without a section. Its configuration is its
/// constructor's configuration model, its properties decorated with <see cref="CompileAttribute"/>,
/// <see cref="InitAttribute"/> or <see cref="RunAttribute"/>, or the singleton itself when it is a configuration model
/// (an <see cref="IConfigurationModel"/>: its own model).
/// </summary>
[AttributeUsage( AttributeTargets.Class, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationSectionAttribute : Attribute, IConfigurationSectionAttribute
{
    /// <summary>
    /// Initializes a new section declaration.
    /// </summary>
    /// <param name="name">The name of the section (a key of the <c>"Singletons"</c> of the App).</param>
    public ConfigurationSectionAttribute( string name )
    {
        Name = name;
    }

    /// <summary>
    /// Gets the name of the section.
    /// </summary>
    public string Name { get; }
}
