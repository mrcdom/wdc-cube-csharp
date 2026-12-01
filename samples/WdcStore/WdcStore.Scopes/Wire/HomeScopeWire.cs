// Generated from WdcStore.Generators/Metadata/scopes/HomeScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube;
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home;
using WdcStore.Scopes.Home.Products;
using WdcStore.Scopes.Home.Purchases;

namespace WdcStore.Scopes.Wire;

/// <summary>How a HomeScope travels to the client of a remote host, whose component 473dbdd7a36a draws it.</summary>
public sealed class HomeScopeWire : ScopeWire<HomeScope>
{
    public override string Vid => "473dbdd7a36a";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnOpenCart"),
        new(2, "OnOpenAdmin"),
        new(3, "OnExit"),
        new(4, "OnHome"),
    ];

    public override HomeScope Create() => new();

    public override void Write(HomeScope scope, ScopeWriter json)
    {
        json.Message("greeting", scope.Greeting);
        json.Int32("cartCount", scope.CartCount);
        json.View("content", scope.Content);
        json.View("products", scope.Products);
        json.View("purchases", scope.Purchases);
        json.Boolean("showAdmin", scope.ShowAdmin);
    }

    public override void Read(HomeScope scope, ScopeReader json)
    {
        scope.Greeting = json.Message("greeting");
        scope.CartCount = json.Int32("cartCount") ?? 0;
        scope.Content = json.View<Scope>("content");
        scope.Products = json.View<ProductsPanelScope>("products");
        scope.Purchases = json.View<PurchasesPanelScope>("purchases");
        scope.ShowAdmin = json.Boolean("showAdmin") ?? false;
    }

    public override void Bind(HomeScope scope, IRemoteView view)
    {
        scope.OnOpenCart = () => view.Send(1);
        scope.OnOpenAdmin = () => view.Send(2);
        scope.OnExit = () => view.Send(3);
        scope.OnHome = () => view.Send(4);
    }

    // <custom-code>
    // </custom-code>
}
