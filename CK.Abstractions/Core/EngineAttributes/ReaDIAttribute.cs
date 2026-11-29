using System;

namespace CK.Core;

/// <summary>
/// On a type, states that its members matter to the engine. On a method of an engine side type, marks
/// an action: a method that the engine calls when what its parameters require is available.
/// <list type="bullet">
///   <item>
///   On a type of a package, this is the default <see cref="IReaDITypeAttribute"/>: its members can be decorated
///   by <see cref="EngineAttribute"/>.
///   </item>
///   <item>
///   On the engine side, this decorates the class of a handler (typically the implementation of an
///   <see cref="EngineAttribute"/>) and its public methods that are actions. A class without it is not analyzed.
///   </item>
/// </list>
/// </summary>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Method, AllowMultiple = false, Inherited = false )]
public sealed class ReaDIAttribute : Attribute, IReaDITypeAttribute
{
}
