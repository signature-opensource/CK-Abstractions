using System;

namespace CK.Core;

/// <summary>
/// The level of a property of a configuration model (see <see cref="IConfigurationModel"/>): when its value can be set.
/// <see cref="CompileAttribute"/>, <see cref="InitAttribute"/> (the default, written for clarity only) or
/// <see cref="RunAttribute"/>. The readers of the level read this base class. A <c>"$LOCK"</c> lowers a level (an Init
/// value locked to Compile becomes a Compile value), never raises it.
/// <para>
/// <see cref="ConfigurationLevel.Run"/> is the capability of the code of a configurable real object or singleton (see
/// <see cref="IConfigurableTypeAttribute"/>): it supports the change of the value while the application runs. Its setter
/// is thread safe and validates (it throws on an invalid value), and the value is a basic one: a number, a boolean, a
/// string, an enum (by its name), a <see cref="TimeSpan"/> or a <see cref="Guid"/>.
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = true )]
public abstract class ConfigurationLevelAttribute : Attribute
{
    private protected ConfigurationLevelAttribute( ConfigurationLevel level )
    {
        Level = level;
    }

    /// <summary>
    /// Gets the level of the property.
    /// </summary>
    public ConfigurationLevel Level { get; }
}

/// <summary>
/// A <see cref="ConfigurationLevel.Compile"/> property: fixed by the build. The engines read it; the run time gets it from
/// the generated code (it is burnt), never from the host's configuration.
/// </summary>
public sealed class CompileAttribute : ConfigurationLevelAttribute
{
    /// <summary>
    /// Initializes a new <see cref="ConfigurationLevel.Compile"/> declaration.
    /// </summary>
    public CompileAttribute() : base( ConfigurationLevel.Compile ) { }
}

/// <summary>
/// An <see cref="ConfigurationLevel.Init"/> property: read once, when the application starts. This is the default level of
/// a property of a configuration model: this attribute is written for clarity only.
/// </summary>
public sealed class InitAttribute : ConfigurationLevelAttribute
{
    /// <summary>
    /// Initializes a new <see cref="ConfigurationLevel.Init"/> declaration.
    /// </summary>
    public InitAttribute() : base( ConfigurationLevel.Init ) { }
}

/// <summary>
/// A <see cref="ConfigurationLevel.Run"/> property: its value can change while the application runs.
/// </summary>
public sealed class RunAttribute : ConfigurationLevelAttribute
{
    /// <summary>
    /// Initializes a new <see cref="ConfigurationLevel.Run"/> declaration.
    /// </summary>
    public RunAttribute() : base( ConfigurationLevel.Run ) { }
}
