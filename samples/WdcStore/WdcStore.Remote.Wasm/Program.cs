using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using Wdc.Cube.Blazor;
using Wdc.Cube.Remote.Blazor;
using WdcStore.Blazor.Views;
using WdcStore.I18n;
using WdcStore.Scopes.Wire;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Only the screens: the presenters run on the host that served this page, and their scopes come over its socket.
builder.RootComponents.Add<CubeRemote>("#app");
builder.Services.AddCubeViews(ViewCatalog.Register);
builder.Services.AddCubeRemoteClient(StoreWires.Catalog);

var host = builder.Build();

// index.html is static: the document takes the language the texts are written in.
try
{
    await host.Services.GetRequiredService<IJSRuntime>()
        .InvokeVoidAsync("document.documentElement.setAttribute", "lang", Messages.Current.Language);
}
catch (JSException)
{
    // The page keeps the language of index.html.
}

await host.RunAsync();
