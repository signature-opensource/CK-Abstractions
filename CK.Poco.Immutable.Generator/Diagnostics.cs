#nullable enable
using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace CK.Poco.Immutable.Generator;

static class Diagnostics
{
    public static readonly DiagnosticDescriptor MissingRecordTwin = new DiagnosticDescriptor(
        "CKIMM001",
        "A record needs a read-only twin",
        "Record '{0}' of assembly '{1}' needs a read-only twin and has none. Add [GenerateImmutable] to it in '{1}'.",
        "CK.Poco.Immutable",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true );

    public static readonly DiagnosticDescriptor GenerateImmutableWithoutEffect = new DiagnosticDescriptor(
        "CKIMM002",
        "[GenerateImmutable] has no effect",
        "[GenerateImmutable] has no effect on '{0}': it is not a record that holds a Poco or a collection",
        "CK.Poco.Immutable",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true );
}

/// <summary>
/// A diagnostic in the equatable models of the pipeline: its location is stored by value.
/// </summary>
readonly struct DiagnosticInfo : IEquatable<DiagnosticInfo>
{
    public readonly DiagnosticDescriptor Descriptor;
    public readonly string? FilePath;
    public readonly TextSpan Span;
    public readonly LinePositionSpan LineSpan;
    public readonly ImmutableArray<string> Args;

    public DiagnosticInfo( DiagnosticDescriptor descriptor, Location? location, params string[] args )
    {
        Descriptor = descriptor;
        var line = location?.GetLineSpan();
        FilePath = line?.Path;
        Span = location?.SourceSpan ?? default;
        LineSpan = line?.Span ?? default;
        Args = args.ToImmutableArray();
    }

    public Diagnostic ToDiagnostic()
        => Diagnostic.Create( Descriptor,
                              FilePath == null ? Location.None : Location.Create( FilePath, Span, LineSpan ),
                              Args.Cast<object>().ToArray() );

    public bool Equals( DiagnosticInfo other )
        => Descriptor == other.Descriptor
        && FilePath == other.FilePath
        && Span == other.Span
        && LineSpan == other.LineSpan
        && Args.SequenceEqual( other.Args );

    public override bool Equals( object? obj ) => obj is DiagnosticInfo other && Equals( other );
    public override int GetHashCode() => Descriptor.Id.GetHashCode() ^ Span.GetHashCode();
}
