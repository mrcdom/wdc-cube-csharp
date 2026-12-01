// Generated from WdcStore.Generators/Metadata/scopes/AmendScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Admin.Amend;

namespace WdcStore.Scopes.Wire;

/// <summary>How a AmendScope travels to the client of a remote host, whose component 9a6e1c4b2d02 draws it.</summary>
public sealed class AmendScopeWire : ScopeWire<AmendScope>
{
    public override string Vid => "9a6e1c4b2d02";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnChangeReason", FormParam.Text("p.reason")),
        new(2, "OnConfirm"),
        new(3, "OnBack"),
    ];

    public override AmendScope Create() => new();

    public override void Write(AmendScope scope, ScopeWriter json)
    {
        json.Message("titleLabel", scope.TitleLabel);
        json.Text("customerLabel", scope.CustomerLabel);
        json.Message("dateLabel", scope.DateLabel);
        json.Views("lines", scope.Lines);
        json.Text("totalLabel", scope.TotalLabel);
        json.Text("newTotalLabel", scope.NewTotalLabel);
        json.Text("reason", scope.Reason);
        json.Values("history", scope.History, AmendmentEntryWire.Write);
        json.Boolean("canConfirm", scope.CanConfirm);
        json.Boolean("saving", scope.Saving);
        json.Message("errorMessage", scope.ErrorMessage);
        json.Message("successMessage", scope.SuccessMessage);
    }

    public override void Read(AmendScope scope, ScopeReader json)
    {
        scope.TitleLabel = json.Message("titleLabel");
        scope.CustomerLabel = json.Text("customerLabel") ?? string.Empty;
        scope.DateLabel = json.Message("dateLabel");
        scope.Lines.Assign(json.Views<AmendLineScope>("lines") ?? []);
        scope.TotalLabel = json.Text("totalLabel") ?? string.Empty;
        scope.NewTotalLabel = json.Text("newTotalLabel") ?? string.Empty;
        scope.Reason = json.Text("reason") ?? string.Empty;
        scope.History = json.Values("history", AmendmentEntryWire.Read) ?? [];
        scope.CanConfirm = json.Boolean("canConfirm") ?? false;
        scope.Saving = json.Boolean("saving") ?? false;
        scope.ErrorMessage = json.Message("errorMessage");
        scope.SuccessMessage = json.Message("successMessage");
    }

    public override void Bind(AmendScope scope, IRemoteView view)
    {
        scope.OnChangeReason = reason => view.Send(1, form => form.Text("p.reason", reason));
        scope.OnConfirm = () => view.Send(2);
        scope.OnBack = () => view.Send(3);
    }

    // <custom-code>
    // </custom-code>
}
