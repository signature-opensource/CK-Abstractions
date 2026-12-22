using System;

namespace CK.Core;

/// <summary>
/// Generates the read-only twin <c>ImmutableX</c> of a named record <c>X</c> that holds a Poco or a collection, in the
/// assembly that declares <c>X</c>, even when no Poco of this assembly uses it.
/// <para>
/// A record that a Poco of its assembly uses (or that this assembly registers with <see cref="AlsoRegisterTypeAttribute{T}"/>)
/// gets its twin without this attribute. A record that only other assemblies use needs it: their read-only Pocos use
/// its twin, and only the assembly that declares the record can generate it.
/// </para>
/// </summary>
[AttributeUsage( AttributeTargets.Struct, AllowMultiple = false, Inherited = false )]
public sealed class GenerateImmutableAttribute : Attribute
{
}
