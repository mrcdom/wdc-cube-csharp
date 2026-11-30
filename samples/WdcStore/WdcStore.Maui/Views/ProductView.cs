using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.I18n;
using WdcStore.Scopes.Home.ProductDetail;
using static WdcStore.Maui.Views.Ui;
using Controls = Microsoft.Maui.Controls;

namespace WdcStore.Maui.Views;

/// <summary>A product: picture, name, description, price, and the quantity to add (chosen in the view).</summary>
public sealed class ProductView : ScopeComponent<ProductScope, ProductView.Chosen>
{
    public sealed class Chosen
    {
        public int Quantity { get; set; } = 1;
    }

    protected override VisualNode Draw() => Card(
        Error(Scope.ErrorMessage),
        Picture(Scope.ImageUrl, 180).HCenter(),
        new Label(Scope.Name).FontSize(StoreTokens.FontSizeXl).FontAttributes(Controls.FontAttributes.Bold)
            .TextColor(StoreTokens.Fg).AutomationId("product-name"),
        new VStack(spacing: StoreTokens.SpaceXxs)
        {
            Scope.DescriptionItems.Select(item => Muted("•  " + item)),
        },
        Price(Scope.PriceLabel).FontSize(StoreTokens.FontSizeLg),
        new HStack(spacing: StoreTokens.SpaceSm)
        {
            Body(T(MessageKeys.ProductQuantity)).VCenter(),
            QuantityPicker(Local.Quantity,
                () => UpdateLocal(c => c.Quantity = Math.Max(1, c.Quantity - 1)),
                () => UpdateLocal(c => c.Quantity++),
                "quantity"),
        },
        new Grid("Auto", "*,*")
        {
            Outlined(T(MessageKeys.CommonBack), () => _ = Scope.OnBack()),
            Primary("🛒 " + T(MessageKeys.ProductAddToCart), () => _ = Scope.OnAddToCart(Local.Quantity))
                .AutomationId("add").GridColumn(1),
        }
        .ColumnSpacing(StoreTokens.SpaceSm));
}
