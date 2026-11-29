using Wdc.Generators;
using WdcStore.Domain.Products;

namespace WdcStore.Domain.Purchases;

/// <summary>
/// One item corrected by an errata: the amount it had and the one it has now (0: removed). The item is kept by its
/// key only, since a removed item no longer exists; the product and the price say what it was.
/// </summary>
[Entity]
public sealed partial class PurchaseAmendmentLine
{
    public long? Id { get; set; }

    /// <summary>The item corrected (of the amendment's purchase).</summary>
    public long? ItemId { get; set; }

    /// <summary>The unit price of the item, as bought (filled in from the item).</summary>
    public decimal? Price { get; set; }

    /// <summary>The amount before the correction (filled in from the item; if sent, it must match it).</summary>
    public int? AmountBefore { get; set; }

    /// <summary>The amount after it: smaller than before; 0 removes the item.</summary>
    public int? AmountAfter { get; set; }

    public PurchaseAmendment? Amendment { get; set; }

    /// <summary>The item's product (filled in from the item).</summary>
    public Product? Product { get; set; }
}
