namespace CK.Core;

/// <summary>
/// Marks a configuration model: a concrete class whose settable properties are the keys of a configuration section. Its
/// description (<c>ConfigurationModelDescription</c> of CK.ConfigurationReader) is read by <c>ConfigurationModelReader</c>
/// and written as a JSON Schema by <c>ConfigurationModelSchema</c>. It has a parameterless constructor (public or not).
/// <para>
/// A configurable type has one configuration (<c>ConfigurationOwner.TryGet</c> of CK.ConfigurationReader): the type itself
/// when it is a configuration model, otherwise the parameter of its public constructor whose type is a configuration model
/// (at most one: two types may share a model class), or it has none. A configurable real object and a configurable
/// singleton are their own model (see <see cref="IConfigurableRealObject"/> and <see cref="IConfigurableSingletonAutoService"/>).
/// </para>
/// <para>
/// The keys are the public instance properties with a setter or an <c>init</c> accessor, declared by the class or
/// inherited from its base classes: a <c>required</c> one (or one with <see cref="ConfigurationRequiredAttribute"/>) is
/// required, a nullable one is optional, an initializer is the default. A get-only property is a derived member (a normalized value, a computed default), never a key. A property is
/// a basic value (a string, a boolean, a number, an enum by name, a <c>TimeSpan</c>, a <c>Guid</c>, an <c>Uri</c>), a
/// nested model, a list (an array or a read only list) of values or models, a dictionary of models by name
/// (<c>IReadOnlyDictionary&lt;string, TModel&gt;</c>), or an opaque <c>IConfiguration</c> (see
/// <see cref="ConfigurationSchemaAttribute"/>). Its level is <see cref="ConfigurationLevel.Init"/> unless it carries
/// <see cref="CompileAttribute"/> or <see cref="RunAttribute"/>.
/// </para>
/// <para>
/// By convention, a model is decorated with <see cref="ConfigurationModelAttribute"/>: it holds the options of the model (how
/// the <c>"Defaults"</c> above its section complete it).
/// </para>
/// <para>
/// <see cref="Validate(IConfigurationValidationContext)"/> is optional: it validates what the types can't say. A model
/// that can be specialized declares it <c>public virtual</c>, and an override calls the base one.
/// </para>
/// </summary>
public interface IConfigurationModel
{
    /// <summary>
    /// Validates this model: what its types can't say (a range, an absolute URL, a rule between keys). It has no service:
    /// it runs wherever the model is read, at run time, at build time and in the tools. The reader of the models
    /// (CK.ConfigurationReader) calls it once the keys are read without error; an error collected here fails the reading.
    /// The errors (and the warnings) are collected, never thrown.
    /// <para>
    /// Does nothing by default.
    /// </para>
    /// </summary>
    /// <param name="context">The path of the model's section and the collectors of the messages.</param>
    void Validate( IConfigurationValidationContext context ) { }
}
