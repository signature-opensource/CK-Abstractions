using System;

namespace CK.Core;

/// <summary>
/// Enables a type to explicitly register a Poco compliant type that is not necessarily reachable from any
/// <see cref="IPoco"/>: the type is registered in the Poco type system of every App that contains the decorated type.
/// <para>
/// This attribute can be specialized to trigger other aspects for the type: a specialization keeps the same engine
/// implementation (CK.Setup.RegisterPocoTypeAttributeImpl in CK.Poco.Engine).
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum, AllowMultiple = true, Inherited = false )]
public class RegisterPocoTypeAttribute : EngineAttribute
{
    /// <summary>
    /// Initializes a new <see cref="RegisterPocoTypeAttribute"/>.
    /// </summary>
    /// <param name="t">The type to register.</param>
    public RegisterPocoTypeAttribute( Type t )
        : base( "CK.Setup.RegisterPocoTypeAttributeImpl, CK.Poco.Engine" )
    {
        Type = t;
    }

    /// <summary>
    /// Gets the type that must be registered.
    /// </summary>
    public Type Type { get; }
}
