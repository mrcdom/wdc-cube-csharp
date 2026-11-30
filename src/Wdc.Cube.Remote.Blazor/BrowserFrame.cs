using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Wdc.Cube.Blazor;

namespace Wdc.Cube.Remote.Blazor;

/// <summary>
/// The browser tab of a remote client: the application's root scope, the alert of the host or of the client, and a
/// notice while the socket is opened again.
/// </summary>
internal sealed class BrowserFrame : ScopeView<BrowserScope>
{
    private RemoteClient? _client;

    [Parameter]
    [EditorRequired]
    public RemoteClient Client { get; set; } = null!;

    [Parameter]
    [EditorRequired]
    public RemoteClientOptions Options { get; set; } = null!;

    protected override void OnParametersSet()
    {
        if (!ReferenceEquals(_client, Client))
        {
            if (_client is not null)
            {
                _client.StateChanged -= OnStateChanged;
            }

            _client = Client;
            _client.StateChanged += OnStateChanged;
        }

        base.OnParametersSet();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<ViewSlot>(0);
        builder.AddComponentParameter(1, nameof(ViewSlot.Scope), Scope.Content);
        builder.CloseComponent();

        if (Client.State == RemoteClientState.Reconnecting)
        {
            builder.OpenElement(2, "div");
            builder.AddAttribute(3, "class", "cube-remote-status");
            builder.AddAttribute(4, "role", "status");
            builder.AddContent(5, Options.ReconnectingText);
            builder.CloseElement();
        }

        if (Scope.AlertMessage is { } alert)
        {
            builder.OpenElement(6, "div");
            builder.AddAttribute(7, "class", "cube-remote-alert");
            builder.AddAttribute(8, "role", "alertdialog");
            builder.OpenElement(9, "p");
            builder.AddContent(10, string.Join(' ', alert.Args));
            builder.CloseElement();
            builder.OpenElement(11, "button");
            builder.AddAttribute(12, "type", "button");
            builder.AddAttribute(13, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Scope.OnAlertOk()));
            builder.AddContent(14, Options.AlertOkText);
            builder.CloseElement();
            builder.CloseElement();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (_client is not null)
        {
            _client.StateChanged -= OnStateChanged;
        }

        base.Dispose(disposing);
    }

    private void OnStateChanged() => _ = InvokeAsync(StateHasChanged);
}
