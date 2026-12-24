using System;
using System.ComponentModel;

namespace CK.Core;

/// <summary>
/// Replaced by <see cref="DefaultsMode.None"/> (<see cref="ConfigurationModelAttribute.Defaults"/> and
/// <see cref="ConfigurationDefaultsAttribute"/>): it can't be used any more.
/// <para>
/// The type remains for the packages that are already compiled with it: the attributes of their models can't be read when
/// it is missing, and the configurator reads the packages of older profiles with a recent CK.Abstractions.
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
[EditorBrowsable( EditorBrowsableState.Never )]
[Obsolete( "Use [ConfigurationModel( Defaults = DefaultsMode.None )] on the model or [ConfigurationDefaults( DefaultsMode.None )] on the property.", error: true )]
public sealed class ConfigurationNoDefaultsAttribute : Attribute
{
}
