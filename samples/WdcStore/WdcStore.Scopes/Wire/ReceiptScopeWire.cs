// Generated from WdcStore.Generators/Metadata/scopes/ReceiptScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Receipt;

namespace WdcStore.Scopes.Wire;

/// <summary>How a ReceiptScope travels to the client of a remote host, whose component e8d0bd8ae3bc draws it.</summary>
public sealed class ReceiptScopeWire : ScopeWire<ReceiptScope>
{
    public override string Vid => "e8d0bd8ae3bc";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnContinue"),
    ];

    public override ReceiptScope Create() => new();

    public override void Write(ReceiptScope scope, ScopeWriter json)
    {
        json.Boolean("notifySuccess", scope.NotifySuccess);
        json.Message("dateLabel", scope.DateLabel);
        json.Values("lines", scope.Lines, ReceiptLineWire.Write);
        json.Text("totalLabel", scope.TotalLabel);
        json.Messages("corrections", scope.Corrections);
    }

    public override void Read(ReceiptScope scope, ScopeReader json)
    {
        scope.NotifySuccess = json.Boolean("notifySuccess") ?? false;
        scope.DateLabel = json.Message("dateLabel");
        scope.Lines = json.Values("lines", ReceiptLineWire.Read) ?? [];
        scope.TotalLabel = json.Text("totalLabel") ?? string.Empty;
        scope.Corrections = json.Messages("corrections") ?? [];
    }

    public override void Bind(ReceiptScope scope, IRemoteView view)
    {
        scope.OnContinue = () => view.Send(1);
    }

    // <custom-code>
    // </custom-code>
}
