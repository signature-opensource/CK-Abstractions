using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Immutable;
using Shouldly;

namespace CK.Poco.Immutable.Generator.Tests;

public static class GeneratorTestHelper
{
    static readonly MetadataReference[] _baseReferences;

    static GeneratorTestHelper()
    {
        var assemblies = new[]
        {
            typeof( object ).Assembly,                                    // mscorlib / System.Runtime
            typeof( CK.Core.IPoco ).Assembly,                             // CK.Abstractions
        };
        var refs = new List<MetadataReference>();
        foreach( var asm in assemblies )
        {
            refs.Add( MetadataReference.CreateFromFile( asm.Location ) );
        }
        // Add System.Runtime for netcoreapp
        var runtimeDir = System.IO.Path.GetDirectoryName( typeof( object ).Assembly.Location )!;
        refs.Add( MetadataReference.CreateFromFile( System.IO.Path.Combine( runtimeDir, "System.Runtime.dll" ) ) );
        refs.Add( MetadataReference.CreateFromFile( System.IO.Path.Combine( runtimeDir, "System.Collections.dll" ) ) );
        refs.Add( MetadataReference.CreateFromFile( System.IO.Path.Combine( runtimeDir, "System.Linq.dll" ) ) );
        _baseReferences = refs.ToArray();
    }

    public static (ImmutableArray<Diagnostic> Diagnostics, string[] GeneratedSources) RunGenerator( string source )
    {
        var (diagnostics, generated, _) = Run( new CSharpParseOptions( LanguageVersion.Latest ), source );
        return (diagnostics, generated);
    }

    /// <summary>
    /// Runs the generator, then compiles the sources with the generated code (nullable enabled, like the stack).
    /// </summary>
    /// <returns>
    /// The generator's diagnostics and the errors and warnings of the compilation, the generated sources.
    /// </returns>
    public static (Diagnostic[] Diagnostics, string[] GeneratedSources) Compile( params string[] sources )
        => Compile( LanguageVersion.Latest, sources );

    /// <inheritdoc cref="Compile(string[])"/>
    public static (Diagnostic[] Diagnostics, string[] GeneratedSources) Compile( LanguageVersion languageVersion, params string[] sources )
        => Compile( new CSharpParseOptions( languageVersion ), sources );

    /// <inheritdoc cref="Compile(string[])"/>
    public static (Diagnostic[] Diagnostics, string[] GeneratedSources) Compile( CSharpParseOptions parseOptions, params string[] sources )
    {
        var (diagnostics, generated, output) = Run( parseOptions, sources );
        var all = diagnostics.Concat( output.GetDiagnostics().Where( d => d.Severity >= DiagnosticSeverity.Warning ) ).ToArray();
        return (all, generated);
    }

    /// <summary>
    /// Runs the generator.
    /// </summary>
    /// <returns>The generator's diagnostics, the generated sources and the compilation that contains them.</returns>
    public static (ImmutableArray<Diagnostic> Diagnostics, string[] GeneratedSources, Compilation Output) Run( CSharpParseOptions parseOptions, params string[] sources )
        => Run( parseOptions, "TestAssembly", [], sources );

    /// <summary>
    /// Runs the generator on a library, compiles it and returns a reference to its image: the generated code is in it.
    /// </summary>
    public static MetadataReference CompileLibrary( string assemblyName, string source )
    {
        var (diagnostics, _, output) = Run( new CSharpParseOptions( LanguageVersion.Latest ), assemblyName, [], source );
        diagnostics.ShouldBeEmpty();
        using var stream = new System.IO.MemoryStream();
        var result = output.Emit( stream );
        result.Diagnostics.Where( d => d.Severity >= DiagnosticSeverity.Warning ).ShouldBeEmpty();
        result.Success.ShouldBeTrue();
        return MetadataReference.CreateFromImage( stream.ToArray() );
    }

    /// <summary>
    /// Like <see cref="Compile(string[])"/>, with references to libraries (see <see cref="CompileLibrary"/>).
    /// </summary>
    public static (Diagnostic[] Diagnostics, string[] GeneratedSources) Compile( MetadataReference[] references, params string[] sources )
    {
        var (diagnostics, generated, output) = Run( new CSharpParseOptions( LanguageVersion.Latest ), "TestAssembly", references, sources );
        var all = diagnostics.Concat( output.GetDiagnostics().Where( d => d.Severity >= DiagnosticSeverity.Warning ) ).ToArray();
        return (all, generated);
    }

    static (ImmutableArray<Diagnostic> Diagnostics, string[] GeneratedSources, Compilation Output) Run( CSharpParseOptions parseOptions, string assemblyName, MetadataReference[] references, params string[] sources )
    {
        var compilation = CSharpCompilation.Create(
            assemblyName,
            sources.Select( s => CSharpSyntaxTree.ParseText( s, parseOptions ) ),
            _baseReferences.Concat( references ),
            new CSharpCompilationOptions( OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable ) );

        var generator = new ImmutablePocoGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create( [generator.AsSourceGenerator()], parseOptions: parseOptions );
        driver = driver.RunGeneratorsAndUpdateCompilation( compilation, out var outputCompilation, out var diagnostics );

        var runResult = driver.GetRunResult();
        var generatedSources = runResult.GeneratedTrees
            .Select( t => t.GetText().ToString() )
            .ToArray();

        return (diagnostics, generatedSources, outputCompilation);
    }
}
