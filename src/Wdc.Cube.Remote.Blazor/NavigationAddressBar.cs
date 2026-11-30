using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Wdc.Cube.Remote.Blazor;

/// <summary>
/// The address of a remote client in the page's hash (<c>…/#home/cart?sign=…</c>), so that Back and Forward walk the
/// host's states and a reload starts where it was.
/// </summary>
internal sealed class NavigationAddressBar : IAddressBar, IDisposable
{
    private readonly NavigationManager _navigation;
    private readonly List<string> _pending = [];

    public NavigationAddressBar(NavigationManager navigation)
    {
        _navigation = navigation;
        _navigation.LocationChanged += OnLocationChanged;
    }

    public event Action<string>? Moved;

    public string Current => Hash(_navigation.Uri);

    public void Show(string address)
    {
        if (string.Equals(address, Current, StringComparison.Ordinal))
        {
            return;
        }

        _pending.Add(address);
        var uri = _navigation.Uri;
        var hash = uri.IndexOf('#', StringComparison.Ordinal);
        _navigation.NavigateTo($"{(hash < 0 ? uri : uri[..hash])}#{address}");
    }

    public void Dispose() => _navigation.LocationChanged -= OnLocationChanged;

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        var address = Hash(e.Location);
        var index = _pending.IndexOf(address);
        if (index >= 0)
        {
            _pending.RemoveRange(0, index + 1); // the browser shows what the host sent: nothing moved
            return;
        }

        _pending.Clear();
        Moved?.Invoke(address);
    }

    private static string Hash(string uri)
    {
        var hash = uri.IndexOf('#', StringComparison.Ordinal);
        return hash < 0 ? string.Empty : Uri.UnescapeDataString(uri[(hash + 1)..]);
    }
}
