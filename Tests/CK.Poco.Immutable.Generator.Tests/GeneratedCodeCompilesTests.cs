using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;
using Shouldly;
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
}
