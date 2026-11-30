using Avalonia.Interactivity;
using Wdc.Cube.Avalonia;
using WdcStore.Presentation.Modules.Home;
using WdcStore.Scopes.Home;

namespace WdcStore.Avalonia.Views;

public sealed partial class HomeView : ScopeView
{
    public HomeView() => InitializeComponent();

    private HomeScope S => (HomeScope)Scope!;

    private void OnHome(object? sender, RoutedEventArgs e) => _ = S.OnHome();

    private void OnCart(object? sender, RoutedEventArgs e) => _ = S.OnOpenCart();

    private void OnAdmin(object? sender, RoutedEventArgs e) => _ = S.OnOpenAdmin();

    private void OnExit(object? sender, RoutedEventArgs e) => _ = S.OnExit();
}
