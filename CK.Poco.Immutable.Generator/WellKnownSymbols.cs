#nullable enable
using Microsoft.CodeAnalysis;

namespace CK.Poco.Immutable.Generator;

readonly struct WellKnownSymbols
{
    public readonly INamedTypeSymbol IPoco;

    /// <summary>
    /// The assembly being compiled: the twins of its records are generated, the ones of other assemblies are looked up.
    /// </summary>
    public readonly IAssemblySymbol Assembly;

    WellKnownSymbols( INamedTypeSymbol iPoco, IAssemblySymbol assembly )
    {
        IPoco = iPoco;
        Assembly = assembly;
    }

    public static WellKnownSymbols? TryCreate( Compilation compilation )
    {
        var iPoco = compilation.GetTypeByMetadataName( "CK.Core.IPoco" );
        if( iPoco is null ) return null;
        return new WellKnownSymbols( iPoco, compilation.Assembly );
    }
}
