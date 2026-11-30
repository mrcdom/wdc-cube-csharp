using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.Scopes.Home.Cart;
using static WdcStore.Maui.Views.Ui;

namespace WdcStore.Maui.Views;

/// <summary>A line of the cart: picture, name, price, quantity and remove.</summary>
public sealed class CartLineView : ScopeComponent<CartLineScope>
{
    protected override VisualNode Draw() => new Grid("Auto,Auto", "Auto,*,Auto")
    {
        Picture(Scope.ImageUrl, 50).GridRowSpan(2),
        Body(Scope.Name).GridColumn(1).Margin(StoreTokens.SpaceSm, 0),
        Muted(Scope.PriceLabel).GridRow(1).GridColumn(1).Margin(StoreTokens.SpaceSm, 0),
        Small("✕", () => _ = Scope.OnRemove()).TextColor(StoreTokens.Error).GridColumn(2),
        QuantityPicker(Scope.Quantity,
                () => _ = Scope.OnChangeQuantity(Scope.Quantity - 1),
                () => _ = Scope.OnChangeQuantity(Scope.Quantity + 1),
                $"line-{Scope.ProductId}")
            .GridRow(1).GridColumn(2),
    }
    .Padding(0, StoreTokens.SpaceSm)
    .RowSpacing(StoreTokens.SpaceXs);
}
