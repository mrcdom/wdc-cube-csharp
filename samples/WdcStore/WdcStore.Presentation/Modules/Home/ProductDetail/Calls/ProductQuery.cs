using Wdc.Domain;
using WdcStore.Domain;
using WdcStore.Domain.Products;
using WdcStore.Presentation.Infra;
using WdcStore.Scopes;
using WdcStore.Scopes.Home;
using WdcStore.Scopes.Home.ProductDetail;

namespace WdcStore.Presentation.Modules.Home.ProductDetail.Calls;

/// <summary>A product's page: name, price and description.</summary>
/// <exception cref="ProductNotFoundException">No such product.</exception>
public sealed class ProductQuery(StoreRepositories repositories, long productId) : ResourceQuery<Product>
{
    public override async Task<Product> Run(CancellationToken cancellationToken = default) =>
        await repositories.Products.FetchById(productId, new Product
        {
            Id = Mark.Int64,
            Name = Mark.String,
            Price = Mark.Decimal,
            Description = Mark.String,
        }, cancellationToken) ?? throw new ProductNotFoundException(productId);
}
