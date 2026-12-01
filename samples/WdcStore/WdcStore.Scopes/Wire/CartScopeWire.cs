// Generated from WdcStore.Generators/Metadata/scopes/CartScope.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Cube.Remote;
using WdcStore.Scopes.Home.Cart;

namespace WdcStore.Scopes.Wire;

/// <summary>How a CartScope travels to the client of a remote host, whose component 7eb485e5f843 draws it.</summary>
public sealed class CartScopeWire : ScopeWire<CartScope>
{
    public override string Vid => "7eb485e5f843";

    public override IReadOnlyList<WireEvent> Events { get; } =
    [
        new(1, "OnBuy"),
        new(2, "OnContinue"),
    ];

    public override CartScope Create() => new();

    public override void Write(CartScope scope, ScopeWriter json)
    {
        json.Views("lines", scope.Lines);
        json.Text("totalLabel", scope.TotalLabel);
        json.Message("errorMessage", scope.ErrorMessage);
        json.Boolean("buying", scope.Buying);
    }

    public override void Read(CartScope scope, ScopeReader json)
    {
        scope.Lines.Assign(json.Views<CartLineScope>("lines") ?? []);
        scope.TotalLabel = json.Text("totalLabel") ?? string.Empty;
        scope.ErrorMessage = json.Message("errorMessage");
        scope.Buying = json.Boolean("buying") ?? false;
    }

    public override void Bind(CartScope scope, IRemoteView view)
    {
        scope.OnBuy = () => view.Send(1);
        scope.OnContinue = () => view.Send(2);
    }

    // <custom-code>
    // </custom-code>
}
