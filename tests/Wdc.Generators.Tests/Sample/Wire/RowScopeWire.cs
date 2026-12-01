// Generated from Metadata/scopes/RowScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using Wdc.Generators.Tests.Sample.Screens;

namespace Wdc.Generators.Tests.Sample.Wire;

/// <summary>How a RowScope travels to the client of a remote host, whose component 0a0b0c0d0e02 draws it.</summary>
public sealed class RowScopeWire : ScopeWire<RowScope>
{
    public override string Vid => "0a0b0c0d0e02";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnRemove"),
        new(2, "OnWeigh", FormParam.Double("p.weight")),
    ];

    public override RowScope Create() => new();

    public override void Write(RowScope scope, ScopeWriter json)
    {
        json.Text("label", scope.Label);
        json.Int64("amount", scope.Amount);
    }

    public override void Read(RowScope scope, ScopeReader json)
    {
        scope.Label = json.Text("label") ?? string.Empty;
        scope.Amount = json.Int64("amount") ?? 0;
    }

    public override void Bind(RowScope scope, IRemoteView view)
    {
        scope.OnRemove = () => view.Send(1);
        scope.OnWeigh = weight => view.Send(2, form => form.Double("p.weight", weight));
    }

    // <custom-code>
    // </custom-code>
}
