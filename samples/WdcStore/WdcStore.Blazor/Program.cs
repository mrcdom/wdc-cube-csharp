using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Wdc.Cube.Blazor;
using Wdc.Domain;
using WdcStore.Blazor.Components;
using WdcStore.Blazor.Infra;
using WdcStore.Blazor.Views;
using WdcStore.Domain.Security;
using WdcStore.Hosting;
using WdcStore.I18n;
using WdcStore.Persistence;
using WdcStore.Presentation.Infra;

var builder = WebApplication.CreateBuilder(args);

var database = builder.Configuration.GetSection("Store:Database");
var store = StoreDatabase.Open(
    database.GetValue("Provider", DatabaseProvider.PostgreSql),
    database["ConnectionString"] ?? throw new InvalidOperationException("Store:Database:ConnectionString is missing."),
    database["Schema"] ?? "store");

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton(store);
// Each circuit is a session: its own actor, set by the login, and the repositories protected for it.
builder.Services.AddScoped<ActorSource>();
builder.Services.AddScoped(sp => StoreProtection.Protect(store.Repositories, sp.GetRequiredService<ActorSource>()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ISessionStore, BrowserSessionStore>(); // one per circuit, like the application

// Each user's address key derives from this master key; in Development a random one is enough.
var historyMaster = builder.Configuration["Store:History:Key"] is { Length: > 0 } historyKey
    ? Convert.FromBase64String(historyKey)
    : builder.Environment.IsDevelopment()
        ? System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)
        : throw new InvalidOperationException("Store:History:Key is missing (Base64, 32 bytes).");
var throttle = new LoginThrottle(store.Security, TimeProvider.System); // failed logins, counted in the database
builder.Services.AddScoped<IAuthentication>(sp => new LocalAuthentication(store.Repositories,
    sp.GetRequiredService<ActorSource>(), id => WdcStore.Domain.Users.HistoryKeys.Derive(historyMaster, id), throttle));

// The keys that protect the browser's session storage, in the database: every instance reads what another wrote.
builder.Services.AddDataProtection().SetApplicationName("wdc-store")
    .AddKeyManagementOptions(o => o.XmlRepository = new StoreKeyRing(store.Security));
builder.Services.AddCubeViews(ViewCatalog.Register);
builder.AddStoreOperations(store, CubeBlazorMetrics.MeterName);

var app = builder.Build();

if (await store.EnsureCreated())
{
    app.Logger.LogInformation("WdcStore schema and demo data created ({Provider}).", store.Provider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

app.MapStoreHealth();
// The UI culture of each request from Accept-Language, the one that opens the circuit included: the circuit keeps it,
// and the views write in its language. Only the UI culture: numbers and dates are written by the catalog.
// A language in another region (pt-PT) is accepted by its neutral parent (pt), and the catalog picks pt-BR for it.
app.UseRequestLocalization(options =>
{
    options.DefaultRequestCulture = new(CultureInfo.InvariantCulture, new CultureInfo(Languages.Default));
    options.SupportedCultures = [CultureInfo.InvariantCulture];
    options.SupportedUICultures = [.. Languages.All.SelectMany(l => new[] { l, l.Split('-')[0] }).Distinct().Select(l => new CultureInfo(l))];
});
app.UseAntiforgery();
app.MapStaticAssets();

app.MapProductImages();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(WdcStore.Blazor.Local.Pages.Shell).Assembly); // the page lives with the local hosts' own

await app.RunAsync();
await store.DisposeAsync();

/// <summary>Entry point, visible to integration tests.</summary>
public partial class Program;
