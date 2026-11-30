using Avalonia.Controls;
using Avalonia.Interactivity;
using Wdc.Cube.Avalonia;
using WdcStore.Presentation.Modules.Home.Purchases;
using WdcStore.Scopes.Home.Purchases;

namespace WdcStore.Avalonia.Views;

public sealed partial class PurchasesPanelView : ScopeView
{
    public PurchasesPanelView() => InitializeComponent();

    private PurchasesPanelScope S => (PurchasesPanelScope)Scope!;

    private void OnOpen(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: PurchaseCard card })
        {
            _ = S.OnOpenReceipt(card.Id);
        }
    }

    private void OnPrevious(object? sender, RoutedEventArgs e) => _ = S.OnPrevious();

    private void OnNext(object? sender, RoutedEventArgs e) => _ = S.OnNext();
}
