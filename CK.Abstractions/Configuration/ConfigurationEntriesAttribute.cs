using System;

namespace CK.Core;

/// <summary>
/// Declares the entries of a configuration model (see <see cref="IConfigurationModel"/>): the decorated property receives the
/// keys of the model's section that the model doesn't describe, each one read as an entry. Its type is an
/// <c>IReadOnlyDictionary&lt;string, TModel&gt;</c> (by key, case insensitive) where <c>TModel</c> is a configuration model:
/// the section <c>{ "App": { ... }, "MiniApp": { ... } }</c> is two entries, "App" and "MiniApp".
/// <para>
/// The entries are the twin of the slots (see <see cref="ConfigurationSectionKindsAttribute"/>): the slots hold configurable types
/// by their parent section kind, the entries hold named instances of one model. A model has at most one entries property, and no entries
/// with slots. The property is not a key: the model's other properties are its described keys, and the names of its entries
/// can't be theirs.
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Property, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationEntriesAttribute : Attribute
{
}
