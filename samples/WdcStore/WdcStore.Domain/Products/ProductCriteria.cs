// Generated from WdcStore.Generators/Metadata/entities/Product.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace WdcStore.Domain.Products;

public sealed class ProductCriteria : Criteria<ProductCriteria, Product, ProductOrderBy>
{
    public ProductCriteria()
    {
        ProductId = Comparable(ValueKinds.Int64, "productId");
        Name = Text("name");
        Price = Comparable(ValueKinds.Decimal, "price");
        Description = Text("description");
    }

    public ComparableCriterion<ProductCriteria, long?> ProductId { get; }

    public TextCriterion<ProductCriteria> Name { get; }

    public ComparableCriterion<ProductCriteria, decimal?> Price { get; }

    public TextCriterion<ProductCriteria> Description { get; }

    // <custom-code>
    // </custom-code>
}
