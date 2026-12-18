using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;

namespace CK.Poco.Immutable.Generator;

static class TypeMapper
{
    internal static readonly SymbolDisplayFormat FullyQualifiedNoGlobal = SymbolDisplayFormat.FullyQualifiedFormat
        .WithGlobalNamespaceStyle( SymbolDisplayGlobalNamespaceStyle.Omitted )
        .AddMiscellaneousOptions( SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier );

    /// <summary>
    /// Returns true if the given type implements CK.Core.IPoco (directly or transitively).
    /// Uses symbol comparison instead of string concatenation.
    /// </summary>
    public static bool IsIPoco( INamedTypeSymbol type, WellKnownSymbols wellKnown )
    {
        return type.AllInterfaces.Contains( wellKnown.IPoco, SymbolEqualityComparer.Default );
    }

    /// <summary>
    /// Single source of truth for the IFoo -> IImmutableFoo naming convention.
    /// </summary>
    public static string GetImmutableName( string interfaceName )
    {
        return interfaceName.StartsWith( "I" ) && interfaceName.Length > 1
            ? "IImmutable" + interfaceName.Substring( 1 )
            : "IImmutable" + interfaceName;
    }

    /// <summary>
    /// Maps a type symbol to its immutable equivalent string representation.
    /// Rules:
    /// - List&lt;T&gt;, IList&lt;T&gt; and T[] -> IReadOnlyList&lt;T&gt;
    /// - HashSet&lt;T&gt; and ISet&lt;T&gt; -> IReadOnlySet&lt;T&gt;
    /// - Dictionary&lt;K,V&gt; and IDictionary&lt;K,V&gt; -> IReadOnlyDictionary&lt;K,V&gt;
    /// - IPoco -> IImmutablePoco, a Poco IFoo -> IImmutableFoo
    /// - A named record that holds a Poco or a collection -> its twin ImmutableX
    /// - Everything else: pass through with fully qualified (no global::) format.
    /// Type arguments are recursively mapped.
    /// </summary>
    public static string MapType( ITypeSymbol type, WellKnownSymbols wellKnown )
    {
        // A nullable reference type is mapped without its annotation, that is added back.
        if( type.IsReferenceType && type.NullableAnnotation == NullableAnnotation.Annotated )
        {
            return MapType( type.WithNullableAnnotation( NullableAnnotation.NotAnnotated ), wellKnown ) + "?";
        }
        if( type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableValue )
        {
            return MapType( nullableValue.TypeArguments[0], wellKnown ) + "?";
        }

        // Handle arrays: T[] -> IReadOnlyList<T>
        if( type is IArrayTypeSymbol arrayType )
        {
            var elementMapped = MapType( arrayType.ElementType, wellKnown );
            return "System.Collections.Generic.IReadOnlyList<" + elementMapped + ">";
        }

        // Handle value tuples: recursively map each element's type
        if( type is INamedTypeSymbol tupleType && tupleType.IsTupleType )
        {
            var elements = tupleType.TupleElements;
            var sb = new StringBuilder();
            sb.Append( '(' );
            for( int i = 0; i < elements.Length; i++ )
            {
                if( i > 0 ) sb.Append( ", " );
                var element = elements[i];
                sb.Append( MapType( element.Type, wellKnown ) );
                // Include explicit element names (skip default names like Item1, Item2, etc.)
                if( !element.IsImplicitlyDeclared )
                {
                    sb.Append( ' ' );
                    sb.Append( element.Name );
                }
            }
            sb.Append( ')' );
            return sb.ToString();
        }

        // IPoco itself: the read-only Poco holds read-only Pocos.
        if( SymbolEqualityComparer.Default.Equals( type, wellKnown.IPoco ) ) return "CK.Core.IImmutablePoco";

        // IPoco reference: IFoo -> IImmutableFoo (fully qualified)
        if( type is INamedTypeSymbol pocoType && IsIPoco( pocoType, wellKnown ) )
        {
            return MapPocoToImmutable( pocoType );
        }

        // Handle named generic types
        if( type is INamedTypeSymbol namedType && namedType.IsGenericType )
        {
            var sb = new StringBuilder();

            var readOnlyCollection = GetReadOnlyCollectionName( namedType );
            if( readOnlyCollection != null )
            {
                sb.Append( readOnlyCollection ).Append( '<' );
                AppendMappedTypeArguments( sb, namedType, wellKnown );
                sb.Append( '>' );
                return sb.ToString();
            }

            // For any other generic type, always recurse into type arguments
            // in case they contain collections or IPoco types that need mapping.
            var containerName = namedType.ConstructedFrom.ToDisplayString( FullyQualifiedNoGlobal );
            var angleBracketIndex = containerName.IndexOf( '<' );
            if( angleBracketIndex > 0 )
            {
                sb.Append( containerName, 0, angleBracketIndex );
                sb.Append( '<' );
                AppendMappedTypeArguments( sb, namedType, wellKnown );
                sb.Append( '>' );
                return sb.ToString();
            }
        }

        // A named record that holds a Poco or a collection: its read-only twin.
        if( type is INamedTypeSymbol record && RecordTwins.NeedsTwin( record, wellKnown ) && RecordTwins.HasTwin( record, wellKnown ) )
        {
            return RecordTwins.GetTwinName( record );
        }

        // Default: pass through
        return type.ToDisplayString( FullyQualifiedNoGlobal );
    }

    // The collections of the Poco type system: their read-only interface.
    internal static string? GetReadOnlyCollectionName( INamedTypeSymbol type )
    {
        if( type.ContainingNamespace.ToDisplayString() != "System.Collections.Generic" ) return null;
        return type.MetadataName switch
        {
            "List`1" or "IList`1" => "System.Collections.Generic.IReadOnlyList",
            "HashSet`1" or "ISet`1" => "System.Collections.Generic.IReadOnlySet",
            "Dictionary`2" or "IDictionary`2" => "System.Collections.Generic.IReadOnlyDictionary",
            _ => null
        };
    }

    static void AppendMappedTypeArguments( StringBuilder sb, INamedTypeSymbol namedType, WellKnownSymbols wellKnown )
    {
        var typeArgs = namedType.TypeArguments;
        for( int i = 0; i < typeArgs.Length; i++ )
        {
            if( i > 0 ) sb.Append( ", " );
            sb.Append( MapType( typeArgs[i], wellKnown ) );
        }
    }

    /// <summary>
    /// The fully qualified name of the immutable twin of a Poco: in its namespace, or in its containing type.
    /// </summary>
    public static string MapPocoToImmutable( INamedTypeSymbol pocoType )
    {
        var container = pocoType.ContainingType != null
                            ? pocoType.ContainingType.ToDisplayString( FullyQualifiedNoGlobal ) + "."
                            : pocoType.ContainingNamespace.IsGlobalNamespace
                                ? ""
                                : pocoType.ContainingNamespace.ToDisplayString() + ".";
        var name = container + GetImmutableName( pocoType.Name );
        return pocoType.TypeArguments.Length == 0
                ? name
                : name + "<" + string.Join( ", ", pocoType.TypeArguments.Select( a => a.ToDisplayString( FullyQualifiedNoGlobal ) ) ) + ">";
    }
}
