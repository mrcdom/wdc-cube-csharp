using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;
using Wdc.Cube.Blazor;

namespace Wdc.Cube.Remote.Blazor;

/// <summary>
/// The page of a remote client: connects to the host with the session id it planted, and draws the scopes of the
/// session's application with the views registered for them (<c>AddCubeViews</c>). Use it as the root component.
/// </summary>
public sealed class CubeRemote : IComponent, IAsyncDisposable
{
    private RenderHandle _renderHandle;
    private RemoteClient? _client;
    private NavigationAddressBar? _address;
    private IJSObjectReference? _module;
    private bool _noSession;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    [Inject]
    private RemoteClientOptions Options { get; set; } = null!;

    [Inject]
    private RemoteClientWires Wires { get; set; } = null!;

    /// <summary>
    /// The browser's module, with the build in its address: a browser that kept an older one in its cache gets the new one.
    /// </summary>
    internal static string ModulePath { get; } =
        $"./_content/Wdc.Cube.Remote.Blazor/cube-remote.js?v={typeof(CubeRemote).Assembly.ManifestModule.ModuleVersionId:N}";

    /// <inheritdoc/>
    public void Attach(RenderHandle renderHandle) => _renderHandle = renderHandle;

    /// <inheritdoc/>
    public async Task SetParametersAsync(ParameterView parameters)
    {
        parameters.SetParameterProperties(this);
        if (_client is not null || _noSession)
        {
            Render();
            return;
        }

        string? sessionId;
        try
        {
            _module = await JS.InvokeAsync<IJSObjectReference>("import", ModulePath);
            sessionId = await _module.InvokeAsync<string?>("sessionId");
        }
        catch (JSException)
        {
            sessionId = null; // no module, no storage: the page cannot hold a session
        }

        if (_module is null || string.IsNullOrEmpty(sessionId))
        {
            _noSession = true;
            Render();
            return;
        }

        var module = _module;
        _address = new NavigationAddressBar(Navigation, module);
        _client = new RemoteClient(new RemoteClientSettings(
            Endpoint(sessionId),
            Wires.Catalog,
            BlazorPresentation.CreateDispatcher(_renderHandle.Dispatcher),
            new WebCryptoCipher(module, sessionId),
            _address,
            () => new WebSocketRemoteSocket(),
            Reload: () => _ = Call(module, "reload"),
            InvalidSession: () => _ = Forget(module))
        {
            KeepAliveInterval = Options.KeepAliveInterval,
            OutdatedMessage = Options.OutdatedMessage,
            InsecureMessage = Options.InsecureMessage,
        });
        await _client.Start();
        Render();
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_client is not null)
        {
            await _client.DisposeAsync();
        }

        _address?.Dispose();
        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
            }
        }
    }

    private static async Task Forget(IJSObjectReference module)
    {
        await Call(module, "forgetSession");
        await Call(module, "reload");
    }

    private static async Task Call(IJSObjectReference module, string function)
    {
        try
        {
            await module.InvokeVoidAsync(function);
        }
        catch (JSException)
        {
            // the page is going away, or cannot: nothing more to do from here
        }
    }

    private Uri Endpoint(string sessionId)
    {
        var page = new Uri(Navigation.BaseUri);
        var socket = new UriBuilder(page) { Scheme = page.Scheme == Uri.UriSchemeHttps ? "wss" : "ws", Fragment = string.Empty, Query = string.Empty };
        socket.Path = Options.Endpoint.TrimEnd('/') + "/" + Uri.EscapeDataString(sessionId);
        return socket.Uri;
    }

    private void Render() => _renderHandle.Render(builder =>
    {
        if (_client is { } client)
        {
            builder.OpenComponent<BrowserFrame>(0);
            builder.AddComponentParameter(1, nameof(BrowserFrame.Scope), client.Browser);
            builder.AddComponentParameter(2, nameof(BrowserFrame.Client), client);
            builder.AddComponentParameter(3, nameof(BrowserFrame.Options), Options);
            builder.CloseComponent();
        }
        else if (_noSession)
        {
            RenderNoSession(builder);
        }
    });

    private void RenderNoSession(RenderTreeBuilder builder)
    {
        builder.OpenElement(4, "div");
        builder.AddAttribute(5, "class", "cube-remote-alert");
        builder.AddAttribute(6, "role", "alert");
        builder.AddContent(7, Options.NoSessionMessage);
        builder.CloseElement();
    }
}
