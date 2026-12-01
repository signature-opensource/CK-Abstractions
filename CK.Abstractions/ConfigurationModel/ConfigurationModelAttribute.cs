using System;

namespace CK.Core;

/// <summary>
/// Marks a configuration model: a class whose settable properties are the keys of a configuration section. Its description
/// (<c>ConfigurationModelDescription</c> of CK.ConfigurationModel) is read by <c>ConfigurationModelReader</c> and written as a JSON
/// Schema by <c>ConfigurationModelSchema</c>. It has a parameterless constructor (public or not).
/// <para>
/// A configurable type has one configuration, <b>designated by its constructor</b>: the parameter of its public constructor
/// whose type is a configuration model (at most one) is its model, and the generated code gives it the instance (two types
/// may share a model class). Without such a parameter, the configuration of the type is its own decorated properties
/// (see <see cref="ConfigurationLevelAttribute"/>), or it has none.
/// </para>
/// <para>
/// The keys are the public instance properties with a setter or an <c>init</c> accessor, declared by the class: a
/// <c>required</c> one is required, a nullable one is optional, an initializer is the default. A get-only property is a
/// derived member (a normalized value, a computed default), never a key. A property is a basic value (a string, a boolean,
/// a number, an enum by name, a <c>TimeSpan</c>, a <c>Guid</c>, an <c>Uri</c>), a nested model, a list (an array or a read
/// only list) of values or models, a dictionary of models by name (<c>IReadOnlyDictionary&lt;string, TModel&gt;</c>), or
/// an opaque <c>IConfiguration</c> (see <see cref="ConfigurationSchemaAttribute"/>). Its level is
/// <see cref="ConfigurationLevel.Init"/> unless it carries <see cref="CompileAttribute"/> or <see cref="RunAttribute"/>.
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Class, AllowMultiple = false, Inherited = false )]
public sealed class ConfigurationModelAttribute : Attribute
{
}
