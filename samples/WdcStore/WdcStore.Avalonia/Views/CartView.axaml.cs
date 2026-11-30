using Avalonia.Interactivity;
using Wdc.Cube.Avalonia;
using WdcStore.Presentation.Modules.Home.Cart;
using WdcStore.Scopes.Home.Cart;

namespace WdcStore.Avalonia.Views;

public sealed partial class CartView : ScopeView
{
    public CartView() => InitializeComponent();

    private CartScope S => (CartScope)Scope!;

    private void OnContinue(object? sender, RoutedEventArgs e) => _ = S.OnContinue();

    private void OnBuy(object? sender, RoutedEventArgs e) => _ = S.OnBuy();
}
