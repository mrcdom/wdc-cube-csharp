namespace Wdc.Cube.Remote.Server;

/// <summary>
/// The address a remote client shows. It goes out signed (<c>…?sign=…</c> or <c>…&amp;sign=…</c>), and an address that
/// comes back is followed only with the host's signature: a client cannot open a state the host did not give it.
/// </summary>
internal sealed class RemoteHistoryManager(RemoteSigner signer) : HistoryManager
{
    private const string SignParameter = "sign=";

    private string _current = string.Empty;

    public override string Location => _current;

    /// <summary>Whether the address changed since it last went to the client.</summary>
    public bool AddressChanged { get; private set; }

    /// <summary>The current address, signed, as the client gets it.</summary>
    public string SignedAddress =>
        $"{_current}{(_current.Contains('?', StringComparison.Ordinal) ? '&' : '?')}{SignParameter}{signer.Sign(_current)}";

    public override void Update(CubeApplication app, Place place)
    {
        ArgumentNullException.ThrowIfNull(app);
        var plain = app.NewFlipIntent(place).ToString();
        if (!string.Equals(plain, _current, StringComparison.Ordinal))
        {
            _current = plain;
            AddressChanged = true;
        }
    }

    /// <summary>The address went to the client.</summary>
    public void Sent() => AddressChanged = false;

    /// <summary>The client needs the address again (it showed another one).</summary>
    public void Resend() => AddressChanged = true;

    /// <summary>
    /// The plain address of what the client sent, when the host signed it; <see langword="null"/> otherwise. A leading
    /// <c>#</c> or <c>/</c> is not part of it.
    /// </summary>
    public string? Read(string? sent)
    {
        var address = (sent ?? string.Empty).TrimStart('#', '/');
        var question = address.IndexOf('?', StringComparison.Ordinal);
        if (question < 0)
        {
            return null;
        }

        string? signature = null;
        var rest = new List<string>();
        foreach (var parameter in address[(question + 1)..].Split('&'))
        {
            if (parameter.StartsWith(SignParameter, StringComparison.Ordinal))
            {
                signature = parameter[SignParameter.Length..];
            }
            else
            {
                rest.Add(parameter);
            }
        }

        var plain = rest.Count == 0 ? address[..question] : $"{address[..question]}?{string.Join('&', rest)}";
        return signature is not null && signer.Verify(plain, Uri.UnescapeDataString(signature)) ? plain : null;
    }

    /// <summary>Takes <paramref name="address"/> as the current one, before the application flips there.</summary>
    public void Accept(string address) => _current = address;
}
