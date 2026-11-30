using Avalonia.Interactivity;
using Wdc.Cube.Avalonia;
using WdcStore.Presentation.Modules.Home.Admin.Amend;
using WdcStore.Scopes.Home.Admin.Amend;

namespace WdcStore.Avalonia.Views;

public sealed partial class AmendLineView : ScopeView
{
    public AmendLineView() => InitializeComponent();

    private AmendLineScope S => (AmendLineScope)Scope!;

    private void OnMinus(object? sender, RoutedEventArgs e) => _ = S.OnChangeNewQuantity(S.NewQuantity - 1);

    private void OnPlus(object? sender, RoutedEventArgs e) => _ = S.OnChangeNewQuantity(S.NewQuantity + 1);
}
