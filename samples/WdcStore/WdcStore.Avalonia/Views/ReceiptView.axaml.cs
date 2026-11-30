using Avalonia.Interactivity;
using Wdc.Cube.Avalonia;
using WdcStore.Presentation.Modules.Home.Receipt;
using WdcStore.Scopes.Home.Receipt;

namespace WdcStore.Avalonia.Views;

public sealed partial class ReceiptView : ScopeView
{
    public ReceiptView() => InitializeComponent();

    private ReceiptScope S => (ReceiptScope)Scope!;

    private void OnContinue(object? sender, RoutedEventArgs e) => _ = S.OnContinue();
}
