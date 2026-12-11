using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using Shouldly;
using System.Linq;
using System.Text.RegularExpressions;

namespace CK.Poco.Immutable.Generator.Tests;

/// <summary>
/// The twin members carry the documentation of the Poco: a copy when the compiler parses the documentation (the
/// "Gets or sets" of a property becomes "Gets"), else a reference to the Poco member.
/// </summary>
public class GeneratedDocumentationTests
{
    const string DocumentedPoco = """
        namespace TestApp;
        /// <summary>A user profile.</summary>
        public partial interface IUserProfile : CK.Core.IPoco
        {
            /// <summary>Gets or sets the name.</summary>
            string Name { get; set; }

            /// <summary>
            /// gets or sets the age, see <see cref="Name"/>.
            /// </summary>
            int Age { get; set; }
        }
        """;

    static readonly CSharpParseOptions _documented = new( LanguageVersion.Latest, DocumentationMode.Diagnose );
    static readonly CSharpParseOptions _undocumented = new( LanguageVersion.Latest, DocumentationMode.None );

    [Test]
    public void the_documentation_is_copied_and_a_property_Gets_or_sets_becomes_Gets()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( _documented, DocumentedPoco );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        var twin = generated.Single( s => s.Contains( "interface IImmutableUserProfile" ) );
        twin.ShouldContain( "/// <summary>A user profile.</summary>" );
        twin.ShouldContain( "/// <summary>Gets the name.</summary>" );
        twin.ShouldContain( "/// Gets the age, see <see cref=\"P:TestApp.IUserProfile.Name\"/>." );
        twin.ShouldNotContain( "or sets", Case.Insensitive );
    }

    [Test]
    public void the_members_of_IPoco_and_IImmutablePoco_are_referenced()
    {
        var (_, generated) = GeneratorTestHelper.Compile( _documented, DocumentedPoco );
        generated.Single( s => s.Contains( "interface IImmutableUserProfile" ) )
                 .ShouldContain( "/// <inheritdoc cref=\"M:CK.Core.IImmutablePoco.ToMutable\"/>" );
        generated.Single( s => s.Contains( "partial interface IUserProfile" ) )
                 .ShouldContain( "/// <inheritdoc cref=\"M:CK.Core.IPoco.ToImmutable\"/>" );
    }

    [Test]
    public void without_the_documentation_the_twin_references_the_Poco_members()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( _undocumented, DocumentedPoco );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        var twin = generated.Single( s => s.Contains( "interface IImmutableUserProfile" ) );
        twin.ShouldContain( "/// <inheritdoc cref=\"T:TestApp.IUserProfile\"/>" );
        twin.ShouldContain( "/// <inheritdoc cref=\"P:TestApp.IUserProfile.Name\"/>" );
    }

    [Test]
    public void an_undocumented_Poco_member_gives_no_warning_on_its_twin()
    {
        var (diagnostics, _) = GeneratorTestHelper.Compile( _documented, """
            namespace TestApp;
            public partial interface IBare : CK.Core.IPoco { int Value { get; set; } }
            """ );
        // The Poco warns on itself (CS1591), not its twin.
        diagnostics.ShouldNotBeEmpty();
        diagnostics.Where( d => d.Location.SourceTree?.FilePath.Contains( "CK.Poco.Immutable.Generator" ) is true )
                   .ShouldBeEmpty( string.Join( '\n', diagnostics ) );
    }

    [Test]
    public void every_referenced_member_exists()
    {
        // The compiler doesn't check a reference written as a documentation id ("P:..."): this test does.
        var (_, generated, output) = GeneratorTestHelper.Run( _undocumented, """
            using CK.Core;
            using System.Collections.Generic;
            namespace TestApp;
            [CKTypeDefiner] public partial interface ICommandOf<out TResult> : IPoco { List<TResult> Results { get; } }
            public static partial class Outer
            {
                public partial interface INested : ICommandOf<int> { int B { get; set; } }
            }
            """ );
        var ids = generated.SelectMany( s => Regex.Matches( s, "cref=\"([^\"]+)\"" ) ).Select( m => m.Groups[1].Value ).Distinct().ToArray();
        ids.Length.ShouldBe( 6 );
        foreach( var id in ids )
        {
            DocumentationCommentId.GetFirstSymbolForDeclarationId( id, output ).ShouldNotBeNull( id );
        }
    }
}
