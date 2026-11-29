namespace CK.Core;

/// <summary>
/// Marks an attribute that tells the engine that the members of the type it decorates matter to it: they can be
/// decorated by <see cref="EngineAttribute"/>.
/// <para>
/// Any attribute can implement this interface (it has no member): an attribute that already decorates a type is
/// then enough. <see cref="ReaDIAttribute"/> is its default implementation, for a type that has no such attribute.
/// </para>
/// </summary>
public interface IReaDITypeAttribute
{
}
