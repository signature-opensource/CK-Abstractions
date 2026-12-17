using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using Shouldly;
using System;
using System.Linq;

namespace CK.Poco.Immutable.Generator.Tests;

/// <summary>
/// The generated code is compiled with the sources: these tests check what a project that declares Pocos sees.
/// </summary>
public class GeneratedCodeCompilesTests
{
    [Test]
    public void a_plain_Poco_compiles()
    {
        var (diagnostics, _) = GeneratorTestHelper.Compile( """
            using CK.Core;
            namespace TestApp;
            public partial interface IUserInfo : IPoco { string Name { get; set; } }
            static class Use { static IImmutableUserInfo F( IUserInfo p ) => p.ToImmutable(); }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
    }

    [Test]
    public void the_generated_code_compiles_in_CSharp_9()
    {
        var (diagnostics, _) = GeneratorTestHelper.Compile( LanguageVersion.CSharp9, """
            namespace TestApp
            {
                public partial interface IOld : CK.Core.IPoco { int Value { get; set; } }
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
    }

    [Test]
    public void the_generated_code_raises_no_documentation_warning_in_a_documented_project()
    {
        var (diagnostics, _) = GeneratorTestHelper.Compile( new CSharpParseOptions( LanguageVersion.Latest, DocumentationMode.Diagnose ), """
            namespace TestApp;
            /// <summary>A Poco.</summary>
            public partial interface IDocumented : CK.Core.IPoco
            {
                /// <summary>A property.</summary>
                int Value { get; set; }
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
    }

    [Test]
    public void the_generated_code_uses_the_native_line_ending()
    {
        // A nested Poco with documentation: every part of the generated code (header, namespace, containing type, comments).
        var (diagnostics, generated) = GeneratorTestHelper.Compile( new CSharpParseOptions( LanguageVersion.Latest, DocumentationMode.Diagnose ), """
            namespace TestApp;
            /// <summary>A container.</summary>
            public static partial class Outer
            {
                /// <summary>
                /// A nested Poco.
                /// </summary>
                public partial interface INested : CK.Core.IPoco
                {
                    /// <summary>Gets or sets the value.</summary>
                    int Value { get; set; }
                }
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        foreach( var s in generated )
        {
            var withoutNewLines = s.Replace( Environment.NewLine, "" );
            withoutNewLines.ShouldNotContain( '\n' );
            withoutNewLines.ShouldNotContain( '\r' );
        }
    }

    [Test]
    public void two_Pocos_with_the_same_name_in_two_namespaces_are_both_generated()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            namespace A { public partial interface IItem : CK.Core.IPoco { int E { get; set; } } }
            namespace B { public partial interface IItem : CK.Core.IPoco { int F { get; set; } } }
            static class Use
            {
                static A.IImmutableItem F( A.IItem p ) => p.ToImmutable();
                static B.IImmutableItem G( B.IItem p ) => p.ToImmutable();
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        generated.Length.ShouldBe( 4 );
    }

    [Test]
    public void a_Poco_with_two_declarations_that_have_a_base_list_is_generated_once()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile(
            """
            namespace TestApp;
            public partial interface IOther : CK.Core.IPoco { }
            public partial interface ISplit : CK.Core.IPoco { int A { get; set; } }
            """,
            """
            namespace TestApp;
            public partial interface ISplit : IOther { int B { get; set; } }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        generated.Count( s => s.Contains( "interface IImmutableSplit" ) ).ShouldBe( 1 );
    }

    [Test]
    public void an_internal_Poco_gets_an_internal_twin()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            namespace TestApp;
            internal partial interface IHidden : CK.Core.IPoco { int A { get; set; } }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        generated.ShouldContain( s => s.Contains( "internal interface IImmutableHidden" ) );
    }

    [Test]
    public void nullable_property_types_keep_their_annotation()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            using CK.Core;
            using System.Collections.Generic;
            namespace TestApp;
            public partial interface IUserProfile : IPoco { string Name { get; set; } }
            public partial interface IUserProfileWithTags : IUserProfile
            {
                string? Nickname { get; set; }
                IUserProfile? Manager { get; set; }
                List<string?> Tags { get; }
                int? Age { get; set; }
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        var twin = generated.Single( s => s.Contains( "interface IImmutableUserProfileWithTags" ) );
        twin.ShouldContain( "string? Nickname { get; }" );
        twin.ShouldContain( "TestApp.IImmutableUserProfile? Manager { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<string?> Tags { get; }" );
        twin.ShouldContain( "int? Age { get; }" );
    }

    [Test]
    public void the_collections_of_a_Poco_become_read_only()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            using CK.Core;
            using System.Collections.Generic;
            namespace TestApp;
            public partial interface IBag : IPoco
            {
                HashSet<int> Set { get; }
                ISet<int> AbstractSet { get; }
                IList<int> AbstractList { get; }
                IDictionary<string, int> AbstractMap { get; }
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        var twin = generated.Single( s => s.Contains( "interface IImmutableBag" ) );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlySet<int> Set { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlySet<int> AbstractSet { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<int> AbstractList { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyDictionary<string, int> AbstractMap { get; }" );
    }

    [Test]
    public void the_arrays_of_a_Poco_become_read_only_lists()
    {
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            using CK.Core;
            using System.Collections.Generic;
            namespace TestApp;
            public partial interface ITag : IPoco { string Name { get; set; } }
            public partial interface IArrays : IPoco
            {
                int[] Numbers { get; set; }
                string?[] Names { get; set; }
                ITag[] Tags { get; set; }
                ITag?[]? MaybeTags { get; set; }
                int[][] Matrix { get; set; }
                List<int[]> Rows { get; }
            }
            static class Use
            {
                static IReadOnlyList<IImmutableTag> F( IImmutableArrays p ) => p.Tags;
                static IReadOnlyList<IReadOnlyList<int>> G( IImmutableArrays p ) => p.Matrix;
                static IReadOnlyList<int>? H( IImmutableArrays p ) => p.Rows.Count > 0 ? p.Rows[0] : null;
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        var twin = generated.Single( s => s.Contains( "interface IImmutableArrays" ) );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<int> Numbers { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<string?> Names { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<TestApp.IImmutableTag> Tags { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<TestApp.IImmutableTag?>? MaybeTags { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IReadOnlyList<int>> Matrix { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<System.Collections.Generic.IReadOnlyList<int>> Rows { get; }" );
    }

    [Test]
    public void the_static_properties_of_a_Poco_are_not_on_its_twin()
    {
        // A static property is not a field of the Poco: copied as an instance property, TInput would be in an
        // output position on the twin of a contravariant Poco (CS1961).
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            using CK.Core;
            namespace TestApp;
            public partial interface IInput<in TInput> : IPoco
            {
                static public TInput TInputType => default!;
                int Count { get; set; }
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        var twin = generated.Single( s => s.Contains( "interface IImmutableInput" ) );
        twin.ShouldNotContain( "TInputType" );
        twin.ShouldContain( "int Count { get; }" );
    }

    [Test]
    public void a_twin_property_that_hides_an_inherited_one_is_new()
    {
        // Without new: CS0108. Hidden from a base of a base, with another type and with the same type; Other hides
        // nothing (a needless new would be CS0109).
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            using CK.Core;
            namespace TestApp;
            public partial interface IItem : IPoco { string Name { get; set; } }
            [CKTypeDefiner] public partial interface IBase : IPoco { IItem? Some { get; } int Count { get; } }
            [CKTypeDefiner] public partial interface IMiddle : IBase { }
            public partial interface IDerived : IMiddle
            {
                new IItem Some { get; set; }
                new int Count { get; set; }
                int Other { get; set; }
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        var twin = generated.Single( s => s.Contains( "interface IImmutableDerived" ) );
        twin.ShouldContain( "new TestApp.IImmutableItem Some { get; }" );
        twin.ShouldContain( "new int Count { get; }" );
        twin.ShouldContain( "    int Other { get; }" );
    }

    [Test]
    public void IPoco_maps_to_IImmutablePoco()
    {
        // The read-only Poco holds read-only Pocos: typed IPoco, the twin's property would have to hand out a mutable copy.
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            using CK.Core;
            using System.Collections.Generic;
            namespace TestApp;
            public partial interface IItem : IPoco { string Name { get; set; } }
            [CKTypeDefiner] public partial interface IWithSome : IPoco
            {
                IPoco Some { get; }
                IPoco? Maybe { get; set; }
                IList<IPoco> Pocos { get; }
                IDictionary<string, IPoco> Map { get; }
            }
            public partial interface IResolveSome : IWithSome { new IItem Some { get; set; } }
            static class Use { static IImmutablePoco F( IImmutableResolveSome p ) => ((IImmutableWithSome)p).Some; }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        var twin = generated.Single( s => s.Contains( "interface IImmutableWithSome" ) );
        twin.ShouldContain( "CK.Core.IImmutablePoco Some { get; }" );
        twin.ShouldContain( "CK.Core.IImmutablePoco? Maybe { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<CK.Core.IImmutablePoco> Pocos { get; }" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyDictionary<string, CK.Core.IImmutablePoco> Map { get; }" );
    }

    // [AutoImplementationClaim] is matched by its name (CK.StObj.Model declares it).
    const string _claimAttribute = """
        namespace CK.Core { [System.AttributeUsage( System.AttributeTargets.Property )] public sealed class AutoImplementationClaimAttribute : System.Attribute { } }
        """;

    [Test]
    public void a_property_with_a_body_is_copied_onto_the_twin()
    {
        // The body reads the twin's properties: Items is an IReadOnlyList<IImmutableItem> there. The usings of the
        // Poco's file come with it (FirstOrDefault and ToArray need System.Linq).
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            using CK.Core;
            using System.Collections.Generic;
            using System.Linq;
            namespace TestApp;
            public partial interface IItem : IPoco { string Name { get; set; } }
            public partial interface IOrder : IPoco
            {
                IList<IItem> Items { get; }
                [AutoImplementationClaim] int Count => Items.Count;
                [AutoImplementationClaim] IItem? First => Items.FirstOrDefault();
                [AutoImplementationClaim] IReadOnlyList<IItem> View { get { return Items.ToArray(); } }
            }
            """, _claimAttribute );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        var twin = generated.Single( s => s.Contains( "interface IImmutableOrder" ) );
        twin.ShouldContain( "int Count => Items.Count;" );
        twin.ShouldContain( "TestApp.IImmutableItem? First => Items.FirstOrDefault();" );
        twin.ShouldContain( "System.Collections.Generic.IReadOnlyList<TestApp.IImmutableItem> View { get { return Items.ToArray(); } }" );
    }

    [Test]
    public void a_body_that_does_not_compile_on_the_twin_fails_the_build()
    {
        // Pick takes the mutable list and is not a member of the twin: the error is in the generated twin.
        var (diagnostics, _) = GeneratorTestHelper.Compile( """
            using CK.Core;
            using System.Collections.Generic;
            namespace TestApp;
            public partial interface IItem : IPoco { string Name { get; set; } }
            public partial interface IOrder : IPoco
            {
                IList<IItem> Items { get; }
                [AutoImplementationClaim] IItem? Best => Pick( Items );
                static IItem? Pick( IList<IItem> items ) => items.Count > 0 ? items[0] : null;
            }
            """, _claimAttribute );
        diagnostics.ShouldContain( d => d.Severity == DiagnosticSeverity.Error
                                        && d.Location.SourceTree!.FilePath.EndsWith( "IOrder.Immutable.g.cs" ), string.Join( '\n', diagnostics ) );
    }

    [Test]
    public void a_nested_Poco_gets_its_twin_in_the_same_type()
    {
        var (diagnostics, _) = GeneratorTestHelper.Compile( """
            namespace TestApp;
            public static partial class Outer
            {
                public partial interface INested : CK.Core.IPoco { int B { get; set; } }
            }
            static class Use
            {
                static Outer.IImmutableNested F( Outer.INested p ) => p.ToImmutable();
                static Outer.INested G( Outer.IImmutableNested p ) => p.ToMutable();
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
    }

    [Test]
    public void a_generic_Poco_gets_a_generic_twin()
    {
        var (diagnostics, _) = GeneratorTestHelper.Compile( """
            using CK.Core;
            using System.Collections.Generic;
            namespace TestApp;
            [CKTypeDefiner] public partial interface ICommandOf<out TResult> : IPoco { }
            [CKTypeDefiner] public partial interface IBox<T> : IPoco { List<T> Items { get; } }
            public partial interface IGetName : ICommandOf<string>, IBox<int> { int Id { get; set; } }
            static class Use
            {
                static IImmutableGetName F( IGetName p ) => p.ToImmutable();
                static IImmutableCommandOf<string> G( ICommandOf<string> p ) => p.ToImmutable();
                static IImmutableCommandOf<object> Covariant( IImmutableCommandOf<string> p ) => p;
                static IReadOnlyList<int> H( IImmutableGetName p ) => p.Items;
                static ICommandOf<string> I( IImmutableCommandOf<string> p ) => p.ToMutable();
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
    }
    [Test]
    public void an_interface_generated_by_the_engine_is_not_a_Poco()
    {
        // A host compiles its $StObjGen/G0.cs with this generator: the engine's helper interfaces there ([StObjGen],
        // not always partial) extend Pocos, the engine's Poco classes implement them and have no twin to implement.
        var (diagnostics, generated) = GeneratorTestHelper.Compile( """
            namespace CK.Core { [System.AttributeUsage( System.AttributeTargets.All )] public sealed class StObjGenAttribute : System.Attribute { } }
            namespace TestApp
            {
                using CK.Core;
                public partial interface ICmd : IPoco { int X { get; set; } }
                [StObjGen]
                interface ICmdExecutorImpl : ICmd
                {
                    int Twice() => X * 2;
                }
            }
            """ );
        diagnostics.ShouldBeEmpty( string.Join( '\n', diagnostics ) );
        generated.ShouldNotContain( s => s.Contains( "ICmdExecutorImpl" ) );
        generated.ShouldContain( s => s.Contains( "interface IImmutableCmd" ) );
    }
}
