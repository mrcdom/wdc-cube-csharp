using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.I18n;
using WdcStore.Scopes.Home.Admin.Amend;
using static WdcStore.Maui.Views.Ui;
using Controls = Microsoft.Maui.Controls;

namespace WdcStore.Maui.Views;

/// <summary>
/// A purchase being corrected: new quantities per line, the reason (sent to the presenter as it is typed), the new
/// total, and the corrections already made.
/// </summary>
public sealed class AmendView : ScopeComponent<AmendScope>
{
    protected override VisualNode Draw() => Card(
        Heading(T(Scope.TitleLabel), Scope.DateLabel is null ? null : T(Scope.DateLabel)),
        new HStack(spacing: StoreTokens.SpaceXs)
        {
            Muted(T(MessageKeys.AmendCustomer)),
            Body(Scope.CustomerLabel).FontAttributes(Controls.FontAttributes.Bold),
        },
        Scope.SuccessMessage is null
            ? null
            : new Border { Body(T(Scope.SuccessMessage)) }
                .BackgroundColor(StoreTokens.SuccessBg).StrokeThickness(0).StrokeCornerRadius(StoreTokens.RadiusSm)
                .Padding(StoreTokens.SpaceMd).AutomationId("amend-success"),
        Error(Scope.ErrorMessage),
        new VStack
        {
            Scope.Lines.Select(Item),
        },
        new HStack(spacing: StoreTokens.SpaceXs)
        {
            Body(T(MessageKeys.CommonTotal)),
            Body(Scope.TotalLabel),
            Body("→"),
            Body(Scope.NewTotalLabel).FontAttributes(Controls.FontAttributes.Bold).AutomationId("new-total"),
        }
        .HEnd(),
        Muted(T(MessageKeys.AmendReason)),
        new Editor()
            .Text(Scope.Reason)
            .OnTextChanged(text => _ = Scope.OnChangeReason(text))
            .IsEnabled(!Scope.Saving)
            .HeightRequest(80)
            .AutomationId("reason"),
        new Grid("Auto", "*,*")
        {
            Outlined(T(MessageKeys.CommonBack), () => _ = Scope.OnBack()),
            Primary(T(Scope.Saving ? MessageKeys.AmendRecording : MessageKeys.AmendRecord), () => _ = Scope.OnConfirm())
                .Enabled(Scope.CanConfirm && !Scope.Saving)
                .AutomationId("confirm")
                .GridColumn(1),
        }
        .ColumnSpacing(StoreTokens.SpaceSm),
        Scope.History.Count == 0 ? null : H2(T(MessageKeys.AmendHistory)),
        new VStack(spacing: StoreTokens.SpaceSm)
        {
            Scope.History.Select(HistoryEntry),
        });

    private static VStack HistoryEntry(AmendmentEntry entry) => new VStack(spacing: StoreTokens.SpaceXxs)
    {
        Muted($"{T(entry.DateLabel)} — {entry.AuthorLabel}"),
        Body(entry.Reason),
        entry.Changes.Select(change => Muted(T(change))),
    };
}
