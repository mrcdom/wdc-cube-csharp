using Wdc.Domain;
using WdcStore.Domain;
using WdcStore.Domain.Products;
using WdcStore.Scopes;
using WdcStore.Scopes.Home;
using WdcStore.Scopes.Home.Products;

namespace WdcStore.Presentation.Modules.Home.Products.Calls;

/// <summary>The catalogue's cards, A to Z: id, name and price.</summary>
public sealed class ProductListQuery(StoreRepositories repositories, int limit) : ResourceQuery<IReadOnlyList<Product>>
{
    public override Task<IReadOnlyList<Product>> Run(CancellationToken cancellationToken = default) =>
        repositories.Products.Fetch(
            new ProductCriteria()
                .WithOrderBy(ProductOrderBy.NameAToZ)
                .WithProjection(new Product { Id = Mark.Int64, Name = Mark.String, Price = Mark.Decimal }),
            limit: limit,
            cancellationToken: cancellationToken);
}
