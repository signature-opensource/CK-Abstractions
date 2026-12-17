using System;

namespace CK.Core;

/// <summary>
/// Describes a generic Poco base as the developer declared it, with the nullability and the tuple element names
/// of its type arguments: reflection can't read them on the interface that declares the base.
/// <para>
/// This attribute is written by the immutable Poco generator on the Poco interfaces, once per generic Poco base that
/// they declare directly. It should not be used by hand.
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Interface, AllowMultiple = true, Inherited = false )]
public sealed class PocoGenericBaseAttribute : Attribute
{
    /// <summary>
    /// Initializes a new <see cref="PocoGenericBaseAttribute"/>.
    /// </summary>
    /// <param name="genericBase">The closed generic base.</param>
    /// <param name="flags">The compiler's nullable flags of the type arguments.</param>
    /// <param name="tupleNames">The compiler's tuple element names of the type arguments.</param>
    public PocoGenericBaseAttribute( Type genericBase, byte[] flags, string?[] tupleNames )
    {
        GenericBase = genericBase;
        Flags = flags;
        TupleNames = tupleNames;
    }

    /// <summary>
    /// Gets the closed generic base.
    /// </summary>
    public Type GenericBase { get; }

    /// <summary>
    /// Gets the nullable flags of the type arguments, in the format of the compiler's <c>NullableAttribute</c>, for
    /// each type argument in order, never compressed: 1 for a non nullable reference type, 2 for a nullable one, 0
    /// for a generic value type, nothing for a non generic value type. The flags of the type arguments of a type
    /// follow its own flag.
    /// </summary>
    public byte[] Flags { get; }

    /// <summary>
    /// Gets the tuple element names of the type arguments, in the format of the compiler's
    /// <c>TupleElementNamesAttribute</c>: the tuples in preorder, every element of each, null for an unnamed one.
    /// Empty when no tuple has names.
    /// </summary>
    public string?[] TupleNames { get; }
}
