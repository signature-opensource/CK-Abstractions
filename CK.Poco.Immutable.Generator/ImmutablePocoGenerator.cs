#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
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
            foreach( var d in info.Value.Diagnostics ) spc.ReportDiagnostic( d.ToDiagnostic() );
        } );

        // Step 3: the twins of the records of this assembly. A record gets one when a Poco reaches it, when it has
        // [GenerateImmutable] or when an [AlsoRegisterType] reaches it. Each twin is generated once.
        var forced = context.SyntaxProvider.ForAttributeWithMetadataName(
            "CK.Core.GenerateImmutableAttribute",
            predicate: static ( node, _ ) => node is StructDeclarationSyntax or RecordDeclarationSyntax,
            transform: static ( ctx, ct ) => GetForcedRecords( ctx, ct ) );
        var registered = context.SyntaxProvider.CreateSyntaxProvider(
            predicate: static ( node, _ ) => node is BaseTypeDeclarationSyntax { AttributeLists.Count: > 0 },
            transform: static ( ctx, ct ) => GetRegisteredRecords( ctx, ct ) );
        var records = pocoInterfaces.SelectMany( static ( info, _ ) => info!.Value.Records ).Collect()
                                    .Combine( forced.SelectMany( static ( s, _ ) => s.Records ).Collect() )
                                    .Combine( registered.SelectMany( static ( s, _ ) => s.Records ).Collect() );
        context.RegisterSourceOutput( records, static ( spc, all ) =>
        {
            foreach( var r in all.Left.Left.Concat( all.Left.Right ).Concat( all.Right ).GroupBy( r => r.HintName ).Select( g => g.First() ) )
            {
                spc.AddSource( r.HintName + ".Immutable.g.cs", GenerateRecordSource( r ) );
            }
        } );
        context.RegisterSourceOutput( forced.SelectMany( static ( s, _ ) => s.Diagnostics ), static ( spc, d ) => spc.ReportDiagnostic( d.ToDiagnostic() ) );
        context.RegisterSourceOutput( registered.SelectMany( static ( s, _ ) => s.Diagnostics ), static ( spc, d ) => spc.ReportDiagnostic( d.ToDiagnostic() ) );
    }

    // A [GenerateImmutable] record: its twin and the twins its members need, or a warning when it needs none.
    static RecordSet GetForcedRecords( GeneratorAttributeSyntaxContext ctx, CancellationToken ct )
    {
        var wk = WellKnownSymbols.TryCreate( ctx.SemanticModel.Compilation );
        if( wk is null || ctx.TargetSymbol is not INamedTypeSymbol record ) return default;
        if( !RecordTwins.NeedsTwin( record, wk.Value ) )
        {
            var location = ctx.Attributes[0].ApplicationSyntaxReference?.GetSyntax( ct ).GetLocation();
            return new RecordSet( ImmutableArray<RecordInfo>.Empty,
                                  ImmutableArray.Create( new DiagnosticInfo( Diagnostics.GenerateImmutableWithoutEffect, location,
                                                                             record.ToDisplayString( TypeMapper.FullyQualifiedNoGlobal ) ) ) );
        }
        var found = new Dictionary<string, RecordInfo>();
        var diagnostics = new List<DiagnosticInfo>();
        CollectRecords( record, wk.Value, record.Locations.FirstOrDefault(), found, diagnostics, ct );
        return new RecordSet( found.Values.OrderBy( r => r.HintName ).ToImmutableArray(), diagnostics.ToImmutableArray() );
    }

    // The records of this assembly that the [AlsoRegisterType<...>] and [OptionalAlsoRegisterType<...>] (and their
    // specializations) of a type reach: their targets are the generic arguments of the closed base attribute.
    static RecordSet GetRegisteredRecords( GeneratorSyntaxContext ctx, CancellationToken ct )
    {
        var wk = WellKnownSymbols.TryCreate( ctx.SemanticModel.Compilation );
        if( wk is null || ctx.SemanticModel.GetDeclaredSymbol( ctx.Node, ct ) is not INamedTypeSymbol symbol ) return default;
        var found = new Dictionary<string, RecordInfo>();
        var diagnostics = new List<DiagnosticInfo>();
        foreach( var a in symbol.GetAttributes() )
        {
            // The attributes of the other declarations of a partial type are handled with them.
            var syntax = a.ApplicationSyntaxReference;
            if( syntax == null || syntax.SyntaxTree != ctx.Node.SyntaxTree || !ctx.Node.Span.Contains( syntax.Span ) ) continue;
            if( FindAlsoRegisterType( a.AttributeClass ) is { } also )
            {
                var location = syntax.GetSyntax( ct ).GetLocation();
                foreach( var t in also.TypeArguments )
                {
                    CollectRecords( t, wk.Value, location, found, diagnostics, ct );
                }
            }
        }
        return new RecordSet( found.Values.OrderBy( r => r.HintName ).ToImmutableArray(), diagnostics.ToImmutableArray() );

        // The closed CK.Core.AlsoRegisterTypeAttribute<...> or OptionalAlsoRegisterTypeAttribute<...> of an attribute class
        // (itself or a base class).
        static INamedTypeSymbol? FindAlsoRegisterType( INamedTypeSymbol? c )
        {
            for( ; c != null; c = c.BaseType )
            {
                if( c.IsGenericType
                    && c.Name is "AlsoRegisterTypeAttribute" or "OptionalAlsoRegisterTypeAttribute"
                    && c.ContainingNamespace.ToDisplayString() == "CK.Core" )
                {
                    return c;
                }
            }
            return null;
        }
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

        // The engine's own interfaces ([StObjGen], in the G0.cs that a host compiles) are not Pocos of the developer:
        // the engine's Poco classes implement them and have no twin for them.
        if( symbol.GetAttributes().Any( a => a.AttributeClass?.ToDisplayString() == "CK.Core.StObjGenAttribute" ) ) return null;

        // The properties of the base Pocos are on their twins: a twin property with the same name hides one (new).
        var inherited = symbol.AllInterfaces.Where( i => !SymbolEqualityComparer.Default.Equals( i, wk.IPoco ) && TypeMapper.IsIPoco( i, wk ) )
                                            .SelectMany( i => i.GetMembers().OfType<IPropertySymbol>() )
                                            .Where( p => !p.IsStatic )
                                            .Select( p => p.Name )
                                            .ToImmutableHashSet();

        // Collect declared properties.
        var properties = ImmutableArray.CreateBuilder<PropertyInfo>();
        var records = new Dictionary<string, RecordInfo>();
        var diagnostics = new List<DiagnosticInfo>();
        var usings = ImmutableHashSet.CreateBuilder<string>();
        var namespaceUsings = ImmutableHashSet.CreateBuilder<string>();
        foreach( var member in symbol.GetMembers() )
        {
            // A static property is not a field of the Poco.
            if( member is IPropertySymbol prop && !prop.IsStatic )
            {
                var typeName = TypeMapper.MapType( prop.Type, wk );
                CollectRecords( prop.Type, wk, prop.Locations.FirstOrDefault(), records, diagnostics, ct );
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
        var genericBaseAttributes = ImmutableArray.CreateBuilder<string>();
        foreach( var directBase in symbol.Interfaces )
        {
            if( SymbolEqualityComparer.Default.Equals( directBase, wk.IPoco ) ) continue;
            if( TypeMapper.IsIPoco( directBase, wk ) )
            {
                baseImmutableTypes.Add( TypeMapper.MapPocoToImmutable( directBase ) );
                if( directBase.IsGenericType )
                {
                    AddGenericBaseAttribute( directBase );
                    // The generic Poco bases of a generic base (IListQuery<T> : ICmd<List<T>>) are declared here too: they
                    // hold this interface's arguments (Roslyn substitutes them with their "?" and tuple names).
                    foreach( var reached in directBase.AllInterfaces )
                    {
                        if( reached.IsGenericType && TypeMapper.IsIPoco( reached, wk ) ) AddGenericBaseAttribute( reached );
                    }
                }
                // The type arguments of a generic Poco base are Poco types (a command's result type for instance).
                foreach( var t in directBase.TypeArguments ) CollectRecords( t, wk, symbol.Locations.FirstOrDefault(), records, diagnostics, ct );
            }
        }

        var containingTypes = GetContainingTypes( symbol );

        return new PocoInfo( GetHintName( symbol ), GetDocumentation( symbol, "", ct ), GetAccessibility( symbol ), symbol.Name, immutableName,
                             GetTypeParameters( symbol, withVariance: true ), GetTypeParameters( symbol, withVariance: false ), ns,
                             containingTypes, properties.ToImmutable(), baseImmutableTypes.ToImmutable(), genericBaseAttributes.ToImmutable(),
                             usings.OrderBy( u => u ).ToImmutableArray(), namespaceUsings.OrderBy( u => u ).ToImmutableArray(),
                             records.Values.OrderBy( r => r.HintName ).ToImmutableArray(), diagnostics.ToImmutableArray() );

        void AddGenericBaseAttribute( INamedTypeSymbol genericBase )
        {
            var attribute = GetGenericBaseAttribute( genericBase );
            if( attribute != null && !genericBaseAttributes.Contains( attribute ) ) genericBaseAttributes.Add( attribute );
        }
    }

    // The [PocoGenericBase] of a generic Poco base declared by a Poco interface: the nullability and the tuple names of
    // its type arguments, as declared, that reflection can't read on the interface. Null (no attribute, the engine
    // falls back on the bare types) when an argument holds a type parameter (typeof can't name it) or comes from a
    // nullable disabled context.
    static string? GetGenericBaseAttribute( INamedTypeSymbol genericBase )
    {
        var flags = new List<byte>();
        var names = new List<string?>();
        bool hasName = false;
        foreach( var t in genericBase.TypeArguments )
        {
            if( !Describe( t, flags, names, ref hasName ) ) return null;
        }
        var b = new StringBuilder( "[global::CK.Core.PocoGenericBase( typeof( " )
                    .Append( genericBase.ToDisplayString( _typeOfFormat ) )
                    .Append( " ), new byte[] " );
        AppendItems( b, flags.Select( f => f.ToString( CultureInfo.InvariantCulture ) ) );
        b.Append( ", new string?[] " );
        AppendItems( b, hasName ? names.Select( n => n == null ? "null" : $"\"{n}\"" ) : Enumerable.Empty<string>() );
        return b.Append( " )]" ).ToString();

        static void AppendItems( StringBuilder b, IEnumerable<string> items )
        {
            var text = string.Join( ", ", items );
            b.Append( text.Length == 0 ? "{ }" : $"{{ {text} }}" );
        }
    }

    // Fully qualified, without the "?" of the reference types and without tuple names: what typeof accepts.
    static readonly SymbolDisplayFormat _typeOfFormat = SymbolDisplayFormat.FullyQualifiedFormat
                                                            .AddMiscellaneousOptions( SymbolDisplayMiscellaneousOptions.ExpandValueTuple );

    // The compiler's nullable flags (the format NullabilityInfoContext reads) and tuple element names of a type.
    static bool Describe( ITypeSymbol t, List<byte> flags, List<string?> names, ref bool hasName )
    {
        switch( t )
        {
            case IArrayTypeSymbol a:
                if( !AddReferenceFlag( a, flags ) ) return false;
                return Describe( a.ElementType, flags, names, ref hasName );
            case INamedTypeSymbol n when n.IsValueType:
                if( n.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T )
                {
                    return Describe( n.TypeArguments[0], flags, names, ref hasName );
                }
                if( n.IsTupleType )
                {
                    // shortcut: a tuple of more than 7 elements (its Rest) gets no attribute, the engine falls back on the bare type.
                    if( n.TupleElements.Length > 7 ) return false;
                    flags.Add( 0 );
                    foreach( var e in n.TupleElements )
                    {
                        bool named = e.IsExplicitlyNamedTupleElement;
                        names.Add( named ? e.Name : null );
                        hasName |= named;
                    }
                    foreach( var e in n.TupleElements )
                    {
                        if( !Describe( e.Type, flags, names, ref hasName ) ) return false;
                    }
                    return true;
                }
                if( !IsGeneric( n ) ) return true;
                flags.Add( 0 );
                return DescribeTypeArguments( n, flags, names, ref hasName );
            case INamedTypeSymbol n:
                if( !AddReferenceFlag( n, flags ) ) return false;
                return DescribeTypeArguments( n, flags, names, ref hasName );
            default:
                // A type parameter (or anything typeof can't name).
                return false;
        }

        static bool AddReferenceFlag( ITypeSymbol t, List<byte> flags )
        {
            if( t.NullableAnnotation == NullableAnnotation.None ) return false;
            flags.Add( t.NullableAnnotation == NullableAnnotation.Annotated ? (byte)2 : (byte)1 );
            return true;
        }

        static bool IsGeneric( INamedTypeSymbol n ) => n.IsGenericType || (n.ContainingType != null && IsGeneric( n.ContainingType ));

        // The type arguments of the containing types first, as the compiler (and Type.GetGenericArguments) order them.
        static bool DescribeTypeArguments( INamedTypeSymbol n, List<byte> flags, List<string?> names, ref bool hasName )
        {
            if( n.ContainingType != null && !DescribeTypeArguments( n.ContainingType, flags, names, ref hasName ) ) return false;
            foreach( var a in n.TypeArguments )
            {
                if( !Describe( a, flags, names, ref hasName ) ) return false;
            }
            return true;
        }
    }

    // The records of this assembly that need a twin and that this type reaches: through nullable, arrays, type
    // arguments, tuple elements and the members of the records it finds. A record of another assembly that needs a
    // twin and has none is an error, at the location of its use.
    static void CollectRecords( ITypeSymbol type, WellKnownSymbols wk, Location? location, Dictionary<string, RecordInfo> found, List<DiagnosticInfo> diagnostics, CancellationToken ct )
    {
        if( type is IArrayTypeSymbol a )
        {
            CollectRecords( a.ElementType, wk, location, found, diagnostics, ct );
            return;
        }
        if( type is not INamedTypeSymbol n ) return;
        if( n.IsTupleType )
        {
            foreach( var e in n.TupleElements ) CollectRecords( e.Type, wk, location, found, diagnostics, ct );
            return;
        }
        if( n.IsGenericType )
        {
            foreach( var t in n.TypeArguments ) CollectRecords( t, wk, location, found, diagnostics, ct );
            return;
        }
        if( !RecordTwins.NeedsTwin( n, wk ) ) return;
        if( !SymbolEqualityComparer.Default.Equals( n.ContainingAssembly, wk.Assembly ) )
        {
            if( !RecordTwins.HasTwin( n, wk ) )
            {
                diagnostics.Add( new DiagnosticInfo( Diagnostics.MissingRecordTwin, location,
                                                     n.ToDisplayString( TypeMapper.FullyQualifiedNoGlobal ), n.ContainingAssembly.Name ) );
            }
            return;
        }
        var hintName = GetHintName( n );
        if( found.ContainsKey( hintName ) ) return;
        var members = ImmutableArray.CreateBuilder<PropertyInfo>();
        // Registered first: a member may reach this record again (through a collection).
        found.Add( hintName, default );
        foreach( var m in RecordTwins.GetMembers( n ) )
        {
            var t = RecordTwins.GetMemberType( m );
            members.Add( new PropertyInfo( m.Name, TypeMapper.MapType( t, wk ), GetDocumentation( m, "    ", ct ), false, null ) );
            CollectRecords( t, wk, m.Locations.FirstOrDefault(), found, diagnostics, ct );
        }
        found[hintName] = new RecordInfo( hintName, GetDocumentation( n, "", ct ), GetAccessibility( n ), "Immutable" + n.Name,
                                          n.ContainingNamespace.IsGlobalNamespace ? null : n.ContainingNamespace.ToDisplayString(),
                                          GetContainingTypes( n ), members.ToImmutable() );
    }

    // The containing types of a nested type, from the outermost one: the generated code reopens them.
    static ImmutableArray<string> GetContainingTypes( INamedTypeSymbol symbol )
    {
        var containingTypes = ImmutableArray.CreateBuilder<string>();
        for( var c = symbol.ContainingType; c != null; c = c.ContainingType )
        {
            containingTypes.Insert( 0, GetPartialDeclaration( c ) );
        }
        return containingTypes.ToImmutable();
    }

    static string GenerateRecordSource( RecordInfo info )
    {
        var sb = OpenFile( info.Namespace, info.ContainingTypes, ImmutableArray<string>.Empty, ImmutableArray<string>.Empty );
        sb.Append( info.Documentation );
        sb.Append( info.Accessibility ).Append( " readonly record struct " ).AppendLine( info.TwinName );
        sb.AppendLine( "{" );
        foreach( var m in info.Members )
        {
            sb.Append( m.Documentation );
            sb.Append( "    public " ).Append( m.TypeDisplayName ).Append( ' ' ).Append( m.Name ).AppendLine( " { get; init; }" );
        }
        sb.AppendLine( "}" );
        return CloseFile( sb, info.Namespace, info.ContainingTypes );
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
        foreach( var a in info.GenericBaseAttributes ) sb.AppendLine( a );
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
        => OpenFile( info.Namespace, info.ContainingTypes,
                     withUsings ? info.Usings : ImmutableArray<string>.Empty,
                     withUsings ? info.NamespaceUsings : ImmutableArray<string>.Empty );

    static StringBuilder OpenFile( string? ns, ImmutableArray<string> containingTypes, ImmutableArray<string> usings, ImmutableArray<string> namespaceUsings )
    {
        var sb = new StringBuilder().AppendLine( "// <auto-generated/>" ).AppendLine( "#nullable enable" );
        foreach( var u in usings ) sb.AppendLine( u );
        if( ns != null ) sb.Append( "namespace " ).AppendLine( ns ).AppendLine( "{" );
        foreach( var u in namespaceUsings ) sb.AppendLine( u );
        foreach( var c in containingTypes ) sb.AppendLine( c ).AppendLine( "{" );
        return sb;
    }

    static string CloseFile( StringBuilder sb, PocoInfo info ) => CloseFile( sb, info.Namespace, info.ContainingTypes );

    static string CloseFile( StringBuilder sb, string? ns, ImmutableArray<string> containingTypes )
    {
        for( int i = 0; i < containingTypes.Length; i++ ) sb.AppendLine( "}" );
        if( ns != null ) sb.AppendLine( "}" );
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
        public readonly ImmutableArray<string> GenericBaseAttributes;
        public readonly ImmutableArray<string> Usings;
        public readonly ImmutableArray<string> NamespaceUsings;
        public readonly ImmutableArray<RecordInfo> Records;
        public readonly ImmutableArray<DiagnosticInfo> Diagnostics;

        public PocoInfo( string hintName, string documentation, string accessibility, string originalName, string immutableName, string typeParameters, string typeArguments, string? ns, ImmutableArray<string> containingTypes, ImmutableArray<PropertyInfo> properties, ImmutableArray<string> baseImmutableTypes, ImmutableArray<string> genericBaseAttributes, ImmutableArray<string> usings, ImmutableArray<string> namespaceUsings, ImmutableArray<RecordInfo> records, ImmutableArray<DiagnosticInfo> diagnostics )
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
            GenericBaseAttributes = genericBaseAttributes;
            Usings = usings;
            NamespaceUsings = namespaceUsings;
            Records = records;
            Diagnostics = diagnostics;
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
            && GenericBaseAttributes.SequenceEqual( other.GenericBaseAttributes )
            && Usings.SequenceEqual( other.Usings )
            && NamespaceUsings.SequenceEqual( other.NamespaceUsings )
            && Properties.SequenceEqual( other.Properties )
            && Records.SequenceEqual( other.Records )
            && Diagnostics.SequenceEqual( other.Diagnostics );

        public override bool Equals( object? obj ) => obj is PocoInfo other && Equals( other );
        public override int GetHashCode() => (ImmutableName?.GetHashCode() ?? 0) ^ BaseImmutableTypes.Length;
    }

    // Records and diagnostics of a provider (a default one is empty).
    readonly struct RecordSet : IEquatable<RecordSet>
    {
        readonly ImmutableArray<RecordInfo> _records;
        readonly ImmutableArray<DiagnosticInfo> _diagnostics;

        public RecordSet( ImmutableArray<RecordInfo> records, ImmutableArray<DiagnosticInfo> diagnostics )
        {
            _records = records;
            _diagnostics = diagnostics;
        }

        public ImmutableArray<RecordInfo> Records => _records.IsDefault ? ImmutableArray<RecordInfo>.Empty : _records;
        public ImmutableArray<DiagnosticInfo> Diagnostics => _diagnostics.IsDefault ? ImmutableArray<DiagnosticInfo>.Empty : _diagnostics;

        public bool Equals( RecordSet other ) => Records.SequenceEqual( other.Records ) && Diagnostics.SequenceEqual( other.Diagnostics );
        public override bool Equals( object? obj ) => obj is RecordSet other && Equals( other );
        public override int GetHashCode() => Records.Length ^ (Diagnostics.Length << 16);
    }

    // A record twin: its members are PropertyInfo without body.
    readonly struct RecordInfo : IEquatable<RecordInfo>
    {
        public readonly string HintName;
        public readonly string Documentation;
        public readonly string Accessibility;
        public readonly string TwinName;
        public readonly string? Namespace;
        public readonly ImmutableArray<string> ContainingTypes;
        public readonly ImmutableArray<PropertyInfo> Members;

        public RecordInfo( string hintName, string documentation, string accessibility, string twinName, string? ns, ImmutableArray<string> containingTypes, ImmutableArray<PropertyInfo> members )
        {
            HintName = hintName;
            Documentation = documentation;
            Accessibility = accessibility;
            TwinName = twinName;
            Namespace = ns;
            ContainingTypes = containingTypes;
            Members = members;
        }

        public bool Equals( RecordInfo other )
            => HintName == other.HintName
            && Documentation == other.Documentation
            && Accessibility == other.Accessibility
            && TwinName == other.TwinName
            && Namespace == other.Namespace
            && ContainingTypes.SequenceEqual( other.ContainingTypes )
            && Members.SequenceEqual( other.Members );

        public override bool Equals( object? obj ) => obj is RecordInfo other && Equals( other );
        public override int GetHashCode() => HintName?.GetHashCode() ?? 0;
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
