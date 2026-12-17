using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using Shouldly;
using System.Linq;

namespace CK.Poco.Immutable.Generator.Tests;

public class GenericBaseAttributeTests
{
    const string Header = """
        using CK.Core;
        using System.Collections.Generic;

        namespace TestApp;

        public partial class Outer
        {
            [CKTypeDefiner]
            public partial interface ICmd<out TResult> : IPoco { }

            public partial interface IItem : IPoco { }

        """;

    static string Source( params string[] declarations ) => Header + string.Join( "\n", declarations ) + "\n}\n";

    static string Partial( string[] generated, string name )
        => generated.Single( s => s.Contains( $"partial interface {name}\n" ) || s.Contains( $"partial interface {name}\r\n" ) );

    [TestCase( "string", "1", "" )]
    [TestCase( "string?", "2", "" )]
    [TestCase( "List<string?>?", "2, 2", "" )]
    [TestCase( "string?[]", "1, 2", "" )]
    [TestCase( "Dictionary<string, List<int?>>", "1, 1, 1", "" )]
    [TestCase( "int", "", "" )]
    [TestCase( "int?", "", "" )]
    [TestCase( "(string A, List<string>? B)", "0, 1, 2, 1", "\"A\", \"B\"" )]
    [TestCase( "(int, string)?", "0, 1", "" )]
    [TestCase( "(int A, (string B, int) C)", "0, 0, 1", "\"A\", \"C\", \"B\", null" )]
    [TestCase( "Outer.IItem?", "2", "" )]
    public void the_flags_and_names_describe_the_declared_argument( string declared, string flags, string names )
    {
        var source = Source( $"public partial interface ICmdX : ICmd<{declared}> {{ }}" );
        var (diagnostics, generated) = GeneratorTestHelper.Compile( source );
        diagnostics.ShouldBeEmpty();
        Partial( generated, "ICmdX" ).ShouldContain( $"new byte[] {Items( flags )}, new string?[] {Items( names )} )]" );
    }

    static string Items( string items ) => items.Length == 0 ? "{ }" : $"{{ {items} }}";

    [Test]
    public void two_instances_of_one_definition_give_two_attributes()
    {
        var source = Source( "public partial interface IBoth : ICmd<string>, ICmd<int> { }" );
        var (diagnostics, generated) = GeneratorTestHelper.Compile( source );
        diagnostics.ShouldBeEmpty();
        var partial = Partial( generated, "IBoth" );
        partial.Split( '\n' ).Count( l => l.Contains( "PocoGenericBase(" ) ).ShouldBe( 2 );
        partial.ShouldContain( "new byte[] { 1 }, new string?[] { } )]" );
        partial.ShouldContain( "new byte[] { }, new string?[] { } )]" );
    }

    [Test]
    public void no_attribute_for_an_inherited_base_a_type_parameter_or_a_disabled_context()
    {
        var source = Source( "public partial interface IGetString : ICmd<string> { }",
                             "public partial interface IChild : IGetString { }",
                             "[CKTypeDefiner] public partial interface IMid<T> : ICmd<T> { }",
                             "#nullable disable",
                             "public partial interface IOld : ICmd<string> { }",
                             "#nullable restore" );
        var (diagnostics, generated) = GeneratorTestHelper.Compile( source );
        diagnostics.ShouldBeEmpty();
        Partial( generated, "IGetString" ).ShouldContain( "PocoGenericBase(" );
        Partial( generated, "IChild" ).ShouldNotContain( "PocoGenericBase" );
        generated.Single( s => s.Contains( "partial interface IMid<T>" ) ).ShouldNotContain( "PocoGenericBase" );
        Partial( generated, "IOld" ).ShouldNotContain( "PocoGenericBase" );
    }

    [Test]
    public void the_output_compiles_in_CSharp_8()
    {
        var source = Source( "public partial interface I1 : ICmd<string?> { }",
                             "public partial interface I2 : ICmd<List<string?>?> { }",
                             "public partial interface I3 : ICmd<string?[]> { }",
                             "public partial interface I4 : ICmd<Dictionary<string, List<int?>>> { }",
                             "public partial interface I5 : ICmd<(string A, List<string>? B)> { }",
                             "public partial interface I6 : ICmd<(int, string)?> { }",
                             "public partial interface I7 : ICmd<(int A, (string B, int) C)> { }",
                             "public partial interface I8 : ICmd<Outer.IItem?> { }" )
                     // C# 8 has no file-scoped namespace.
                     .Replace( "namespace TestApp;", "namespace TestApp {" ) + "}\n";
        var (diagnostics, generated) = GeneratorTestHelper.Compile( LanguageVersion.CSharp8, source );
        diagnostics.ShouldBeEmpty();
        generated.Count( s => s.Contains( "PocoGenericBase(" ) ).ShouldBe( 8 );
    }
}
