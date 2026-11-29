using Wdc.Domain;
using WdcStore.Domain;
using WdcStore.Domain.Security;
using WdcStore.Persistence;
using WdcStore.Presentation.Infra;

namespace WdcStore.Presentation.Tests;

/// <summary>A WdcStore database in a throwaway schema, with the demo's own DDL and data.</summary>
public class StoreDatabaseFixture : IAsyncLifetime
{
    public StoreDatabaseFixture()
        : this(DatabaseProvider.PostgreSql, "WDC_TEST_POSTGRES")
    {
    }

    protected StoreDatabaseFixture(DatabaseProvider provider, string variable)
    {
        Provider = provider;
        Variable = variable;
    }

    public DatabaseProvider Provider { get; }

    public string Variable { get; }

    public StoreDatabase? Store { get; private set; }

    public string SkipReason => $"{Variable} is not set (run: source scripts/test-env.sh)";

    public async ValueTask InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable(Variable) is not { } connectionString)
        {
            return;
        }

        Store = StoreDatabase.Open(Provider, connectionString, "wdc_test_" + Guid.NewGuid().ToString("N")[..10]);
        await Store.EnsureCreated();
        await OnReady();
    }

    /// <summary>The master key of the users' address keys, one per fixture.</summary>
    public byte[] HistoryMaster { get; } = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);

    /// <summary>As Blazor Server does: repositories protected for the session's actor, set by the login.</summary>
    public virtual (StoreRepositories Repositories, IAuthentication Authentication) Connect()
    {
        var actors = new ActorSource();
        return (StoreProtection.Protect(Store!.Repositories, actors),
            new LocalAuthentication(Store.Repositories, actors, id => Domain.Users.HistoryKeys.Derive(HistoryMaster, id),
                new LoginThrottle(Store.Security, TimeProvider.System)));
    }

    protected virtual Task OnReady() => Task.CompletedTask;

    protected virtual Task OnDisposing() => Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (Store is not null)
        {
            await OnDisposing();
            await Store.Drop();
            await Store.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }
}
