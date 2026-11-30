using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.I18n;
using WdcStore.Scopes.Home.Cart;
using static WdcStore.Maui.Views.Ui;
using Controls = Microsoft.Maui.Controls;

namespace WdcStore.Maui.Views;

/// <summary>The cart: its lines (each a scope of its own), the total, and buy.</summary>
public sealed class CartView : ScopeComponent<CartScope>
{
    protected override VisualNode Draw() => Card(
        H2(T(MessageKeys.CartTitle)),
        Error(Scope.ErrorMessage),
        Scope.Lines.Count == 0 ? Empty() : null,
        new VStack
        {
            Scope.Lines.Select(Item),
        },
        Scope.Lines.Count == 0 ? null : new HStack(spacing: StoreTokens.SpaceXs)
        {
            Body(T(MessageKeys.CommonTotal)).FontSize(StoreTokens.FontSizeLg),
            new Label(Scope.TotalLabel).FontSize(StoreTokens.FontSizeLg).FontAttributes(Controls.FontAttributes.Bold)
                .TextColor(StoreTokens.Fg).AutomationId("total"),
        }
        .HEnd(),
        new Grid("Auto", "*,*")
        {
            Outlined(T(MessageKeys.CommonContinueShopping), () => _ = Scope.OnContinue()),
            Scope.Lines.Count == 0
                ? null
                : Primary(T(Scope.Buying ? MessageKeys.CartBuying : MessageKeys.CartBuy), () => _ = Scope.OnBuy())
                    .BackgroundColor(StoreTokens.Price)
                    .Enabled(!Scope.Buying)
                    .AutomationId("buy")
                    .GridColumn(1),
        }
        .ColumnSpacing(StoreTokens.SpaceSm));

    private static VStack Empty() => new VStack(spacing: StoreTokens.SpaceXs)
    {
        new Label("🛒").FontSize(StoreTokens.FontSizeDisplay).HCenter(),
        Body(T(MessageKeys.CartEmptyTitle)).HCenter(),
        Muted(T(MessageKeys.CartEmptyHint)).HCenter(),
    };
}
