using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;

namespace Wdc.Cube.Remote.Blazor;

/// <summary>
/// The address of a remote client in the page's hash (<c>…/#home/cart?sign=…</c>), so that Back and Forward walk the
/// host's states and a reload starts where it was. The host's addresses go into the tab's history from JavaScript,
/// which tells no one; a change Blazor reports is the user moving.
/// </summary>
internal sealed class NavigationAddressBar : IAddressBar, IDisposable
{
    private readonly NavigationManager _navigation;
    private readonly IJSObjectReference _module;
    private string _shown;

    public NavigationAddressBar(NavigationManager navigation, IJSObjectReference module)
    {
        _navigation = navigation;
        _module = module;
        _shown = Hash(navigation.Uri);
        _navigation.LocationChanged += OnLocationChanged;
    }

    public event Action<string>? Moved;

    public string Current => _shown;

    public void Show(string address)
    {
        _shown = address;
        _ = Push(address);
    }

    public void Dispose() => _navigation.LocationChanged -= OnLocationChanged;

    private async Task Push(string address)
    {
        try
        {
            await _module.InvokeVoidAsync("showAddress", address);
        }
        catch (JSException)
        {
            // the address bar keeps the older address; the next one fixes it
        }
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        var address = Hash(e.Location);
        if (!string.Equals(address, _shown, StringComparison.Ordinal))
        {
            _shown = address;
            Moved?.Invoke(address);
        }
    }

    private static string Hash(string uri)
    {
        var hash = uri.IndexOf('#', StringComparison.Ordinal);
        return hash < 0 ? string.Empty : Uri.UnescapeDataString(uri[(hash + 1)..]);
    }
}
