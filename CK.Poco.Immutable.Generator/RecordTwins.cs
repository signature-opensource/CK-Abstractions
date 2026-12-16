#nullable enable
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace CK.Poco.Immutable.Generator;

/// <summary>
/// The named records that need a read-only twin <c>ImmutableX</c>: the records of the Poco type system (the rules of
/// CK-Engine's PocoTypeSystemBuilder.OnTypedRecord) that have a member mapped to another type by <see cref="TypeMapper.MapType"/>.
/// </summary>
static class RecordTwins
{
    /// <summary>
    /// Whether this type is a named record that holds a Poco, a collection, or a record that needs a twin.
    /// </summary>
    public static bool NeedsTwin( INamedTypeSymbol type, WellKnownSymbols wk ) => NeedsTwin( type, wk, new HashSet<ITypeSymbol>( SymbolEqualityComparer.Default ) );

    /// <summary>
    /// The fully qualified name of the twin: <c>Immutable</c> + the record's name, in its namespace or its containing type.
    /// </summary>
    public static string GetTwinName( INamedTypeSymbol record )
    {
        var container = record.ContainingType != null
                            ? record.ContainingType.ToDisplayString( TypeMapper.FullyQualifiedNoGlobal ) + "."
                            : record.ContainingNamespace.IsGlobalNamespace
                                ? ""
                                : record.ContainingNamespace.ToDisplayString() + ".";
        return container + "Immutable" + record.Name;
    }

    /// <summary>
    /// Whether the twin of this record that needs one is generated here or exists in the record's assembly. When it doesn't,
    /// the record keeps its type (and the generator reports CKIMM001).
    /// </summary>
    public static bool HasTwin( INamedTypeSymbol record, WellKnownSymbols wk )
    {
        if( SymbolEqualityComparer.Default.Equals( record.ContainingAssembly, wk.Assembly ) ) return true;
        var name = "Immutable" + record.Name;
        var candidates = record.ContainingType != null ? record.ContainingType.GetTypeMembers( name ) : record.ContainingNamespace.GetTypeMembers( name );
        return candidates.Any( t => SymbolEqualityComparer.Default.Equals( t.ContainingAssembly, record.ContainingAssembly ) );
    }

    /// <summary>
    /// The members of a record, in the order of the type system: the public instance properties, then the public instance fields.
    /// </summary>
    public static IEnumerable<ISymbol> GetMembers( INamedTypeSymbol record )
        => record.GetMembers().OfType<IPropertySymbol>().Where( p => p.DeclaredAccessibility == Accessibility.Public && !p.IsStatic && !p.IsIndexer )
                 .Cast<ISymbol>()
                 .Concat( record.GetMembers().OfType<IFieldSymbol>().Where( f => f.DeclaredAccessibility == Accessibility.Public && !f.IsStatic && !f.IsConst ) );

    public static ITypeSymbol GetMemberType( ISymbol member ) => member is IPropertySymbol p ? p.Type : ((IFieldSymbol)member).Type;

    static bool NeedsTwin( INamedTypeSymbol type, WellKnownSymbols wk, HashSet<ITypeSymbol> visiting )
    {
        // A cycle goes through a collection, that is mapped anyway: the record in progress doesn't decide.
        if( !IsRecord( type ) || !visiting.Add( type ) ) return false;
        try
        {
            return GetMembers( type ).Any( m => Changes( GetMemberType( m ), wk, visiting ) );
        }
        finally
        {
            visiting.Remove( type );
        }
    }

    // Whether MapType maps this type to another one.
    static bool Changes( ITypeSymbol t, WellKnownSymbols wk, HashSet<ITypeSymbol> visiting )
    {
        if( t is IArrayTypeSymbol ) return true;
        if( t is not INamedTypeSymbol n ) return false;
        if( n.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T ) return Changes( n.TypeArguments[0], wk, visiting );
        if( n.IsTupleType ) return n.TupleElements.Any( e => Changes( e.Type, wk, visiting ) );
        if( SymbolEqualityComparer.Default.Equals( n, wk.IPoco ) || TypeMapper.IsIPoco( n, wk ) ) return true;
        if( n.IsGenericType ) return TypeMapper.GetReadOnlyCollectionName( n ) != null || n.TypeArguments.Any( a => Changes( a, wk, visiting ) );
        return NeedsTwin( n, wk, visiting );
    }

    // The rules of a named record of the Poco type system: a non generic struct that implements IEquatable<Self>, fully
    // mutable (writable or ref properties, no readonly field), with at most one public constructor.
    static bool IsRecord( INamedTypeSymbol t )
        => t.TypeKind == TypeKind.Struct
           && t.SpecialType == SpecialType.None
           && !t.IsGenericType
           && !t.IsTupleType
           && t.AllInterfaces.Any( i => i.ConstructedFrom.ToDisplayString() == "System.IEquatable<T>"
                                        && SymbolEqualityComparer.Default.Equals( i.TypeArguments[0], t ) )
           && GetMembers( t ).All( m => m is IPropertySymbol p ? p.SetMethod != null || p.ReturnsByRef : !((IFieldSymbol)m).IsReadOnly )
           && t.InstanceConstructors.Count( c => c.DeclaredAccessibility == Accessibility.Public && !c.IsImplicitlyDeclared ) <= 1;
}
