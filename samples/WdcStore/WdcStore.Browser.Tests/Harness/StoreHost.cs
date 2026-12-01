using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Wdc.Domain;
using WdcStore.Persistence;

namespace WdcStore.Browser.Tests;

/// <summary>
/// One of the WdcStore hosts, served by Kestrel on a free port of this machine, over a throwaway schema of the
/// PostgreSQL test database: the host creates it with the demo data, and it is dropped at the end.
/// </summary>
public sealed class StoreHost<TProgram> : IAsyncLifetime
    where TProgram : class
{
    private const string Variable = "WDC_TEST_POSTGRES";

    private readonly string _schema = "wdc_browser_" + Guid.NewGuid().ToString("N")[..10];
    private string? _connectionString;
    private WebApplicationFactory<TProgram>? _factory;

    public Uri Address => _factory?.ClientOptions.BaseAddress ?? throw new InvalidOperationException("Not started.");

    public string? SkipReason { get; private set; }

    public ValueTask InitializeAsync()
    {
        _connectionString = Environment.GetEnvironmentVariable(Variable);
        if (_connectionString is null)
        {
            SkipReason = $"{Variable} is not set (run: source scripts/test-env.sh)";
            return ValueTask.CompletedTask;
        }

        _factory = new WebApplicationFactory<TProgram>().WithWebHostBuilder(host => host
            .UseSetting("Store:Database:ConnectionString", _connectionString)
            .UseSetting("Store:Database:Schema", _schema)
            .ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning)));
        _factory.UseKestrel(kestrel => kestrel.Listen(IPAddress.Loopback, 0));
        _factory.StartServer();
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
            await using var store = StoreDatabase.Open(DatabaseProvider.PostgreSql, _connectionString!, _schema);
            await store.Drop();
        }
    }
}
