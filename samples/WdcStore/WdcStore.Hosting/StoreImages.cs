using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using WdcStore.Persistence;

namespace WdcStore.Hosting;

/// <summary>The product images, for the hosts that draw the products: the views ask for them by address.</summary>
public static class StoreImages
{
    /// <summary>
    /// <c>/image/product/{id}.png</c>: 200 with the PNG, 204 for a product without an image, 404 for an unknown one.
    /// </summary>
    public static IEndpointRouteBuilder MapProductImages(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/image/product/{productId:long}.png", async (long productId, StoreDatabase store) =>
        {
            try
            {
                var image = await store.Repositories.Products.FetchImage(productId);
                return image is null ? Results.NoContent() : Results.File(image, "image/png");
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
        });
        return endpoints;
    }
}
