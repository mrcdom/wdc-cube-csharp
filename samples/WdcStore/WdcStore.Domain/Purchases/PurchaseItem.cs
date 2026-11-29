using Wdc.Generators;
using WdcStore.Domain.Products;

namespace WdcStore.Domain.Purchases;

[Entity]
public sealed partial class PurchaseItem
{
    public long? Id { get; set; }

    public int? Amount { get; set; }

    /// <summary>The unit price when bought.</summary>
    public decimal? Price { get; set; }

    public Purchase? Purchase { get; set; }

    public Product? Product { get; set; }
}
