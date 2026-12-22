using System;

namespace CK.Core;

/// <summary>
/// Enables any selected type to indicate that another type must also be considered.
/// <para>
/// On an attribute class, it brings its type wherever the attribute is used: on a type, or on one of its members
/// (declared or inherited from its base classes and its interfaces). The type considers it as its own.
/// </para>
/// <para>
/// On an interface, it applies to the types that implement it: a Cris part brings the ambient values that its
/// <c>[AmbientServiceValue]</c> properties need.
/// </para>
/// <para>
/// A target that is a Poco compliant type (an enum, a record, a collection, a basic type...) is also registered in the
/// Poco type system of the App (by CK.Poco.Engine): a type that no <see cref="IPoco"/> reaches is registered this way.
/// </para>
/// <para>
/// This one can be specialized: a specialization is an <c>[AlsoRegisterType]</c> whose target is its <typeparamref name="T"/>
/// (CK.TypeScript's <c>[RegisterTypeScriptType&lt;T&gt;]</c> adds the TypeScript settings of its type).
/// </para>
/// </summary>
/// <typeparam name="T">The other type that must be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct|AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public class AlsoRegisterTypeAttribute<T> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types must also be considered.
/// </summary>
/// <typeparam name="T1">The first type that must also be considered.</typeparam>
/// <typeparam name="T2">The second type that must also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class AlsoRegisterTypeAttribute<T1, T2> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types must also be considered.
/// </summary>
/// <typeparam name="T1">The first type that must also be considered.</typeparam>
/// <typeparam name="T2">The second type that must also be considered.</typeparam>
/// <typeparam name="T3">The third type that must also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class AlsoRegisterTypeAttribute<T1, T2, T3> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types must also be considered.
/// </summary>
/// <typeparam name="T1">The first type that must also be considered.</typeparam>
/// <typeparam name="T2">The second type that must also be considered.</typeparam>
/// <typeparam name="T3">The third type that must also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that must also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class AlsoRegisterTypeAttribute<T1, T2, T3, T4> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types must also be considered.
/// </summary>
/// <typeparam name="T1">The first type that must also be considered.</typeparam>
/// <typeparam name="T2">The second type that must also be considered.</typeparam>
/// <typeparam name="T3">The third type that must also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that must also be considered.</typeparam>
/// <typeparam name="T5">The fifth type that must also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class AlsoRegisterTypeAttribute<T1, T2, T3, T4, T5> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types must also be considered.
/// </summary>
/// <typeparam name="T1">The first type that must also be considered.</typeparam>
/// <typeparam name="T2">The second type that must also be considered.</typeparam>
/// <typeparam name="T3">The third type that must also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that must also be considered.</typeparam>
/// <typeparam name="T5">The fifth type that must also be considered.</typeparam>
/// <typeparam name="T6">The sixth type that must also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class AlsoRegisterTypeAttribute<T1, T2, T3, T4, T5, T6> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types must also be considered.
/// </summary>
/// <typeparam name="T1">The first type that must also be considered.</typeparam>
/// <typeparam name="T2">The second type that must also be considered.</typeparam>
/// <typeparam name="T3">The third type that must also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that must also be considered.</typeparam>
/// <typeparam name="T5">The fifth type that must also be considered.</typeparam>
/// <typeparam name="T6">The sixth type that must also be considered.</typeparam>
/// <typeparam name="T7">The seventh type that must also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class AlsoRegisterTypeAttribute<T1, T2, T3, T4, T5, T6, T7> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types must also be considered.
/// </summary>
/// <typeparam name="T1">The first type that must also be considered.</typeparam>
/// <typeparam name="T2">The second type that must also be considered.</typeparam>
/// <typeparam name="T3">The third type that must also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that must also be considered.</typeparam>
/// <typeparam name="T5">The fifth type that must also be considered.</typeparam>
/// <typeparam name="T6">The sixth type that must also be considered.</typeparam>
/// <typeparam name="T7">The seventh type that must also be considered.</typeparam>
/// <typeparam name="T8">The eighth type that must also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class AlsoRegisterTypeAttribute<T1, T2, T3, T4, T5, T6, T7, T8> : Attribute
{
}
