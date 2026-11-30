namespace Wdc.Generators;

internal abstract record WireMember(string Name)
{
    /// <summary>The name on the wire.</summary>
    public string WireName => Naming.Camel(Name);
}

internal sealed record WireField(string Name, WireType Type) : WireMember(Name);

internal sealed record WireView(string Name, string? Of) : WireMember(Name);

internal sealed record WireViews(string Name, string Of) : WireMember(Name);

internal sealed record WireAction(string Name, int Code, IReadOnlyList<Param> Parameters);
