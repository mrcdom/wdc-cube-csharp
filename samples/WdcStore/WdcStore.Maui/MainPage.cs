using MauiReactor;
using WdcStore.Maui.Views;

namespace WdcStore.Maui;

/// <summary>The only page: the application's scope, drawn by the catalog. The navigation is the application's.</summary>
public sealed class MainPage : Component
{
    private static readonly Wdc.Cube.Maui.ScopeViewCatalog s_views = ViewCatalog.Create();

    public override VisualNode Render() => new ContentPage
    {
        s_views.Render(StoreApp.Presenter.Scope),
    }
    .BackgroundColor(StoreTokens.Bg);
}
