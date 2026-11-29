using Wdc.Domain;
using Wdc.Generators;
using Wdc.Persistence;
using WdcStore.Domain.Purchases;

namespace WdcStore.Persistence;

/// <summary>The errata of the purchases: inserted with their lines, deleted with their purchase.</summary>
[SqlTable(typeof(PurchaseAmendment), "purchase_amendment", "pa", GeneratedKey = true)]
[Column(nameof(PurchaseAmendment.Date), "amend_date")]
[Reference(nameof(PurchaseAmendment.Purchase), "purchase_id")]
[Reference(nameof(PurchaseAmendment.Author), "author_id")]
[Collection(nameof(PurchaseAmendment.Lines), "amendment_id", CascadeDelete = true)]
public sealed partial class PurchaseAmendmentRepository(Database database)
    : SqlRepository<PurchaseAmendment, PurchaseAmendmentCriteria, long>(database, Mapping), IPurchaseAmendmentRepository
{
    private static partial IReadOnlyList<SortSpec> Sorting(PurchaseAmendmentOrderBy order) => order switch
    {
        PurchaseAmendmentOrderBy.NewestFirst => [SortSpec.Desc("id")],
        _ => [SortSpec.Asc("id")],
    };

    /// <summary>
    /// An errata is written whole — its own fields and its lines, whatever projection came — so its record never
    /// lacks what it corrected.
    /// </summary>
    public override Task<bool> Insert(PurchaseAmendment bean, PurchaseAmendment? projection = null,
        CancellationToken cancellationToken = default) =>
        base.Insert(bean, null, cancellationToken);

    /// <summary>Errata whose purchases belong to the user asked for (the user owns the purchase).</summary>
    private static partial ISqlFragment? UserIdCondition(PurchaseAmendmentCriteria criteria, FilterContext t)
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
