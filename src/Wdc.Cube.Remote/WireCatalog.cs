namespace Wdc.Cube.Remote;

/// <summary>The wires of an application: the wire of a scope, by its type or by its vid.</summary>
public sealed class WireCatalog
{
    private readonly Dictionary<Type, IScopeWire> _byType = [];
    private readonly Dictionary<string, IScopeWire> _byVid = new(StringComparer.Ordinal);

    /// <exception cref="ArgumentException">A vid is not 12 hex digits (lowercase), or two wires share a vid or a type.</exception>
    public WireCatalog(IEnumerable<IScopeWire> wires)
    {
        ArgumentNullException.ThrowIfNull(wires);
        foreach (var wire in wires)
        {
            if (wire.Vid.Length != 12 || !wire.Vid.All(char.IsAsciiHexDigitLower))
            {
                throw new ArgumentException($"The vid of {wire.ScopeType.Name}, '{wire.Vid}', is not 12 hex digits (lowercase).", nameof(wires));
            }

            if (!_byVid.TryAdd(wire.Vid, wire))
            {
                throw new ArgumentException($"{wire.ScopeType.Name} and {_byVid[wire.Vid].ScopeType.Name} have the same vid, {wire.Vid}.", nameof(wires));
            }

            if (!_byType.TryAdd(wire.ScopeType, wire))
            {
                throw new ArgumentException($"{wire.ScopeType.Name} has two wires.", nameof(wires));
            }
        }
    }

    /// <summary>Every wire in the catalog.</summary>
    public IReadOnlyCollection<IScopeWire> All => _byVid.Values;

    /// <summary>The wire of the type of <paramref name="scope"/>, or <see langword="null"/>.</summary>
    public IScopeWire? For(Scope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        return _byType.GetValueOrDefault(scope.GetType());
    }

    /// <summary>The wire of <paramref name="vid"/>, or <see langword="null"/>.</summary>
    public IScopeWire? ForVid(string vid) => _byVid.GetValueOrDefault(vid);
}
