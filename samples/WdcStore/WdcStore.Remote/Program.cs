using Wdc.Cube.Remote.Server;
using Wdc.Domain;
using WdcStore.Domain.Security;
using WdcStore.Hosting;
using WdcStore.Persistence;
using WdcStore.Presentation.Infra;
using WdcStore.Presentation.Modules;
using WdcStore.Scopes.Wire;

var builder = WebApplication.CreateBuilder(args);

var database = builder.Configuration.GetSection("Store:Database");
var store = StoreDatabase.Open(
    database.GetValue("Provider", DatabaseProvider.PostgreSql),
    database["ConnectionString"] ?? throw new InvalidOperationException("Store:Database:ConnectionString is missing."),
    database["Schema"] ?? "store");
builder.Services.AddSingleton(store);
builder.Services.AddSingleton(TimeProvider.System);

// Each user's address key derives from this master key; in Development a random one is enough.
var historyMaster = builder.Configuration["Store:History:Key"] is { Length: > 0 } historyKey
    ? Convert.FromBase64String(historyKey)
    : builder.Environment.IsDevelopment()
        ? System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)
        : throw new InvalidOperationException("Store:History:Key is missing (Base64, 32 bytes).");
var throttle = new LoginThrottle(store.Security, TimeProvider.System); // failed logins, counted in the database

// Each session is one application, as a circuit is in the Blazor Server host: its own actor, set by the login, and the
// repositories protected for it. A signed-in user's session waits for its socket to come back (a reload).
builder.Services.AddCubeRemote(StoreWires.Catalog, session =>
{
    var actors = new ActorSource();
    var authentication = new LocalAuthentication(store.Repositories, actors,
        id => WdcStore.Domain.Users.HistoryKeys.Derive(historyMaster, id), throttle);
    var app = new RootPresenter(session.History, StoreProtection.Protect(store.Repositories, actors), new SessionMemory(),
        session.Dispatcher, session.Time, session.Services.GetRequiredService<ILoggerFactory>().CreateLogger<RootPresenter>(),
        authentication);
    var remote = RemoteApplication.Of(app, app.Start);
    remote.KeepsSessionWithoutConnection = () => app.Subject is not null;
    return remote;
}, options =>
{
    // The key that signs the session ids and the addresses; every instance behind one address needs the same.
    if (builder.Configuration["Store:Remote:Key"] is { Length: > 0 } remoteKey)
    {
        options.Key = Convert.FromBase64String(remoteKey);
    }
});
builder.AddStoreOperations(store, RemoteServerMetrics.MeterName);

var app = builder.Build();

if (await store.EnsureCreated())
{
    app.Logger.LogInformation("WdcStore schema and demo data created ({Provider}).", store.Provider);
}

app.MapStoreHealth();
app.UseWebSockets();
app.UseCubeRemoteSession(); // the page gets its session id
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.MapCubeRemote();
app.MapProductImages();
app.MapFallbackToFile("index.html");

await app.RunAsync();
await store.DisposeAsync();

/// <summary>Entry point, visible to integration tests.</summary>
public partial class Program;

/// <summary>
/// The session's own memory: the session itself survives a reload of the page (its id stays in the tab), so what the
/// presentation keeps here lives as long as it.
/// </summary>
internal sealed class SessionMemory : ISessionStore
{
    private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

    public Task<string?> Get(string key) => Task.FromResult(_values.GetValueOrDefault(key));

    public Task Set(string key, string value)
    {
        _values[key] = value;
        return Task.CompletedTask;
    }

    public Task Remove(string key)
    {
        _values.Remove(key);
        return Task.CompletedTask;
    }
}
