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
}
