using Wdc.Domain;

namespace WdcStore.Domain.Purchases;

public sealed partial class PurchaseCriteria : Criteria<PurchaseCriteria, Purchase, PurchaseOrderBy>
{
    public partial ComparableCriterion<PurchaseCriteria, long?> PurchaseId { get; }

    public partial Criterion<PurchaseCriteria, long?> UserId { get; }

    public partial ComparableCriterion<PurchaseCriteria, DateTimeOffset?> BuyDate { get; }

    /// <summary>Purchases that contain the product (a field of the items, not of the purchase).</summary>
    public partial Criterion<PurchaseCriteria, long?> ProductId { get; }

    /// <summary>Purchases of users whose name matches (a field of the user, not of the purchase).</summary>
    public partial TextCriterion<PurchaseCriteria> CustomerName { get; }
}
