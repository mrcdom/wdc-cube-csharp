using Wdc.Domain;
using Wdc.Generators;
using Wdc.Persistence;
using WdcStore.Domain.Purchases;

namespace WdcStore.Persistence;

/// <summary>
/// A purchase is written with its items in one transaction, by the framework's cascade: its items
/// belong to it — they are inserted with it, synchronised on update when the projection marks them, and deleted with it.
/// </summary>
[SqlTable(typeof(Purchase), "purchase", "pu", GeneratedKey = true)]
[Reference(nameof(Purchase.User), "user_id")]
[Collection(nameof(Purchase.Items), "purchase_id", CascadeDelete = true)]
[Collection(nameof(Purchase.Amendments), "purchase_id", CascadeDelete = true)]
public sealed partial class PurchaseRepository(Database database)
    : SqlRepository<Purchase, PurchaseCriteria, long>(database, Mapping), IPurchaseRepository
{
    private static partial IReadOnlyList<SortSpec> Sorting(PurchaseOrderBy order) => order switch
    {
        PurchaseOrderBy.NewestFirst => [SortSpec.Desc("id")],
        PurchaseOrderBy.MostRecentPurchaseFirst => [SortSpec.Desc("buy_date"), SortSpec.Desc("id")],
        PurchaseOrderBy.EarliestPurchaseFirst => [SortSpec.Asc("buy_date")],
        _ => [SortSpec.Asc("id")],
    };

    /// <summary>A purchase is made when it is created (the cart is not stored): it comes with its date.</summary>
    public override Task<bool> Insert(Purchase bean, Purchase? projection = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bean);
        if (bean.BuyDate is null)
        {
            throw new InvalidRequestException("a purchase needs its date of purchase");
        }

        return base.Insert(bean, projection, cancellationToken);
    }

    /// <summary>Purchases of users whose name matches: the name is a field of the user, correlated by the foreign key.</summary>
    private static partial ISqlFragment? CustomerNameCondition(PurchaseCriteria criteria, FilterContext t)
    {
        if (!FilterContext.Asks(criteria.CustomerName))
        {
            return null;
        }

        var user = t.NewAlias("us");
        var onName = t.Translate(Sql.Column(user, "name"), criteria.CustomerName);
        return Sql.Exists(w =>
        {
            w.Append("SELECT 1 FROM ").Table("user_account").Append(' ').Identifier(user).Append(" WHERE ");
            Sql.And([Sql.Equal(Sql.Column(user, "id"), t.Column("user_id")), onName])!.Render(w);
        });
    }

    /// <summary>
    /// Purchases that contain the product asked for. The product is not a column of the purchase but of its items:
    /// the criterion is a field like the others; only where the condition applies changes.
    /// </summary>
    private static partial ISqlFragment? ProductIdCondition(PurchaseCriteria criteria, FilterContext t)
    {
        if (!FilterContext.Asks(criteria.ProductId))
        {
            return null;
        }

        var item = t.NewAlias("pi");
        var onProduct = t.Translate(Sql.Column(item, "product_id"), criteria.ProductId);
        return Sql.Exists(w =>
        {
            w.Append("SELECT 1 FROM ").Table("purchase_item").Append(' ').Identifier(item).Append(" WHERE ");
            Sql.And([Sql.Equal(Sql.Column(item, "purchase_id"), t.Column("id")), onProduct])!.Render(w);
        });
    }
}
