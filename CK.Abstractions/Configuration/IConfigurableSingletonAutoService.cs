namespace CK.Core;

/// <summary>
/// A configurable singleton: a singleton auto service that is its own configuration model, named by its
/// <see cref="ConfigurableSingletonAttribute"/> and configured by its App.
/// <para>
/// It is a dependency-free configuration object: a public parameterless constructor, and its public settable properties
/// are the keys of its section (see <see cref="IConfigurationModel"/>). The generated code creates its instance, sets
/// its start values from the configuration of the host (its <see cref="ConfigurationLevel.Compile"/> values are the
/// ones that the build burnt) and validates it before anyone gets it: an invalid value fails the start of the host. The
/// behavior lives in the services that depend on it: they receive it configured, in their constructor.
/// </para>
/// <para>
/// This is a definer: an implementation is the singleton, this interface is not a service.
/// </para>
/// </summary>
[CKTypeDefiner]
public interface IConfigurableSingletonAutoService : ISingletonAutoService, IConfigurationModel
{
}
