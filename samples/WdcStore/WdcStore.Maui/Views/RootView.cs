using MauiReactor;
using Wdc.Cube.Maui;
using WdcStore.Scopes;
using static WdcStore.Maui.Views.Ui;

namespace WdcStore.Maui.Views;

/// <summary>The body, and over it the application's error as a toast that a tap dismisses.</summary>
public sealed class RootView : ScopeComponent<RootScope>
{
    protected override VisualNode Draw() => new Grid
    {
        Slot(Scope.Body),
        Scope.ErrorMessage is null
            ? null
            : new Border
            {
                new Label(T(Scope.ErrorMessage)).TextColor(StoreTokens.OnPrimary).AutomationId("toast"),
            }
            .BackgroundColor(StoreTokens.Toast)
            .StrokeThickness(0)
            .StrokeCornerRadius(StoreTokens.RadiusSm)
            .Padding(StoreTokens.SpaceLg, StoreTokens.SpaceMd)
            .Margin(StoreTokens.SpaceLg)
            .VEnd()
            .OnTapped(() => _ = Scope.OnDismissError()),
    }
    .BackgroundColor(StoreTokens.Bg);
}
