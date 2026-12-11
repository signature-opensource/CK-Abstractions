namespace CK.Core;

/// <summary>
/// Pseudo-marker interface for immutable Poco.
/// </summary>
public interface IImmutablePoco
{
    /// <summary>
    /// Gets the mutable counterpart of this immutable Poco. Each generated <c>IImmutableXxx</c> redefines it to
    /// return its Poco interface <c>IXxx</c>.
    /// </summary>
    /// <returns>The mutable counterpart.</returns>
    IPoco ToMutable();
}
