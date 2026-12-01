// Generated from WdcStore.Generators/Metadata/entities/Product.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;
using Wdc.Persistence;
using WdcStore.Domain.Products;

namespace WdcStore.Persistence;

/// <summary>Products: their table, their criteria, and the image apart (it only comes when asked for).</summary>
public sealed class ProductRepository(Database database)
    : SqlRepository<Product, ProductCriteria, long>(database, Mapping), IProductRepository
{
    /// <summary>How a product is stored; every relation that reaches a product uses it (and its conditions).</summary>
    public static readonly EntityMapping<Product> Mapping = EntityMapping.For(Product.Model, "product", "pr")
        .Key("id", generated: true)
        .Column("name")
        .Column("price")
        .Column("description")
        .Column("image")
        .Conditions<ProductCriteria>(Conditions)
        .Ordering<ProductOrderBy>(order => order switch
        {
            ProductOrderBy.NewestFirst => [SortSpec.Desc("id")],
            ProductOrderBy.NameAToZ => [SortSpec.Asc("name")],
            ProductOrderBy.CheapestFirst => [SortSpec.Asc("price")],
            ProductOrderBy.MostExpensiveFirst => [SortSpec.Desc("price")],
            _ => [SortSpec.Asc("id")], // OldestFirst
        })
        .Build();

    /// <summary>The criteria of Product as SQL conditions on its table.</summary>
    private static ISqlFragment? Conditions(ProductCriteria criteria, FilterContext context) => Sql.And([
        context.Translate("id", criteria.ProductId),
        context.Translate("name", criteria.Name),
        context.Translate("price", criteria.Price),
        context.Translate("description", criteria.Description),
        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),
    ]);

    // <custom-code>
    public async Task<byte[]?> FetchImage(long productId, CancellationToken cancellationToken = default)
    {
        var product = await FetchById(productId, new Product { Image = Mark.Bytes }, cancellationToken)
                      ?? throw new KeyNotFoundException($"No product {productId}.");
        return product.Image;
    }
    // </custom-code>
}
