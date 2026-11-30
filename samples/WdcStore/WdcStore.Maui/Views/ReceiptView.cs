using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.I18n;
using WdcStore.Scopes.Home.Receipt;
using static WdcStore.Maui.Views.Ui;
using Controls = Microsoft.Maui.Controls;

namespace WdcStore.Maui.Views;

/// <summary>A receipt: its lines, the total and the corrections made to it.</summary>
public sealed class ReceiptView : ScopeComponent<ReceiptScope>
{
    protected override VisualNode Draw() => Card(
        Scope.NotifySuccess
            ? new Border { Body(T(MessageKeys.ReceiptPurchaseCompleted)) }
                .BackgroundColor(StoreTokens.SuccessBg).StrokeThickness(0).StrokeCornerRadius(StoreTokens.RadiusSm)
                .Padding(StoreTokens.SpaceMd).AutomationId("success")
            : null,
        Heading("🧾 " + T(MessageKeys.ReceiptTitle), Scope.DateLabel is null ? null : T(Scope.DateLabel)),
        Row(T(MessageKeys.CommonItem), T(MessageKeys.CommonQuantity), T(MessageKeys.ReceiptAmount), bold: true),
        new VStack
        {
            Scope.Lines.Select(line => Row(line.Description, Number(line.Quantity), line.ValueLabel, bold: false)),
        },
        new HStack(spacing: StoreTokens.SpaceXs)
        {
            Body(T(MessageKeys.CommonTotal)).FontSize(StoreTokens.FontSizeLg),
            new Label(Scope.TotalLabel).FontSize(StoreTokens.FontSizeLg).FontAttributes(Controls.FontAttributes.Bold)
                .TextColor(StoreTokens.Fg).AutomationId("receipt-total"),
        }
        .HEnd(),
        new VStack(spacing: StoreTokens.SpaceXs)
        {
            Scope.Corrections.Select(correction => Chip(T(correction)).HFill()),
        },
        Primary(T(MessageKeys.CommonContinueShopping), () => _ = Scope.OnContinue()).HEnd());

    private static Grid Row(string item, string quantity, string amount, bool bold) => new Grid("Auto", "*,Auto,Auto")
    {
        Body(item).FontAttributes(bold ? Controls.FontAttributes.Bold : Controls.FontAttributes.None),
        Body(quantity).FontAttributes(bold ? Controls.FontAttributes.Bold : Controls.FontAttributes.None)
            .HorizontalTextAlignment(Microsoft.Maui.TextAlignment.End).MinimumWidthRequest(40).GridColumn(1),
        Body(amount).FontAttributes(bold ? Controls.FontAttributes.Bold : Controls.FontAttributes.None)
            .HorizontalTextAlignment(Microsoft.Maui.TextAlignment.End).MinimumWidthRequest(90).GridColumn(2),
    }
    .ColumnSpacing(StoreTokens.SpaceSm)
    .Padding(0, StoreTokens.SpaceXs);
}
