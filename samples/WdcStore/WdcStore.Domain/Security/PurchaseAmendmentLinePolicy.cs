using Wdc.Domain;
using WdcStore.Domain.Purchases;

namespace WdcStore.Domain.Security;

/// <summary>The lines of the errata: read by whoever reads the errata, recorded with it.</summary>
public static class PurchaseAmendmentLinePolicy
{
    private static readonly string[] s_fields = ["itemId", "price", "amountBefore", "amountAfter", "amendment", "product"];

    public static DataPolicy<PurchaseAmendmentLine, PurchaseAmendmentLineCriteria> Build(StorePolicies all, StoreRepositories store)
    {
        ArgumentNullException.ThrowIfNull(all);
        ArgumentNullException.ThrowIfNull(store);
        return DataPolicy.For(PurchaseAmendmentLine.Model, () => new PurchaseAmendmentLineCriteria())
            .Reference("amendment", () => all.Amendments)
            .Reference("product", () => all.Products)
            .Criterion("purchaseAmendmentLineId", "id")
            .Criterion("purchaseAmendmentId", "amendment")
            .Criterion("userId", "amendment.purchase.user")
            .Grant(StorePolicies.Super, g => g.Read(s_fields).Create(s_fields).Update(s_fields).Delete())
            .Grant([.. StorePolicies.Admin, .. StorePolicies.Manager], g => g.Read(s_fields).Create(s_fields))
            .Grant(StorePolicies.Customer, g => g.Rows(new OwnAmendmentLines(store)).Read(s_fields))
            .Build();
    }
}

/// <summary>The lines of the errata of the actor's purchases.</summary>
internal sealed class OwnAmendmentLines(StoreRepositories store) : IRowScope<PurchaseAmendmentLine, PurchaseAmendmentLineCriteria>
{
    public void Restrict(PurchaseAmendmentLineCriteria group, Actor actor) => group.UserId.Eq(StorePolicies.IdOf(actor));

    public async ValueTask<bool> Covers(PurchaseAmendmentLine row, Actor actor, CancellationToken cancellationToken)
    {
        var purchase = row.Amendment?.Purchase;
        if (purchase is null && row.Amendment?.Id is { } amendmentId)
        {
            purchase = (await store.Amendments.FetchById(amendmentId,
                new PurchaseAmendment { Purchase = new Purchase { User = new Users.User { Id = Mark.Int64 } } }, cancellationToken))?.Purchase;
        }

        return await Owners.OfPurchase(store, purchase, cancellationToken) == StorePolicies.IdOf(actor);
    }

    public PurchaseAmendmentLine? Projection() =>
        new() { Amendment = new PurchaseAmendment { Purchase = new Purchase { User = new Users.User { Id = Mark.Int64 } } } };
}
