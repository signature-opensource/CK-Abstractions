#nullable enable
using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CK.Poco.Immutable.Generator;

/// <summary>
/// Generates the immutable twin <c>IImmutableXxx</c> of every Poco interface <c>IXxx</c> of the compilation, and adds
/// its typed <c>ToImmutable()</c> to <c>IXxx</c>.
/// </summary>
[Generator( LanguageNames.CSharp )]
public class ImmutablePocoGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize( IncrementalGeneratorInitializationContext context )
    {
        // Step 1: Syntax filter — keep only interface declarations that have base types.
        var pocoInterfaces = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static ( node, _ ) => node is InterfaceDeclarationSyntax iface && iface.BaseList is { Types.Count: > 0 },
            transform: static ( ctx, ct ) => GetPocoInfo( ctx, ct )
        ).Where( static info => info is not null );

        // Step 2: Register source output for each detected IPoco interface.
        context.RegisterSourceOutput( pocoInterfaces, static ( spc, info ) =>
        {
            if( info is null ) return;
            spc.AddSource( info.Value.HintName + ".Immutable.g.cs", GenerateImmutableSource( info.Value ) );
            spc.AddSource( info.Value.HintName + ".ToImmutable.g.cs", GenerateToImmutablePartial( info.Value ) );
        } );
    }

    static PocoInfo? GetPocoInfo( GeneratorSyntaxContext ctx, CancellationToken ct )
    {
        var syntax = (InterfaceDeclarationSyntax)ctx.Node;
        var symbol = ctx.SemanticModel.GetDeclaredSymbol( syntax, ct );
        if( symbol is null ) return null;

        // A Poco declared in several parts that have a base list is generated once: from the first of these parts.
        var first = symbol.DeclaringSyntaxReferences.Select( r => r.GetSyntax( ct ) )
                                                    .OfType<InterfaceDeclarationSyntax>()
                                                    .First( d => d.BaseList is { Types.Count: > 0 } );
        if( first.SyntaxTree != syntax.SyntaxTree || first.Span != syntax.Span ) return null;

        // Resolve well-known symbols from the compilation.
        var wellKnown = WellKnownSymbols.TryCreate( ctx.SemanticModel.Compilation );
        if( wellKnown is null ) return null;
        var wk = wellKnown.Value;

        // Check if this interface implements CK.Core.IPoco (directly or transitively).
        if( !TypeMapper.IsIPoco( symbol, wk ) ) return null;

        // The properties of the base Pocos are on their twins: a twin property with the same name hides one (new).
        var inherited = symbol.AllInterfaces.Where( i => !SymbolEqualityComparer.Default.Equals( i, wk.IPoco ) && TypeMapper.IsIPoco( i, wk ) )
                                            .SelectMany( i => i.GetMembers().OfType<IPropertySymbol>() )
                                            .Where( p => !p.IsStatic )
                                            .Select( p => p.Name )
                                            .ToImmutableHashSet();

        // Collect declared properties.
        var properties = ImmutableArray.CreateBuilder<PropertyInfo>();
        var usings = ImmutableHashSet.CreateBuilder<string>();
        var namespaceUsings = ImmutableHashSet.CreateBuilder<string>();
        foreach( var member in symbol.GetMembers() )
        {
            // A static property is not a field of the Poco.
            if( member is IPropertySymbol prop && !prop.IsStatic )
            {
                var typeName = TypeMapper.MapType( prop.Type, wk );
                // A default implemented property: its body is copied onto the twin, where it reads the twin's properties,
                // with the usings of its file. A body that doesn't compile against the twin's types fails the build.
                string? body = null;
                if( !prop.IsAbstract && prop.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax( ct ) is PropertyDeclarationSyntax declaration )
                {
                    body = GetBody( declaration );
                    if( body != null ) CollectUsings( declaration, usings, namespaceUsings );
                }
                properties.Add( new PropertyInfo( prop.Name, typeName, GetDocumentation( prop, "    ", ct ), inherited.Contains( prop.Name ), body ) );
            }
        }

        // Naming: IFoo -> IImmutableFoo (drop leading I, prepend IImmutable).
        var immutableName = TypeMapper.GetImmutableName( symbol.Name );

        var ns = symbol.ContainingNamespace.IsGlobalNamespace
            ? null
            : symbol.ContainingNamespace.ToDisplayString();

        // The twins of the direct bases that are Pocos (IPoco itself excluded).
        var baseImmutableTypes = ImmutableArray.CreateBuilder<string>();
        foreach( var directBase in symbol.Interfaces )
        {
            if( SymbolEqualityComparer.Default.Equals( directBase, wk.IPoco ) ) continue;
            if( TypeMapper.IsIPoco( directBase, wk ) ) baseImmutableTypes.Add( TypeMapper.MapPocoToImmutable( directBase ) );
        }

        // The containing types of a nested Poco, from the outermost one: the generated code reopens them.
        var containingTypes = ImmutableArray.CreateBuilder<string>();
        for( var c = symbol.ContainingType; c != null; c = c.ContainingType )
        {
            containingTypes.Insert( 0, GetPartialDeclaration( c ) );
        }

        return new PocoInfo( GetHintName( symbol ), GetDocumentation( symbol, "", ct ), GetAccessibility( symbol ), symbol.Name, immutableName,
                             GetTypeParameters( symbol, withVariance: true ), GetTypeParameters( symbol, withVariance: false ), ns,
                             containingTypes.ToImmutable(), properties.ToImmutable(), baseImmutableTypes.ToImmutable(),
                             usings.OrderBy( u => u ).ToImmutableArray(), namespaceUsings.OrderBy( u => u ).ToImmutableArray() );
    }

    // The getter of a default implemented property, written after its name (its setter, if any, is not on the twin).
    static string? GetBody( PropertyDeclarationSyntax d )
    {
        if( d.ExpressionBody != null ) return " " + d.ExpressionBody + ";";
        var get = d.AccessorList?.Accessors.FirstOrDefault( a => a.IsKind( SyntaxKind.GetAccessorDeclaration ) );
        if( get?.ExpressionBody != null ) return " { get " + get.ExpressionBody + "; }";
        if( get?.Body != null ) return " { get " + get.Body + " }";
        return null;
    }

    // The usings that a declaration sees: the ones of its file and the ones of its namespaces (global usings apply anyway).
    static void CollectUsings( SyntaxNode n, ImmutableHashSet<string>.Builder usings, ImmutableHashSet<string>.Builder namespaceUsings )
    {
        foreach( var u in ((CompilationUnitSyntax)n.SyntaxTree.GetRoot()).Usings.Where( u => u.GlobalKeyword.IsKind( SyntaxKind.None ) ) )
        {
            usings.Add( u.WithoutTrivia().ToString() );
        }
        foreach( var u in n.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().SelectMany( ns => ns.Usings ) )
        {
            namespaceUsings.Add( u.WithoutTrivia().ToString() );
        }
    }

    static string GenerateImmutableSource( PocoInfo info )
    {
        var sb = OpenFile( info, withUsings: true );
        sb.Append( info.Documentation );
        sb.Append( info.Accessibility ).Append( " interface " );
        sb.Append( info.ImmutableName ).Append( info.TypeParameters );
        sb.Append( " : " );
        if( info.BaseImmutableTypes.Length == 0 )
        {
            sb.AppendLine( "CK.Core.IImmutablePoco" );
        }
        else
        {
            for( int i = 0; i < info.BaseImmutableTypes.Length; i++ )
            {
                if( i > 0 ) sb.Append( ", " );
                sb.Append( info.BaseImmutableTypes[i] );
            }
            sb.AppendLine();
        }
        sb.AppendLine( "{" );

        foreach( var prop in info.Properties )
        {
            sb.Append( prop.Documentation );
            sb.Append( prop.IsNew ? "    new " : "    " );
            sb.Append( prop.TypeDisplayName );
            sb.Append( ' ' );
            sb.Append( prop.Name );
            sb.AppendLine( prop.Body ?? " { get; }" );
        }

        sb.AppendLine( "    /// <inheritdoc cref=\"M:CK.Core.IImmutablePoco.ToMutable\"/>" );
        sb.Append( "    new " );
        sb.Append( info.OriginalName ).Append( info.TypeArguments );
        sb.AppendLine( " ToMutable();" );

        sb.AppendLine( "}" );
        return CloseFile( sb, info );
    }

    static string GenerateToImmutablePartial( PocoInfo info )
    {
        var sb = OpenFile( info );
        // No accessibility: the declarations of the Poco give it.
        sb.Append( "partial interface " );
        sb.Append( info.OriginalName ).AppendLine( info.TypeParameters );
        sb.AppendLine( "{" );
        sb.AppendLine( "    /// <inheritdoc cref=\"M:CK.Core.IPoco.ToImmutable\"/>" );
        sb.Append( "    new " );
        sb.Append( info.ImmutableName ).Append( info.TypeArguments );
        sb.AppendLine( " ToImmutable();" );
        sb.AppendLine( "}" );
        return CloseFile( sb, info );
    }

    // The rule of CK.CodeGen's DocumentationTextBuilder.RemoveGetOrSetPrefix, that writes "Gets" here: the twin is read only.
    static readonly Regex _getsOrSets = new Regex( @"(<summary>\s*)Gets?(\s+(or\s+)?sets?)?\s+",
                                                   RegexOptions.IgnoreCase | RegexOptions.CultureInvariant );

    // The documentation of a Poco member for its twin, each line prefixed by the indentation. The compiler gives it only
    // when it parses the documentation (the project generates its documentation file): then it is copied, and a
    // property's "Gets or sets" becomes "Gets". Else (or for an undocumented member) it is a reference to the member,
    // that the IDE resolves.
    static string GetDocumentation( ISymbol member, string indent, CancellationToken ct )
    {
        var sb = new StringBuilder();
        var xml = member.GetDocumentationCommentXml( cancellationToken: ct );
        var end = xml?.LastIndexOf( "</member>" ) ?? -1;
        if( xml == null || !xml.StartsWith( "<member" ) || end < 0 )
        {
            return sb.Append( indent ).Append( "/// <inheritdoc cref=\"" ).Append( member.GetDocumentationCommentId() ).AppendLine( "\"/>" ).ToString();
        }
        var start = xml.IndexOf( '>' ) + 1;
        var content = xml.Substring( start, end - start );
        if( member is IPropertySymbol ) content = _getsOrSets.Replace( content, "$1Gets ", 1 );
        var lines = content.Split( '\n' ).Select( l => l.TrimEnd( '\r' ) ).ToList();
        while( lines.Count > 0 && lines[0].Trim().Length == 0 ) lines.RemoveAt( 0 );
        while( lines.Count > 0 && lines[lines.Count - 1].Trim().Length == 0 ) lines.RemoveAt( lines.Count - 1 );
        foreach( var l in lines )
        {
            // The compiler indents the content of <member> by 4 spaces.
            sb.Append( indent ).Append( "/// " ).AppendLine( l.StartsWith( "    " ) ? l.Substring( 4 ) : l.TrimStart() );
        }
        return sb.ToString();
    }

    // The full metadata name: unique in the compilation (the namespaces, the containing types and the generic arity).
    static string GetHintName( INamedTypeSymbol symbol )
    {
        var prefix = symbol.ContainingType != null
                        ? GetHintName( symbol.ContainingType ) + "."
                        : symbol.ContainingNamespace.IsGlobalNamespace
                            ? ""
                            : symbol.ContainingNamespace.ToDisplayString() + ".";
        return prefix + symbol.MetadataName;
    }

    static string GetAccessibility( INamedTypeSymbol symbol ) => symbol.DeclaredAccessibility switch
    {
        Accessibility.Public => "public",
        Accessibility.Protected => "protected",
        Accessibility.ProtectedOrInternal => "protected internal",
        Accessibility.ProtectedAndInternal => "private protected",
        Accessibility.Private => "private",
        _ => "internal"
    };

    // No accessibility, like the partial declaration of the Poco: the declarations of the containing type give it.
    static string GetPartialDeclaration( INamedTypeSymbol type )
    {
        var kind = type.IsRecord
                    ? (type.TypeKind == TypeKind.Struct ? "record struct" : "record")
                    : type.TypeKind switch { TypeKind.Struct => "struct", TypeKind.Interface => "interface", _ => "class" };
        return (type.IsStatic ? "static " : "") + (type.IsRefLikeType ? "ref " : "") + "partial " + kind + " " + type.Name
               + GetTypeParameters( type, withVariance: true );
    }

    // shortcut: the constraints of the type parameters are not repeated on the twin; add them when a generic Poco has some.
    static string GetTypeParameters( INamedTypeSymbol type, bool withVariance )
        => type.TypeParameters.Length == 0
            ? ""
            : "<" + string.Join( ", ", type.TypeParameters.Select( p => withVariance
                                                                    ? p.Variance switch
                                                                    {
                                                                        VarianceKind.Out => "out " + p.Name,
                                                                        VarianceKind.In => "in " + p.Name,
                                                                        _ => p.Name
                                                                    }
                                                                    : p.Name ) ) + ">";

    // A block-scoped namespace: the generated code compiles in the C# version that a project pins (C# 8 and up).
    // The containing types of a nested Poco are reopened. CloseFile closes them.
    // The usings are the ones of the copied bodies: where the Poco's files have them, at the top and in the namespace.
    static StringBuilder OpenFile( PocoInfo info, bool withUsings = false )
    {
        var sb = new StringBuilder().AppendLine( "// <auto-generated/>" ).AppendLine( "#nullable enable" );
        if( withUsings ) foreach( var u in info.Usings ) sb.AppendLine( u );
        if( info.Namespace != null ) sb.Append( "namespace " ).AppendLine( info.Namespace ).AppendLine( "{" );
        if( withUsings ) foreach( var u in info.NamespaceUsings ) sb.AppendLine( u );
        foreach( var c in info.ContainingTypes ) sb.AppendLine( c ).AppendLine( "{" );
        return sb;
    }

    static string CloseFile( StringBuilder sb, PocoInfo info )
    {
        for( int i = 0; i < info.ContainingTypes.Length; i++ ) sb.AppendLine( "}" );
        if( info.Namespace != null ) sb.AppendLine( "}" );
        return sb.ToString();
    }

    readonly struct PocoInfo : IEquatable<PocoInfo>
    {
        public readonly string HintName;
        public readonly string Documentation;
        public readonly string Accessibility;
        public readonly string OriginalName;
        public readonly string ImmutableName;
        public readonly string TypeParameters;
        public readonly string TypeArguments;
        public readonly string? Namespace;
        public readonly ImmutableArray<string> ContainingTypes;
        public readonly ImmutableArray<PropertyInfo> Properties;
        public readonly ImmutableArray<string> BaseImmutableTypes;
        public readonly ImmutableArray<string> Usings;
        public readonly ImmutableArray<string> NamespaceUsings;

        public PocoInfo( string hintName, string documentation, string accessibility, string originalName, string immutableName, string typeParameters, string typeArguments, string? ns, ImmutableArray<string> containingTypes, ImmutableArray<PropertyInfo> properties, ImmutableArray<string> baseImmutableTypes, ImmutableArray<string> usings, ImmutableArray<string> namespaceUsings )
        {
            HintName = hintName;
            Documentation = documentation;
            Accessibility = accessibility;
            OriginalName = originalName;
            ImmutableName = immutableName;
            TypeParameters = typeParameters;
            TypeArguments = typeArguments;
            Namespace = ns;
            ContainingTypes = containingTypes;
            Properties = properties;
            BaseImmutableTypes = baseImmutableTypes;
            Usings = usings;
            NamespaceUsings = namespaceUsings;
        }

        public bool Equals( PocoInfo other )
            => HintName == other.HintName
            && Documentation == other.Documentation
            && Accessibility == other.Accessibility
            && OriginalName == other.OriginalName
            && ImmutableName == other.ImmutableName
            && TypeParameters == other.TypeParameters
            && Namespace == other.Namespace
            && ContainingTypes.SequenceEqual( other.ContainingTypes )
            && BaseImmutableTypes.SequenceEqual( other.BaseImmutableTypes )
            && Usings.SequenceEqual( other.Usings )
            && NamespaceUsings.SequenceEqual( other.NamespaceUsings )
            && Properties.SequenceEqual( other.Properties );

        public override bool Equals( object? obj ) => obj is PocoInfo other && Equals( other );
        public override int GetHashCode() => (ImmutableName?.GetHashCode() ?? 0) ^ BaseImmutableTypes.Length;
    }

    readonly struct PropertyInfo : IEquatable<PropertyInfo>
    {
        public readonly string Name;
        public readonly string TypeDisplayName;
        public readonly string Documentation;
        public readonly bool IsNew;
        public readonly string? Body;

        public PropertyInfo( string name, string typeDisplayName, string documentation, bool isNew, string? body )
        {
            Name = name;
            TypeDisplayName = typeDisplayName;
            Documentation = documentation;
            IsNew = isNew;
            Body = body;
        }

        public bool Equals( PropertyInfo other )
            => Name == other.Name && TypeDisplayName == other.TypeDisplayName && Documentation == other.Documentation && IsNew == other.IsNew && Body == other.Body;

        public override bool Equals( object? obj ) => obj is PropertyInfo other && Equals( other );
        public override int GetHashCode() => Name?.GetHashCode() ?? 0;
    }
}
