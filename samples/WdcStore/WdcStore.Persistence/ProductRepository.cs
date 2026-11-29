using Wdc.Domain;
using Wdc.Generators;
using Wdc.Persistence;
using WdcStore.Domain.Products;

namespace WdcStore.Persistence;

/// <summary>Products: their table, their criteria, and the image apart (it only comes when asked for).</summary>
[SqlTable(typeof(Product), "product", "pr", GeneratedKey = true)]
public sealed partial class ProductRepository(Database database)
    : SqlRepository<Product, ProductCriteria, long>(database, Mapping), IProductRepository
{
    private static partial IReadOnlyList<SortSpec> Sorting(ProductOrderBy order) => order switch
    {
        ProductOrderBy.NewestFirst => [SortSpec.Desc("id")],
        ProductOrderBy.NameAToZ => [SortSpec.Asc("name")],
        ProductOrderBy.CheapestFirst => [SortSpec.Asc("price")],
        ProductOrderBy.MostExpensiveFirst => [SortSpec.Desc("price")],
        _ => [SortSpec.Asc("id")],
    };

    public async Task<byte[]?> FetchImage(long productId, CancellationToken cancellationToken = default)
    {
        var product = await FetchById(productId, new Product { Image = Mark.Bytes }, cancellationToken)
                      ?? throw new KeyNotFoundException($"No product {productId}.");
        return product.Image;
    }
}
