namespace Wdc.Generators;

/// <summary>
/// A value with fields of its own that a scope holds (a record such as <c>ProductCard</c>): its fields, in the order
/// of its constructor.
/// </summary>
internal sealed class ValueDefinition(string name, IReadOnlyList<string> module, string source)
{
    public string Name { get; } = name;

    /// <summary>The module, one Pascal-case name per level; empty for the scopes' own namespace.</summary>
    public IReadOnlyList<string> Module { get; } = module;

    /// <summary>The metadata file, as the headers of the generated files name it.</summary>
    public string Source { get; } = source;

    public List<WireField> Fields { get; } = [];
}
