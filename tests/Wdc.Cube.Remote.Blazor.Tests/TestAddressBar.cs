namespace Wdc.Cube.Remote.Blazor.Tests;

/// <summary>An address bar of the test: what the client shows is kept, and the test moves as a user would.</summary>
internal sealed class TestAddressBar(string current = "") : IAddressBar
{
    public string Current { get; private set; } = current;

    public List<string> Shown { get; } = [];

    public event Action<string>? Moved;

    public void Show(string address)
    {
        Current = address;
        Shown.Add(address);
    }

    /// <summary>The user goes Back (or Forward) to <paramref name="address"/>.</summary>
    public void Move(string address)
    {
        Current = address;
        Moved?.Invoke(address);
    }
}
