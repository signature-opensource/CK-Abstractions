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
    [Test]
    public void GenerateImmutable_forces_the_twin_of_an_unused_record()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            namespace TestApp;
            [CK.Core.GenerateImmutable] public record struct Alone( System.Collections.Generic.List<string> L );
            """ );
        diagnostics.ShouldBeEmpty();
        generated.ShouldContain( s => s.Contains( "public readonly record struct ImmutableAlone" ) );
    }

    [Test]
    public void GenerateImmutable_without_effect_is_a_warning()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            namespace TestApp;
            [CK.Core.GenerateImmutable] public record struct Useless( int X );
            """ );
        var d = diagnostics.ShouldHaveSingleItem();
        d.Id.ShouldBe( "CKIMM002" );
        d.Severity.ShouldBe( DiagnosticSeverity.Warning );
        d.GetMessage().ShouldContain( "TestApp.Useless" );
        generated.ShouldNotContain( s => s.Contains( "ImmutableUseless" ) );
    }

    [Test]
    public void a_record_registered_by_AlsoRegisterType_gets_a_twin()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            namespace TestApp;
            public record struct Registered( System.Collections.Generic.List<string> L );
            [CK.Core.AlsoRegisterType<Registered>] public partial interface IHost : CK.Core.IPoco { }
            public record struct Registered2( System.Collections.Generic.List<string> L );
            public record struct Registered3( System.Collections.Generic.List<string> L );
            [CK.Core.AlsoRegisterType<int, Registered2>, CK.Core.OptionalAlsoRegisterType<Registered3>] public class SomeClass { }
            public record struct Registered4( System.Collections.Generic.List<string> L );
            public sealed class SpecializedAttribute<T> : CK.Core.AlsoRegisterTypeAttribute<T> { }
            [Specialized<Registered4>] public class OtherClass { }
            """ );
        diagnostics.ShouldBeEmpty();
        generated.ShouldContain( s => s.Contains( "public readonly record struct ImmutableRegistered" + System.Environment.NewLine ) );
        generated.ShouldContain( s => s.Contains( "public readonly record struct ImmutableRegistered2" ) );
        generated.ShouldContain( s => s.Contains( "public readonly record struct ImmutableRegistered3" ) );
        generated.ShouldContain( s => s.Contains( "public readonly record struct ImmutableRegistered4" ) );
    }

    [Test]
    public void a_record_used_as_type_argument_of_a_generic_Poco_base_gets_a_twin()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            namespace TestApp;
            public partial interface IGen<T> : CK.Core.IPoco { }
            public record struct Arg( System.Collections.Generic.List<int> L );
            public partial interface IUse : IGen<Arg> { }
            """ );
        diagnostics.ShouldBeEmpty();
        generated.ShouldContain( s => s.Contains( "public readonly record struct ImmutableArg" ) );
        // The type argument of the base twin is the declared one: IImmutableGen<T> is the twin of IGen<T>.
        Source( generated, "interface IImmutableUse" ).ShouldContain( "TestApp.IImmutableGen<TestApp.Arg>" );
    }
    [Test]
    public void a_record_of_another_assembly_uses_its_twin()
    {
        var lib = GeneratorTestHelper.CompileLibrary( "Lib", """
            namespace Lib;
            public record struct LibRec( System.Collections.Generic.List<string> L );
            public partial interface ILibPoco : CK.Core.IPoco { ref LibRec R { get; } }
            """ );
        var (diagnostics, generated) = GeneratorTestHelper.Compile( [lib], """
            namespace TestApp;
            public partial interface IUser : CK.Core.IPoco { ref Lib.LibRec R2 { get; } }
            """ );
        diagnostics.ShouldBeEmpty();
        Source( generated, "interface IImmutableUser" ).ShouldContain( "Lib.ImmutableLibRec R2 { get; }" );
        generated.ShouldNotContain( s => s.Contains( "record struct ImmutableLibRec" ) );
    }

    [Test]
    public void a_record_of_another_assembly_without_twin_is_an_error()
    {
        var lib = GeneratorTestHelper.CompileLibrary( "Lib2", """
            namespace Lib2;
            public record struct Bare( System.Collections.Generic.List<string> L );
            """ );
        var (diagnostics, generated) = GeneratorTestHelper.Compile( [lib], """
            namespace TestApp;
            public partial interface IUser : CK.Core.IPoco { ref Lib2.Bare B { get; } }
            """ );
        var errors = diagnostics.Where( d => d.Severity == DiagnosticSeverity.Error ).ToArray();
        errors.ShouldNotBeEmpty();
        errors.ShouldAllBe( d => d.Id == "CKIMM001" );
        var message = errors[0].GetMessage();
        message.ShouldContain( "Lib2.Bare" );
        message.ShouldContain( "'Lib2'" );
        message.ShouldContain( "[GenerateImmutable]" );
        Source( generated, "interface IImmutableUser" ).ShouldContain( "Lib2.Bare B { get; }" );
    }

    [Test]
    public void GenerateImmutable_in_the_library_fixes_it()
    {
        var lib = GeneratorTestHelper.CompileLibrary( "Lib2", """
            namespace Lib2;
            [CK.Core.GenerateImmutable] public record struct Bare( System.Collections.Generic.List<string> L );
            """ );
        var (diagnostics, generated) = GeneratorTestHelper.Compile( [lib], """
            namespace TestApp;
            public partial interface IUser : CK.Core.IPoco { ref Lib2.Bare B { get; } }
            """ );
        diagnostics.ShouldBeEmpty();
        Source( generated, "interface IImmutableUser" ).ShouldContain( "Lib2.ImmutableBare B { get; }" );
    }
}
