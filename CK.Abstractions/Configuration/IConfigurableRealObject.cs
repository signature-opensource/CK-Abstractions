namespace CK.Core;

/// <summary>
/// A configurable real object: a real object that is its own configuration model, named by its
/// <see cref="ConfigurableRealObjectAttribute"/> and configured by its AppContext. It models the external world that the
/// Apps of an AppContext share (a database server).
/// <para>
/// It is a dependency-free configuration object: a public parameterless constructor, no dependency on another real
/// object, and its public settable properties are the keys of its section (see <see cref="IConfigurationModel"/>). The
/// generated code sets its start values from the configuration of the host (its <see cref="ConfigurationLevel.Compile"/>
/// values are the ones that the build burnt) and validates it before any real object configures its services: an
/// invalid value fails the start of the host. The behavior lives in the real objects and the services that depend on it.
/// </para>
/// <para>
/// This is a definer: an implementation is the real object, this interface is not one.
/// </para>
/// </summary>
[CKTypeDefiner]
public interface IConfigurableRealObject : IRealObject, IConfigurationModel
{
}
