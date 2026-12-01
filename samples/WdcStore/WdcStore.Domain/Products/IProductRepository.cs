// Generated from WdcStore.Generators/Metadata/entities/Product.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace WdcStore.Domain.Products;

public interface IProductRepository : IRepository<Product, ProductCriteria, long>
{
    // <custom-code>
    /// <summary>The image of a product: <see langword="null"/> when it has none.</summary>
    /// <exception cref="KeyNotFoundException">No such product.</exception>
    Task<byte[]?> FetchImage(long productId, CancellationToken cancellationToken = default);
    // </custom-code>
}
