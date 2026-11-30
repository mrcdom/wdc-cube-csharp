using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.I18n;
using WdcStore.Scopes.Home.Products;
using static WdcStore.Maui.Views.Ui;
using Controls = Microsoft.Maui.Controls;

namespace WdcStore.Maui.Views;

/// <summary>The products as cards that wrap to the width; a tap opens one.</summary>
public sealed class ProductsPanelView : ScopeComponent<ProductsPanelScope>
{
    protected override VisualNode Draw() => Card(
        Heading(T(MessageKeys.ProductsTitle), Scope.CountLabel is null ? null : T(Scope.CountLabel)),
        Scope.Loading ? Muted(T(MessageKeys.ProductsLoading)) : null,
        new FlexLayout
        {
            Scope.Products.Select(ProductCardView),
        }
        .Wrap(Microsoft.Maui.Layouts.FlexWrap.Wrap)
        .JustifyContent(Microsoft.Maui.Layouts.FlexJustify.SpaceEvenly));

    private Border ProductCardView(ProductCard card) => new Border
    {
        new VStack(spacing: StoreTokens.SpaceXs)
        {
            Picture(card.ImageUrl, 110).HCenter(),
            new Label(card.Name).FontAttributes(Controls.FontAttributes.Bold).TextColor(StoreTokens.Fg).MaxLines(2)
                .LineBreakMode(Microsoft.Maui.LineBreakMode.TailTruncation),
            Price(card.PriceLabel),
        },
    }
    .WidthRequest(150)
    .Margin(StoreTokens.SpaceXs)
    .Padding(StoreTokens.SpaceSm)
    .BackgroundColor(StoreTokens.Surface)
    .Stroke(StoreTokens.Line)
    .StrokeCornerRadius(StoreTokens.RadiusSm)
    .AutomationId($"product-{card.Id}")
    .OnTapped(() => _ = Scope.OnOpenProduct(card.Id));
}
