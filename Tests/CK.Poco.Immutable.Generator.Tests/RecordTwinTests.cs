using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using Shouldly;
using System.Linq;

namespace CK.Poco.Immutable.Generator.Tests;

/// <summary>
/// A named record that holds a Poco or a collection gets a read-only twin <c>ImmutableX</c>, generated in the assembly
/// that declares the record: when a Poco of that assembly uses it, or when it has <c>[GenerateImmutable]</c>.
/// </summary>
public class RecordTwinTests
{
    const string _source = """
        namespace TestApp;
        public record struct Tagged( string Name, System.Collections.Generic.List<string> Tags, IItem? Owner );
        public record struct Plain( int X, string Y );
        public record struct WithAny( object? Any );
        public record struct Outer( Tagged Inner, int Count );
        public struct NotEquatable { public System.Collections.Generic.List<int> L; }
        public partial class Holder { public record struct Inner( System.Collections.Generic.List<int> Values ); }
        public partial interface IItem : CK.Core.IPoco { string Name { get; set; } }
        public partial interface IDoc : CK.Core.IPoco
        {
            ref Tagged Rec { get; }
            Tagged? Opt { get; set; }
            System.Collections.Generic.IList<Tagged> Recs { get; }
            ref (Tagged T, int N) Pair { get; }
            ref Outer Out { get; }
            ref Plain P { get; }
            ref WithAny W { get; }
            ref NotEquatable N { get; }
            ref Holder.Inner In { get; }
        }
        """;

    static string Source( string[] generated, string marker ) => generated.Single( s => s.Contains( marker ) );

    [Test]
    public void a_record_used_by_a_Poco_gets_a_read_only_twin()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( _source );
        diagnostics.ShouldBeEmpty();
        var twin = Source( generated, "record struct ImmutableTagged" );
        twin.ShouldContain( "public readonly record struct ImmutableTagged" );
        twin.ShouldContain( "public string Name { get; init; }" );
        twin.ShouldContain( "public System.Collections.Generic.IReadOnlyList<string> Tags { get; init; }" );
        twin.ShouldContain( "public TestApp.IImmutableItem? Owner { get; init; }" );
    }

    [Test]
    public void the_Poco_twin_uses_the_record_twins()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( _source );
        diagnostics.ShouldBeEmpty();
        var doc = Source( generated, "interface IImmutableDoc" );
        doc.ShouldContain( "TestApp.ImmutableTagged Rec { get; }" );
        doc.ShouldContain( "TestApp.ImmutableTagged? Opt { get; }" );
        doc.ShouldContain( "System.Collections.Generic.IReadOnlyList<TestApp.ImmutableTagged> Recs { get; }" );
        doc.ShouldContain( "(TestApp.ImmutableTagged T, int N) Pair { get; }" );
        doc.ShouldContain( "TestApp.ImmutableOuter Out { get; }" );
        doc.ShouldContain( "TestApp.Plain P { get; }" );
        doc.ShouldContain( "TestApp.WithAny W { get; }" );
        doc.ShouldContain( "TestApp.NotEquatable N { get; }" );
        doc.ShouldContain( "TestApp.Holder.ImmutableInner In { get; }" );
    }

    [Test]
    public void only_records_that_need_a_twin_get_one()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( _source );
        diagnostics.ShouldBeEmpty();
        // Outer holds a Tagged: it needs a twin too. Inner is nested: its twin is nested in the reopened Holder.
        Source( generated, "record struct ImmutableOuter" ).ShouldContain( "public TestApp.ImmutableTagged Inner { get; init; }" );
        Source( generated, "record struct ImmutableInner" ).ShouldContain( "partial class Holder" );
        // Basic values, an object, or a struct that is not a record of the Poco type system: no twin.
        generated.ShouldNotContain( s => s.Contains( "ImmutablePlain" ) );
        generated.ShouldNotContain( s => s.Contains( "ImmutableWithAny" ) );
        generated.ShouldNotContain( s => s.Contains( "ImmutableNotEquatable" ) );
    }

    [Test]
    public void twins_are_in_the_namespace_of_their_original()
    {
        var (diagnostics, _, output) = GeneratorTestHelper.Run( new CSharpParseOptions( LanguageVersion.Latest ), _source );
        diagnostics.ShouldBeEmpty();
        Check( "TestApp.IImmutableDoc", "TestApp.IDoc" );
        Check( "TestApp.ImmutableTagged", "TestApp.Tagged" );
        Check( "TestApp.Holder+ImmutableInner", "TestApp.Holder+Inner" );

        void Check( string twinName, string originalName )
        {
            var twin = output.GetTypeByMetadataName( twinName ).ShouldNotBeNull( twinName );
            var original = output.GetTypeByMetadataName( originalName ).ShouldNotBeNull( originalName );
            SymbolEqualityComparer.Default.Equals( twin.ContainingNamespace, original.ContainingNamespace ).ShouldBeTrue( twinName );
            SymbolEqualityComparer.Default.Equals( twin.ContainingType, original.ContainingType ).ShouldBeTrue( twinName );
        }
    }
}
