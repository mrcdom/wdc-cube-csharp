// Generated from Metadata/scopes/ConformanceRowScope.json: change the description there.
// In this file, only the custom area is kept.
namespace Wdc.Cube.Remote.Conformance.Wire;

/// <summary>
/// How a ConformanceRowScope travels to the client of a remote host, whose component c0ffee000002 draws it.
/// </summary>
public sealed class ConformanceRowScopeWire : ScopeWire<ConformanceRowScope>
{
    public override string Vid => "c0ffee000002";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnRemove"),
    ];

    public override ConformanceRowScope Create() => new();

    public override void Write(ConformanceRowScope scope, ScopeWriter json)
    {
        json.Text("label", scope.Label);
    }

    public override void Read(ConformanceRowScope scope, ScopeReader json)
    {
        scope.Label = json.Text("label") ?? string.Empty;
    }

    public override void Bind(ConformanceRowScope scope, IRemoteView view)
    {
        scope.OnRemove = () => view.Send(1);
    }

    // <custom-code>
    // </custom-code>
}
