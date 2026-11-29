using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WdcStore.Domain;
using WdcStore.Presentation.Infra;
using WdcStore.Server;

namespace WdcStore.Presentation.Tests;

/// <summary>
/// The WdcStore server in memory over the same throwaway database: each application instance connects as a
/// new client, through HTTP, with the remote repositories and the JWT login.
/// </summary>
public sealed class StoreHttpFixture : StoreDatabaseFixture
{
    private WebApplication? _server;

    public WebApplication Server => _server ?? throw new InvalidOperationException("Not started.");

    public override (StoreRepositories Repositories, IAuthentication Authentication) Connect()
    {
        var client = new Client.StoreClient(Server.GetTestClient());
        return (client.Repositories, client.Authentication);
    }

    /// <summary>A new client of the server.</summary>
    public Client.StoreClient NewClient() => new(Server.GetTestClient());

    protected override async Task OnReady()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(TimeProvider.System);
        // Every test client comes from the same address: the per-address limit has its own tests.
        builder.Services.AddStoreApi(Store!, new Server.StoreAuthOptions { AuthRequestsPerMinute = 0 });
        _server = builder.Build();
        _server.MapStoreApi();
        await _server.StartAsync();
    }

    protected override async Task OnDisposing()
    {
        if (_server is not null)
        {
            await _server.StopAsync();
            await _server.DisposeAsync();
        }
    }
}
