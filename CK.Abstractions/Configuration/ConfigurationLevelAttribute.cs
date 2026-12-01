using System;

namespace CK.Core;

/// <summary>
/// The level of a configuration property: <see cref="CompileAttribute"/>, <see cref="InitAttribute"/> (the default,
/// written for clarity only) or <see cref="RunAttribute"/>. The readers of the level read this base class.
/// <list type="bullet">
///   <item>On a property of a configuration model (see <see cref="ConfigurationModelAttribute"/>): when its value can be
///   set. A <c>"$LOCK"</c> lowers it (an Init value locked to Compile becomes a Compile value), never raises it.</item>
///   <item>On a property of a configurable type that carries its configuration (see <see cref="ConfigurationSectionAttribute"/>):
///   the capability of its code. <see cref="ConfigurationLevel.Run"/> means that its code supports its change while the
///   application runs: the setter is thread safe and validates (it throws on an invalid value). The value is a basic one:
///   a number, a boolean, a string, an enum (by its name), a <see cref="TimeSpan"/> or a <see cref="Guid"/>. A property
///   whose type is a class can be decorated too: its own decorated properties are reached through it (its getter must
///   return a stable instance).</item>
/// </list>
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
