using System;

namespace CK.Core;

/// <summary>
/// Declares that a list of strings of a configuration model (see <see cref="IConfigurationModel"/>) holds type names: an
/// assembly qualified name (<c>"Acme.IOrderCommand, Acme"</c>), the glob of an assembly (<c>"*, Acme"</c>) or a name
/// without a comma. Such a name has a comma: a list written as a string is one entry, never a comma separated list as a
/// list of values is (<c>"Types": "*, Acme"</c> is <c>[ "*, Acme" ]</c>). The tools know that its items are type names
/// (the JSON Schema of the model marks them: <c>x-ck-format: "typeName"</c>).
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationTypeNamesAttribute : Attribute
{
}
