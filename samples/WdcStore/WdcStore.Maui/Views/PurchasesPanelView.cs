using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.I18n;
using WdcStore.Scopes.Home.Purchases;
using static WdcStore.Maui.Views.Ui;

namespace WdcStore.Maui.Views;

/// <summary>The customer's purchases, a page at a time; a tap opens the receipt.</summary>
public sealed class PurchasesPanelView : ScopeComponent<PurchasesPanelScope>
{
    protected override VisualNode Draw() => Card(
        Heading(T(MessageKeys.PurchasesTitle), Scope.CountLabel is null ? null : T(Scope.CountLabel)),
        Scope.Purchases.Count == 0 ? Muted(T(MessageKeys.PurchasesEmpty)) : null,
        new VStack(spacing: StoreTokens.SpaceSm)
        {
            Scope.Purchases.Select(PurchaseCardView),
        },
        Pager(Scope.PageLabel, Scope.HasPrevious, Scope.HasNext, () => _ = Scope.OnPrevious(), () => _ = Scope.OnNext()));

    private Border PurchaseCardView(PurchaseCard card) => new Border
    {
        new VStack(spacing: StoreTokens.SpaceXxs)
        {
            Muted(T(card.DateLabel)).FontSize(StoreTokens.FontSizeXs),
            Body(card.ItemsLabel).MaxLines(1).LineBreakMode(Microsoft.Maui.LineBreakMode.TailTruncation),
            Price(card.TotalLabel),
        },
    }
    .Padding(StoreTokens.SpaceMd, StoreTokens.SpaceSm)
    .BackgroundColor(StoreTokens.Surface)
    .Stroke(StoreTokens.Line)
    .StrokeCornerRadius(StoreTokens.RadiusSm)
    .AutomationId($"purchase-{card.Id}")
    .OnTapped(() => _ = Scope.OnOpenReceipt(card.Id));
}
