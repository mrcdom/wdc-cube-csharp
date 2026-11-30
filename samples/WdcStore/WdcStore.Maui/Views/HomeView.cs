using MauiReactor;
using Microsoft.Maui.Devices;
using Wdc.Cube.Maui;
using WdcStore.I18n;
using WdcStore.Scopes.Home;
using static WdcStore.Maui.Views.Ui;
using Controls = Microsoft.Maui.Controls;

namespace WdcStore.Maui.Views;

/// <summary>
/// The bar (greeting, cart with its count, administration, sign out) and the content: a face of the store, or the two
/// panels. On a narrow screen the panels are two tabs; on a wide one, side by side.
/// </summary>
public sealed class HomeView : ScopeComponent<HomeScope, HomeView.Tabs>
{
    /// <summary>Below this width (in device-independent units) the panels become tabs.</summary>
    private const double CompactWidth = 518;

    public sealed class Tabs
    {
        public bool ShowPurchases { get; set; }
    }

    protected override VisualNode Draw() => new Grid("Auto,*", "*")
    {
        Bar(),
        new ScrollView
        {
            new VStack(spacing: StoreTokens.SpaceMd)
            {
                Scope.Content is not null ? Slot(Scope.Content) : Panels(),
            }
            .Padding(StoreTokens.SpaceMd),
        }
        .GridRow(1),
    };

    private Grid Bar() => new Grid("Auto,Auto", "*,Auto")
    {
        new Label("🛍 " + T(MessageKeys.CommonAppName))
            .FontSize(StoreTokens.FontSizeLg)
            .FontAttributes(Controls.FontAttributes.Bold)
            .TextColor(StoreTokens.OnPrimary)
            .VCenter()
            .OnTapped(() => _ = Scope.OnHome()),
        new Label(T(Scope.Greeting))
            .FontSize(StoreTokens.FontSizeSm)
            .TextColor(StoreTokens.OnPrimary)
            .LineBreakMode(Microsoft.Maui.LineBreakMode.TailTruncation)
            .GridRow(1),
        new HStack(spacing: StoreTokens.SpaceSm)
        {
            BarButton(Scope.CartCount > 0 ? $"🛒 {Number(Scope.CartCount)}" : "🛒", () => _ = Scope.OnOpenCart()).AutomationId("cart"),
            Scope.ShowAdmin ? BarButton(T(MessageKeys.AdminTitle), () => _ = Scope.OnOpenAdmin()).AutomationId("admin") : null,
            BarButton(T(MessageKeys.HomeSignOut), () => _ = Scope.OnExit()).AutomationId("exit"),
        }
        .GridColumn(1)
        .GridRowSpan(2)
        .VCenter(),
    }
    .BackgroundColor(StoreTokens.Primary)
    .ColumnSpacing(StoreTokens.SpaceSm)
    .Padding(StoreTokens.SpaceMd, StoreTokens.SpaceSm);

    private static Button BarButton(string text, Action onClick) => new Button(text)
        .OnClicked(onClick)
        .BackgroundColor(StoreTokens.Primary)
        .TextColor(StoreTokens.OnPrimary)
        .BorderColor(StoreTokens.OnPrimaryLine)
        .BorderWidth(1)
        .Padding(StoreTokens.SpaceSm, 0)
        .HeightRequest(36)
        .CornerRadius((int)StoreTokens.RadiusSm);

    private VisualNode Panels()
    {
        var display = DeviceDisplay.Current.MainDisplayInfo;
        var width = display.Density > 0 ? Math.Min(display.Width, display.Height) / display.Density : CompactWidth;
        if (width >= CompactWidth)
        {
            return new Grid("Auto", "3*,2*")
            {
                Slot(Scope.Products),
                Slot(Scope.Purchases)?.GridColumn(1),
            }
            .ColumnSpacing(StoreTokens.SpaceLg);
        }

        return new VStack(spacing: StoreTokens.SpaceMd)
        {
            new Grid("Auto", "*,*")
            {
                TabButton(T(MessageKeys.ProductsTitle), !Local.ShowPurchases, false).AutomationId("tab-products"),
                TabButton(T(MessageKeys.PurchasesTitle), Local.ShowPurchases, true).AutomationId("tab-purchases").GridColumn(1),
            }
            .ColumnSpacing(StoreTokens.SpaceSm),
            Local.ShowPurchases ? Slot(Scope.Purchases) : Slot(Scope.Products),
        };
    }

    private Button TabButton(string text, bool selected, bool purchases) => new Button(text)
        .OnClicked(() => UpdateLocal(tabs => tabs.ShowPurchases = purchases))
        .BackgroundColor(selected ? StoreTokens.Primary : StoreTokens.Surface)
        .TextColor(selected ? StoreTokens.OnPrimary : StoreTokens.Primary)
        .BorderColor(StoreTokens.Primary)
        .BorderWidth(1)
        .CornerRadius((int)StoreTokens.RadiusSm);
}
