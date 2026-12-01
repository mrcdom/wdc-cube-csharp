namespace Wdc.Generators;

/// <summary>
/// A kind of scope, as its metadata file describes how it travels: its fields and child views, in order, and its
/// events. The scope itself is written by hand; its wire is generated from this, and does not compile when the two
/// disagree.
/// </summary>
internal sealed class ScopeDefinition(string name, string vid, IReadOnlyList<string> module, string source)
{
    public string Name { get; } = name;

    /// <summary>The id of the client component that draws it: 12 hex digits, lowercase.</summary>
    public string Vid { get; } = vid;

    /// <summary>The module, one Pascal-case name per level; empty for the scopes' own namespace.</summary>
    public IReadOnlyList<string> Module { get; } = module;

    /// <summary>The metadata file, as the headers of the generated files name it.</summary>
    public string Source { get; } = source;

    public List<WireMember> Members { get; } = [];

    public List<WireAction> Actions { get; } = [];

    /// <summary>The namespaces the custom area of the wire needs.</summary>
    public List<string> Usings { get; } = [];
}
