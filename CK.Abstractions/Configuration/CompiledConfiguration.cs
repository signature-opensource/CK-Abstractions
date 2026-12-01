using System;
using System.Collections.Generic;
using System.Linq;

namespace CK.Core;

/// <summary>
/// The configuration values burnt in the generated code by the build: the values that a <c>"$LOCK"</c> (or a package's
/// restriction) restricts to <see cref="ConfigurationLevel.Compile"/>, and the patterns of the paths that the build
/// locks. The host adds the values after its other configuration sources: nothing outside the build can change them.
/// <para>
/// The generated code of an App creates it (see <c>ICKomposableMap.CompiledConfiguration</c> in CK.AppBuilder.Abstractions).
/// </para>
/// </summary>
public sealed class CompiledConfiguration
{
    readonly Dictionary<string, string?> _values;
    readonly ConfigurationPathPattern[] _locks;

    /// <summary>
    /// The empty compiled configuration: nothing is burnt, nothing is locked.
    /// </summary>
    public static readonly CompiledConfiguration Empty = new CompiledConfiguration( [], [] );

    /// <summary>
    /// Initializes a new compiled configuration.
    /// </summary>
    /// <param name="values">The burnt values by their path (case insensitive, unique).</param>
    /// <param name="locks">
    /// The locks: the valid patterns (see <see cref="ConfigurationPathPattern.TryParse"/>) of the locked paths and the
    /// exact paths of the projected values (that can contain an index).
    /// </param>
    public CompiledConfiguration( IEnumerable<KeyValuePair<string, string?>> values, IEnumerable<string> locks )
    {
        ArgumentNullException.ThrowIfNull( values );
        ArgumentNullException.ThrowIfNull( locks );
        _values = new Dictionary<string, string?>( values, StringComparer.OrdinalIgnoreCase );
        _locks = locks.Select( l => ConfigurationPathPattern.TryParseBurnt( l, out var p, out var error )
                                        ? p
                                        : throw new ArgumentException( $"Invalid lock: {error}.", nameof( locks ) ) )
                      .ToArray();
    }

    /// <summary>
    /// Gets the burnt values by their path in the host's configuration (case insensitive). A null value burns an absent
    /// value: whatever the other sources say, it is null.
    /// </summary>
    public IReadOnlyDictionary<string, string?> Values => _values;

    /// <summary>
    /// Gets the patterns of the paths of the host's configuration that the build locks (an exact path of a projected value
    /// can contain an index). A value they cover that is not one of the <see cref="Values"/> is ignored.
    /// </summary>
    public IReadOnlyList<ConfigurationPathPattern> Locks => _locks;

    /// <summary>
    /// Gets whether nothing is burnt and nothing is locked.
    /// </summary>
    public bool IsEmpty => _values.Count == 0 && _locks.Length == 0;

    /// <summary>
    /// Gets whether a path of the host's configuration is covered by one of the <see cref="Locks"/>.
    /// </summary>
    /// <param name="path">The path (':' separated).</param>
    /// <returns>True when the build locks it.</returns>
    public bool IsLocked( string path )
    {
        if( _locks.Length == 0 ) return false;
        var segments = path.Split( ':' );
        return Array.Exists( _locks, l => l.Covers( segments ) );
    }
}
