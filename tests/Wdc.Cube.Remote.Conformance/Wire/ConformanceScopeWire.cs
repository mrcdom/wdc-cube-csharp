// Generated from Metadata/scopes/ConformanceScope.json: change the description there.
// In this file, only the custom area is kept.
namespace Wdc.Cube.Remote.Conformance.Wire;

/// <summary>
/// How a ConformanceScope travels to the client of a remote host, whose component c0ffee000001 draws it.
/// </summary>
public sealed class ConformanceScopeWire : ScopeWire<ConformanceScope>
{
    public override string Vid => "c0ffee000001";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnIncrement"),
        new(2, "OnAdd", FormParam.Text("p.label")),
    ];

    public override ConformanceScope Create() => new();

    public override void Write(ConformanceScope scope, ScopeWriter json)
    {
        json.Int32("count", scope.Count);
        json.Views("rows", scope.Rows);
    }

    public override void Read(ConformanceScope scope, ScopeReader json)
    {
        scope.Count = json.Int32("count") ?? 0;
        scope.Rows.Assign(json.Views<ConformanceRowScope>("rows") ?? []);
    }

    public override void Bind(ConformanceScope scope, IRemoteView view)
    {
        scope.OnIncrement = () => view.Send(1);
        scope.OnAdd = label => view.Send(2, form => form.Text("p.label", label));
    }

    // <custom-code>
    // </custom-code>
}
