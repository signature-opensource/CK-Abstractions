using Microsoft.Extensions.Hosting;

namespace CK.Core;

/// <summary>
/// The entry point of the generated code of an App: the engine generates its implementation, that the host loads before
/// anything else (before its configuration and its DI container).
/// </summary>
public interface ICKomposableMap
{
    /// <summary>
    /// Gets the configuration values burnt by the build of this App, and the paths it locks.
    /// </summary>
    CompiledConfiguration CompiledConfiguration { get; }

    /// <summary>
    /// Gets the .NET environment of the host of this App (see <see cref="IHostEnvironment.EnvironmentName"/>), set by its
    /// build: the environment of its party for a deployment build (CK.AppIdentity), null otherwise (the host keeps the
    /// usual default). An environment given by the process (the command line or the environment variables of .NET) wins
    /// over it.
    /// </summary>
    string? EnvironmentName { get; }

    /// <summary>
    /// Configures the host of this App: the calls that the engines of its packages generated (the initialization of the
    /// identity of the application by CK.AppIdentity, for instance). The host calls it once its services are registered
    /// (the configured singletons are in <see cref="IHostApplicationBuilder.Services"/>), before the host is built. Without
    /// such calls, it does nothing.
    /// <para>
    /// A call that logs uses the monitor of the builder (<c>GetBuilderMonitor()</c> of CK.Monitoring.Hosting).
    /// </para>
    /// </summary>
    /// <param name="builder">The builder of the host.</param>
    void ConfigureHost( IHostApplicationBuilder builder );
}
