using Wdc.Rest.Client;
using WdcStore.Domain;
using WdcStore.Presentation.Infra;

namespace WdcStore.Client;

/// <summary>
/// The WdcStore repositories, transactions and login over HTTP. The presentation receives the same
/// <see cref="StoreRepositories"/> and <see cref="IAuthentication"/> it gets locally.
/// </summary>
public sealed class StoreClient
{
    private readonly Credentials _credentials;

    /// <param name="http">With <see cref="HttpClient.BaseAddress"/> set to the WdcStore server.</param>
    public StoreClient(HttpClient http)
    {
        ArgumentNullException.ThrowIfNull(http);
        _credentials = new Credentials();
        var options = new RestClientOptions
        {
            AccessToken = _ => ValueTask.FromResult(_credentials.AccessToken),
            RefreshAccess = ct => new ValueTask<bool>(Authentication!.RefreshAccess(ct)), // set just below
        };
        Rest = new RestClient(http, options);
        Authentication = new RemoteAuthentication(http, Rest, _credentials);
        Repositories = new StoreRepositories(
            new RemoteUserRepository(Rest),
            new RemoteProductRepository(Rest),
            new RemotePurchaseRepository(Rest),
            new RemotePurchaseItemRepository(Rest),
            new RemotePurchaseAmendmentRepository(Rest),
            new RemotePurchaseAmendmentLineRepository(Rest),
            new RemoteTransactionService(Rest));
    }

    public RestClient Rest { get; }

    public StoreRepositories Repositories { get; }

    public RemoteAuthentication Authentication { get; }

    internal sealed class Credentials
    {
        public string? AccessToken { get; set; }

        public string? RefreshToken { get; set; }
    }
}
