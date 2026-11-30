namespace Wdc.Generators;

/// <summary>
/// A value with fields of its own that a scope holds (a record such as <c>ProductCard</c>): its fields, in the order
/// of its constructor.
/// </summary>
public sealed class ValueDefinition
{
    private readonly List<WireField> _fields = [];

    internal ValueDefinition(string name, string @namespace)
    {
        Name = name;
        Namespace = @namespace;
    }

    internal string Name { get; }

    internal string Namespace { get; }

    internal IReadOnlyList<WireField> Fields => _fields;

    /// <summary>A field, which is also the next argument of the constructor.</summary>
    public ValueDefinition Field(string name, WireType type)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(type);
        _fields.Add(new WireField(name, type));
        return this;
    }
}
