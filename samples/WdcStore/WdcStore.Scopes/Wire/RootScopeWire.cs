// Generated from WdcStore.Generators/Metadata/scopes/RootScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;

namespace WdcStore.Scopes.Wire;

/// <summary>How a RootScope travels to the client of a remote host, whose component f2d345c4a610 draws it.</summary>
public sealed class RootScopeWire : ScopeWire<RootScope>
{
    public override string Vid => "f2d345c4a610";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnDismissError"),
    ];

    public override RootScope Create() => new();

    public override void Write(RootScope scope, ScopeWriter json)
    {
        json.View("body", scope.Body);
        json.Message("errorMessage", scope.ErrorMessage);
    }

    public override void Read(RootScope scope, ScopeReader json)
    {
        scope.Body = json.View<Scope>("body");
        scope.ErrorMessage = json.Message("errorMessage");
    }

    public override void Bind(RootScope scope, IRemoteView view)
    {
        scope.OnDismissError = () => view.Send(1);
    }

    // <custom-code>
    // </custom-code>
}
