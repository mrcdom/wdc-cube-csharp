using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.Scopes.Home.Admin.Amend;
using static WdcStore.Maui.Views.Ui;

namespace WdcStore.Maui.Views;

/// <summary>A line of a purchase being corrected: its price and quantity, and the new quantity.</summary>
public sealed class AmendLineView : ScopeComponent<AmendLineScope>
{
    protected override VisualNode Draw() => new Grid("Auto,Auto", "*,Auto")
    {
        Body(Scope.Name),
        Muted($"{Scope.PriceLabel} × {Number(Scope.Quantity)}").GridRow(1),
        QuantityPicker(Scope.NewQuantity,
                () => _ = Scope.OnChangeNewQuantity(Scope.NewQuantity - 1),
                () => _ = Scope.OnChangeNewQuantity(Scope.NewQuantity + 1),
                $"amend-{Scope.ItemId}")
            .GridRowSpan(2).GridColumn(1).VCenter(),
    }
    .Padding(0, StoreTokens.SpaceSm);
}
