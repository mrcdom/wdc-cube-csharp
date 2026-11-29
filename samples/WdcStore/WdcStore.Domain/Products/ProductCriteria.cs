using Wdc.Domain;

namespace WdcStore.Domain.Products;

public sealed partial class ProductCriteria : Criteria<ProductCriteria, Product, ProductOrderBy>
{
    public partial ComparableCriterion<ProductCriteria, long?> ProductId { get; }

    public partial TextCriterion<ProductCriteria> Name { get; }

    public partial ComparableCriterion<ProductCriteria, decimal?> Price { get; }

    public partial TextCriterion<ProductCriteria> Description { get; }
}
