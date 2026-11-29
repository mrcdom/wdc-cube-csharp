using Wdc.Rest.Server;
using WdcStore.Hosting;
using WdcStore.Persistence;
using WdcStore.Server;

var builder = WebApplication.CreateBuilder(args);

var database = builder.Configuration.GetSection("Store:Database");
var store = StoreDatabase.Open(
    database.GetValue("Provider", DatabaseProvider.PostgreSql),
    database["ConnectionString"] ?? throw new InvalidOperationException("Store:Database:ConnectionString is missing."),
    database["Schema"] ?? "store");

using var startupLogs = LoggerFactory.Create(l => l.AddConsole());
var auth = StoreApi.AuthOptions(builder.Configuration, builder.Environment, startupLogs.CreateLogger("WdcStore.Server"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddStoreApi(store, auth);
builder.Services.AddStoreOpenApi();
builder.AddStoreOperations(store, RestServerMetrics.MeterName);

var app = builder.Build();

if (await store.EnsureCreated())
{
    app.Logger.LogInformation("WdcStore schema and demo data created ({Provider}).", store.Provider);
}

// The WebAssembly app: its files, and index.html for any address that is not the API's.
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.MapStoreHealth();
app.MapStoreApi();
app.MapStoreOpenApi();
app.MapFallbackToFile("index.html");

await app.RunAsync();
await store.DisposeAsync();

/// <summary>Entry point, visible to integration tests.</summary>
public partial class Program;
