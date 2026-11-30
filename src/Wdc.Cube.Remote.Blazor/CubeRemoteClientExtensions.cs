using Microsoft.Extensions.DependencyInjection;

namespace Wdc.Cube.Remote.Blazor;

/// <summary>
/// The client of remote views in Blazor WebAssembly: the host runs the presenters, and this page draws their scopes
/// with the application's views.
/// <code>
/// builder.RootComponents.Add&lt;CubeRemote&gt;("#app");
/// builder.Services.AddCubeViews(ViewCatalog.Register);   // the same views as anywhere else
/// builder.Services.AddCubeRemoteClient(ShopWires.Catalog);
/// </code>
/// </summary>
public static class CubeRemoteClientExtensions
{
    /// <summary>Registers the client: <paramref name="wires"/> say how the host's scopes travel.</summary>
    public static IServiceCollection AddCubeRemoteClient(this IServiceCollection services, WireCatalog wires,
        Action<RemoteClientOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(wires);
        var options = new RemoteClientOptions();
        configure?.Invoke(options);
        services.AddSingleton(options);
        services.AddSingleton(new RemoteClientWires(wires));
        return services;
    }
}

/// <summary>The application's wires, as the container holds them.</summary>
internal sealed record RemoteClientWires(WireCatalog Catalog);
