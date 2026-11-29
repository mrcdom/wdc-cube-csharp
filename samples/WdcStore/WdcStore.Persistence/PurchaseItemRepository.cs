using Wdc.Domain;
using Wdc.Generators;
using Wdc.Persistence;
using WdcStore.Domain.Purchases;

namespace WdcStore.Persistence;

/// <summary>The items of the purchases: their table and their criteria; written alone or with their purchase.</summary>
[SqlTable(typeof(PurchaseItem), "purchase_item", "pi", GeneratedKey = true)]
[Reference(nameof(PurchaseItem.Purchase), "purchase_id")]
[Reference(nameof(PurchaseItem.Product), "product_id")]
public sealed partial class PurchaseItemRepository(Database database)
    : SqlRepository<PurchaseItem, PurchaseItemCriteria, long>(database, Mapping), IPurchaseItemRepository
{
    private static partial IReadOnlyList<SortSpec> Sorting(PurchaseItemOrderBy order) => order switch
    {
        PurchaseItemOrderBy.NewestFirst => [SortSpec.Desc("id")],
        PurchaseItemOrderBy.MostExpensiveFirst => [SortSpec.Desc("price")],
        PurchaseItemOrderBy.LargestQuantityFirst => [SortSpec.Desc("amount")],
        _ => [SortSpec.Asc("id")],
    };

    public override Task<bool> Insert(PurchaseItem bean, PurchaseItem? projection = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bean);
        if (bean.Amount is not > 0)
        {
            throw new InvalidRequestException("the item's amount must be greater than zero");
        }

        return base.Insert(bean, projection, cancellationToken);
    }

    /// <summary>
    /// Items whose purchases belong to the user asked for. The user owns the purchase, not the item: the condition
    /// applies to the purchase, correlated by the foreign key.
    /// </summary>
    private static partial ISqlFragment? UserIdCondition(PurchaseItemCriteria criteria, FilterContext t)
    {
        if (!FilterContext.Asks(criteria.UserId))
        {
            return null;
        }

        var purchase = t.NewAlias("pu");
        var onUser = t.Translate(Sql.Column(purchase, "user_id"), criteria.UserId);
        return Sql.Exists(w =>
        {
            w.Append("SELECT 1 FROM ").Table("purchase").Append(' ').Identifier(purchase).Append(" WHERE ");
            Sql.And([Sql.Equal(Sql.Column(purchase, "id"), t.Column("purchase_id")), onUser])!.Render(w);
        });
    }
}
