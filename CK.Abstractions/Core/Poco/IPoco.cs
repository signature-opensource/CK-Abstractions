namespace CK.Core;

/// <summary>
/// Marker interface for Poco.
/// Poco are defined by interfaces that can be freely extended across independent packages and
/// are automatically unified and implemented.
/// </summary>
public interface IPoco
{
    /// <summary>
    /// Gets the immutable counterpart of this Poco. Each Poco interface <c>IXxx</c> redefines it to return its
    /// generated <c>IImmutableXxx</c>.
    /// </summary>
    /// <returns>The immutable counterpart.</returns>
    IImmutablePoco ToImmutable();
}
