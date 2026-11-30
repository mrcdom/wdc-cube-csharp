using Avalonia.Interactivity;
using Wdc.Cube.Avalonia;
using WdcStore.Presentation.Modules.Home.ProductDetail;
using WdcStore.Scopes.Home.ProductDetail;

namespace WdcStore.Avalonia.Views;

public sealed partial class ProductView : ScopeView
{
    public ProductView() => InitializeComponent();

    private ProductScope S => (ProductScope)Scope!;

    // The quantity being chosen: view plumbing, sent to the presenter on "Add to Cart".
    private int _quantity = 1;

    private void ChangeQuantity(int delta)
    {
        _quantity = Math.Max(1, _quantity + delta);
        Quantity.Text = _quantity.ToString(System.Globalization.CultureInfo.CurrentCulture);
    }

    private void OnMinus(object? sender, RoutedEventArgs e) => ChangeQuantity(-1);

    private void OnPlus(object? sender, RoutedEventArgs e) => ChangeQuantity(+1);

    private void OnBack(object? sender, RoutedEventArgs e) => _ = S.OnBack();

    private void OnAdd(object? sender, RoutedEventArgs e) => _ = S.OnAddToCart(_quantity);
}
