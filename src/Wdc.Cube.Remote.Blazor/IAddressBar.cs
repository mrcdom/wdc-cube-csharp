namespace Wdc.Cube.Remote.Blazor;

/// <summary>Where the client shows the address the host sends (the page's hash), and hears the user move (Back, Forward).</summary>
internal interface IAddressBar
{
    /// <summary>The address shown now, without the <c>#</c>.</summary>
    string Current { get; }

    void Show(string address);

    /// <summary>The user moved to another address.</summary>
    event Action<string>? Moved;
}
