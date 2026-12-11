#nullable enable
using Microsoft.CodeAnalysis;

namespace CK.Poco.Immutable.Generator;

readonly struct WellKnownSymbols
{
    public readonly INamedTypeSymbol IPoco;

    WellKnownSymbols( INamedTypeSymbol iPoco )
    {
        IPoco = iPoco;
    }

    public static WellKnownSymbols? TryCreate( Compilation compilation )
    {
        var iPoco = compilation.GetTypeByMetadataName( "CK.Core.IPoco" );
        if( iPoco is null ) return null;
        return new WellKnownSymbols( iPoco );
    }
}
