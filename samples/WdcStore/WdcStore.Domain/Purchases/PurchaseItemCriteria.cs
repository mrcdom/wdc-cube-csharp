using Wdc.Domain;

namespace WdcStore.Domain.Purchases;

public sealed partial class PurchaseItemCriteria : Criteria<PurchaseItemCriteria, PurchaseItem, PurchaseItemOrderBy>
{
    public partial ComparableCriterion<PurchaseItemCriteria, long?> PurchaseItemId { get; }

    public partial Criterion<PurchaseItemCriteria, long?> PurchaseId { get; }

    public partial Criterion<PurchaseItemCriteria, long?> ProductId { get; }

    /// <summary>Items of the purchases of this user (virtual: through the purchase).</summary>
    public partial Criterion<PurchaseItemCriteria, long?> UserId { get; }

    public partial ComparableCriterion<PurchaseItemCriteria, int?> Amount { get; }

    public partial ComparableCriterion<PurchaseItemCriteria, decimal?> Price { get; }
}
