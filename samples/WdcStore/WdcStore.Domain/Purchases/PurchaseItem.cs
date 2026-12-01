// Generated from WdcStore.Generators/Metadata/entities/PurchaseItem.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;
using WdcStore.Domain.Products;

namespace WdcStore.Domain.Purchases;

public sealed class PurchaseItem : IKeyedEntity
{
    public static readonly EntityModel<PurchaseItem> Model = EntityModel.For(() => new PurchaseItem())
        .Key(ValueKinds.Int64, "id", i => i.Id, (i, value) => i.Id = value)
        .Field(ValueKinds.Int32, "amount", i => i.Amount, (i, value) => i.Amount = value)
        .Field(ValueKinds.Decimal, "price", i => i.Price, (i, value) => i.Price = value)
        .Reference("purchase", i => i.Purchase, (i, value) => i.Purchase = value, () => Purchase.Model)
        .Reference("product", i => i.Product, (i, value) => i.Product = value, () => Product.Model)
        .Build();

    public long? Id { get; set; }

    public int? Amount { get; set; }

    /// <summary>The unit price when bought.</summary>
    public decimal? Price { get; set; }

    public Purchase? Purchase { get; set; }

    public Product? Product { get; set; }

    object? IKeyedEntity.Key => Id;

    // <custom-code>
    // </custom-code>
}
