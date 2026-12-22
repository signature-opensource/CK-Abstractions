using System;

namespace CK.Core;

/// <summary>
/// Enables any selected type to indicate that another type should also be considered when it can be: "if I'm in, this
/// type must also be in, but if it's not here I can live with that". Unlike <see cref="AlsoRegisterTypeAttribute{T}"/>,
/// an excluded target is not an error (it is simply not added) and the target keeps its own optionality. A target that is
/// added and is a Poco compliant type is registered in the Poco type system of the App, like a required one.
/// <para>
/// On an attribute class, it brings its type wherever the attribute is used: on a type, or on one of its members
/// (declared or inherited from its base classes and its interfaces). The type considers it as its own.
/// </para>
/// </summary>
/// <typeparam name="T">The other type that should be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class OptionalAlsoRegisterTypeAttribute<T> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types should also be considered when they can be.
/// See <see cref="OptionalAlsoRegisterTypeAttribute{T}"/>.
/// </summary>
/// <typeparam name="T1">The first type that should also be considered.</typeparam>
/// <typeparam name="T2">The second type that should also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class OptionalAlsoRegisterTypeAttribute<T1, T2> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types should also be considered when they can be.
/// See <see cref="OptionalAlsoRegisterTypeAttribute{T}"/>.
/// </summary>
/// <typeparam name="T1">The first type that should also be considered.</typeparam>
/// <typeparam name="T2">The second type that should also be considered.</typeparam>
/// <typeparam name="T3">The third type that should also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class OptionalAlsoRegisterTypeAttribute<T1, T2, T3> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types should also be considered when they can be.
/// See <see cref="OptionalAlsoRegisterTypeAttribute{T}"/>.
/// </summary>
/// <typeparam name="T1">The first type that should also be considered.</typeparam>
/// <typeparam name="T2">The second type that should also be considered.</typeparam>
/// <typeparam name="T3">The third type that should also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that should also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class OptionalAlsoRegisterTypeAttribute<T1, T2, T3, T4> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types should also be considered when they can be.
/// See <see cref="OptionalAlsoRegisterTypeAttribute{T}"/>.
/// </summary>
/// <typeparam name="T1">The first type that should also be considered.</typeparam>
/// <typeparam name="T2">The second type that should also be considered.</typeparam>
/// <typeparam name="T3">The third type that should also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that should also be considered.</typeparam>
/// <typeparam name="T5">The fifth type that should also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class OptionalAlsoRegisterTypeAttribute<T1, T2, T3, T4, T5> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types should also be considered when they can be.
/// See <see cref="OptionalAlsoRegisterTypeAttribute{T}"/>.
/// </summary>
/// <typeparam name="T1">The first type that should also be considered.</typeparam>
/// <typeparam name="T2">The second type that should also be considered.</typeparam>
/// <typeparam name="T3">The third type that should also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that should also be considered.</typeparam>
/// <typeparam name="T5">The fifth type that should also be considered.</typeparam>
/// <typeparam name="T6">The sixth type that should also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class OptionalAlsoRegisterTypeAttribute<T1, T2, T3, T4, T5, T6> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types should also be considered when they can be.
/// See <see cref="OptionalAlsoRegisterTypeAttribute{T}"/>.
/// </summary>
/// <typeparam name="T1">The first type that should also be considered.</typeparam>
/// <typeparam name="T2">The second type that should also be considered.</typeparam>
/// <typeparam name="T3">The third type that should also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that should also be considered.</typeparam>
/// <typeparam name="T5">The fifth type that should also be considered.</typeparam>
/// <typeparam name="T6">The sixth type that should also be considered.</typeparam>
/// <typeparam name="T7">The seventh type that should also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class OptionalAlsoRegisterTypeAttribute<T1, T2, T3, T4, T5, T6, T7> : Attribute
{
}

/// <summary>
/// Enables any selected type to indicate that other types should also be considered when they can be.
/// See <see cref="OptionalAlsoRegisterTypeAttribute{T}"/>.
/// </summary>
/// <typeparam name="T1">The first type that should also be considered.</typeparam>
/// <typeparam name="T2">The second type that should also be considered.</typeparam>
/// <typeparam name="T3">The third type that should also be considered.</typeparam>
/// <typeparam name="T4">The fourth type that should also be considered.</typeparam>
/// <typeparam name="T5">The fifth type that should also be considered.</typeparam>
/// <typeparam name="T6">The sixth type that should also be considered.</typeparam>
/// <typeparam name="T7">The seventh type that should also be considered.</typeparam>
/// <typeparam name="T8">The eighth type that should also be considered.</typeparam>
[AttributeUsage( AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct | AttributeTargets.Enum,
                 AllowMultiple = true,
                 Inherited = false )]
public sealed class OptionalAlsoRegisterTypeAttribute<T1, T2, T3, T4, T5, T6, T7, T8> : Attribute
{
}
