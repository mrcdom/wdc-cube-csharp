using Wdc.Cube;
using WdcStore.Domain;
using WdcStore.Presentation.Infra;
using WdcStore.Presentation.Modules.Home;
using WdcStore.Scopes;
using WdcStore.Scopes.Home;
using WdcStore.Scopes.Home.Cart;

namespace WdcStore.Presentation.Modules.Home.Cart;

/// <summary>The cart, under Home (whose cart it shows). Messages go away after a few seconds.</summary>
public sealed class CartPresenter(RootPresenter app) : CubePresenter<RootPresenter, CartScope>(app, new CartScope())
{
    public static readonly TimeSpan MessageDuration = TimeSpan.FromSeconds(3);

    private HomePresenter? _home;
    private ITimer? _messageTimer;

    private CartManager Cart => _home?.Cart ?? throw new InvalidOperationException("The cart is shown outside Home.");

    public override Task<bool> ApplyParameters(FlipIntent intent, bool initialization, bool last)
    {
        var keys = new HomeKeys(App, intent);
        if (!ReferenceEquals(_home, keys.Home))
        {
            if (_home is not null)
            {
                _home.Cart.Changed -= Refresh;
            }

            _home = keys.Home;
            _home!.Cart.Changed += Refresh;
        }

        if (initialization)
        {
            Scope.OnBuy = Action(1, OnBuy);
            Scope.OnContinue = Action(2, OnContinue);
        }

        Refresh();
        keys.ParentSlot(Scope);
        return Task.FromResult(true);
    }

    public override void Release()
    {
        if (_home is not null)
        {
            _home.Cart.Changed -= Refresh;
        }

        _messageTimer?.Dispose();
        base.Release();
    }

    /// <summary>Reconciles the lines by product: a line that stays keeps its scope.</summary>
    private void Refresh()
    {
        var current = Scope.Lines.ToDictionary(l => l.ProductId);
        Scope.Lines.Assign([.. Cart.Lines.Select(line =>
        {
            var row = current.GetValueOrDefault(line.ProductId) ?? NewRow(line.ProductId);
            row.Identity = line.ProductId;
            row.Name = line.Name;
            row.PriceLabel = Formats.Money(line.Price);
            row.Quantity = line.Quantity;
            row.ImageUrl = Formats.ProductImageUrl(line.ProductId);
            return row;
        })]);
        Scope.TotalLabel = Formats.Money(Cart.Total);
    }

    private CartLineScope NewRow(long productId)
    {
        var row = new CartLineScope { ProductId = productId };
        row.OnRemove = Action(1, () => OnRemove(productId), target: row);
        row.OnChangeQuantity = Action(2, FormParam.Int32("p.quantity"),
            quantity => OnChangeQuantity(productId, quantity), target: row);
        return row;
    }

    private Task OnContinue() => new HomeKeys(App).Flip();

    private void OnChangeQuantity(long productId, int quantity)
    {
        if (quantity < 1)
        {
            Show(CartMessages.QuantityBelowOne);
            return;
        }

        if (!Cart.SetQuantity(productId, quantity))
        {
            Show(CartMessages.ProductNotInCart);
        }
    }

    private async Task OnRemove(long productId)
    {
        if (Cart.Remove(productId) && Cart.Lines.Count == 0)
        {
            await new HomeKeys(App).Flip(); // nothing left to buy
        }
    }

    private async Task OnBuy()
    {
        var subject = App.Subject ?? throw new InvalidOperationException("No session.");
        Scope.Buying = true;
        try
        {
            var purchaseId = await Cart.Commit(subject);
            await new Receipt.ReceiptKeys(App) { PurchaseId = purchaseId, PurchaseMade = true }.Flip();
        }
        catch (InvalidCartItemException caught)
        {
            Show(new Message(caught.Message)); // the exception carries the key of its message
        }
        finally
        {
            if (!IsReleased)
            {
                Scope.Buying = false;
            }
        }
    }

    private void Show(Message message)
    {
        Scope.ErrorMessage = message;
        _messageTimer?.Dispose(); // a new message restarts the countdown
        _messageTimer = App.Time.CreateTimer(_ => App.Dispatcher.Post(() =>
        {
            if (!IsReleased && Scope.ErrorMessage == message)
            {
                Scope.ErrorMessage = null;
            }
        }), null, MessageDuration, Timeout.InfiniteTimeSpan);
    }

    /// <summary>The database or the server not answering is a notice on the cart; the cart is kept.</summary>
    protected override void OnActionFailure(string action, Exception caught)
    {
        if (caught is System.Data.Common.DbException or HttpRequestException)
        {
            App.Unexpected($"During execution of {action} action", caught); // the detail, for the log
            Show(CartMessages.Unavailable);
            return;
        }

        base.OnActionFailure(action, caught);
    }
}
