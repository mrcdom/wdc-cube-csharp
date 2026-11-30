using Microsoft.Extensions.Logging;
using Wdc.Cube;
using WdcStore.Domain;
using WdcStore.I18n;
using WdcStore.Presentation.Infra;
using WdcStore.Presentation.Modules.Home;
using WdcStore.Presentation.Modules.Home.Admin;
using WdcStore.Presentation.Modules.Home.Admin.Amend;
using WdcStore.Presentation.Modules.Home.Cart;
using WdcStore.Presentation.Modules.Home.ProductDetail;
using WdcStore.Presentation.Modules.Home.Receipt;
using WdcStore.Presentation.Modules.Login;
using WdcStore.Scopes;
using WdcStore.Scopes.Home;
using WdcStore.Scopes.Home.Admin;
using WdcStore.Scopes.Home.Admin.Amend;
using WdcStore.Scopes.Home.Cart;
using WdcStore.Scopes.Home.ProductDetail;
using WdcStore.Scopes.Home.Receipt;
using WdcStore.Scopes.Login;
using Home = WdcStore.Presentation.Modules.Home;

namespace WdcStore.Presentation.Modules;

/// <summary>
/// The application presenter: the page frame (body and error toast), the session (who is logged in) and the
/// repositories. Going to the application itself means going home.
/// </summary>
public sealed class RootPresenter : ApplicationPresenter<RootScope>
{
    /// <summary>
    /// The places of the application, each declared by its keys (whose class tree is the place tree). The folder tree
    /// mirrors it.
    /// </summary>
    public static IReadOnlyList<Place> AllPlaces { get; } =
        [LoginKeys.Place, HomeKeys.Place, ProductKeys.Place, CartKeys.Place, ReceiptKeys.Place, AdminKeys.Place, AmendKeys.Place];

    /// <summary>How long the error toast stays.</summary>
    public static readonly TimeSpan ErrorToastDuration = TimeSpan.FromSeconds(4);

    private ITimer? _errorTimer;

    public RootPresenter(HistoryManager history, StoreRepositories repositories, ISessionStore session,
        PresentationDispatcher? dispatcher = null, TimeProvider? timeProvider = null, ILogger? logger = null,
        IAuthentication? authentication = null)
        : base(new RootScope(), history, AllPlaces, logger, dispatcher, timeProvider)
    {
        ArgumentNullException.ThrowIfNull(repositories);
        ArgumentNullException.ThrowIfNull(session);
        Repositories = repositories;
        Session = session;
        // The host's: it knows whether the session is local (and says who acts to the protected repositories) or remote.
        Authentication = authentication ?? throw new ArgumentNullException(nameof(authentication));
    }

    public StoreRepositories Repositories { get; }

    /// <summary>Opens and closes the session: in this process, or through the server.</summary>
    public IAuthentication Authentication { get; }

    public ISessionStore Session { get; }

    /// <summary>Who is logged in, or <see langword="null"/>.</summary>
    public Subject? Subject { get; private set; }

    /// <summary>Starts from the address; an empty address (or the application itself) goes home.</summary>
    public Task Start() => InvokeAsync(async () =>
    {
        // The session first: with it comes the key that opens a sealed address (F5 on one).
        Subject = await ResumeSession();
        InstallCodec(Subject);
        await KickStart(HomeKeys.Place);
        if (!HasNavigated)
        {
            await new HomeKeys(this).Flip();
        }
    });

    public override async Task<bool> ApplyParameters(FlipIntent intent, bool initialization, bool last)
    {
        if (initialization)
        {
            Scope.OnDismissError = Action(1, OnDismissError);

        }

        if (last)
        {
            if (!initialization)
            {
                await FlipToIntent(intent.Redirect(HomeKeys.Place)); // the application itself means home
                return false;
            }

            Scope.Body = null;
            return true;
        }

        new RootKeys(this, intent).ParentSlot = body => Scope.Body = body;
        return true;
    }

    public async Task SignIn(Subject subject)
    {
        ArgumentNullException.ThrowIfNull(subject);
        Subject = subject;
        InstallCodec(subject);
        await Session.Set(SubjectSession.Key, SubjectSession.Write(subject));
    }

    public async Task SignOut()
    {
        var leaving = Subject;
        Subject = null;
        InstallCodec(null);
        await Session.Remove(SubjectSession.Key);
        if (leaving is not null)
        {
            try
            {
                await Authentication.Logout(leaving);
            }
            catch (Exception caught) when (caught is HttpRequestException or TimeoutException)
            {
                Logger.LogWarning(caught, "Logging out on the server failed; the session is closed here.");
            }
        }
    }

    /// <summary>
    /// Seals the addresses with the user's key, or stops sealing. Where the codec cannot run
    /// (WebAssembly has no AES), the addresses stay plain.
    /// </summary>
    private void InstallCodec(Subject? subject)
    {
        if (subject?.HistoryKey is not { } key)
        {
            History.Codec = null;
            return;
        }

        try
        {
            History.Codec = new Wdc.Cube.Codec.AesHistoryCodec(Wdc.Cube.Codec.Base64Url.Decode(key));
        }
        catch (PlatformNotSupportedException)
        {
            History.Codec = null;
        }
    }

    private async Task<Subject?> ResumeSession()
    {
        if (SubjectSession.Read(await Session.Get(SubjectSession.Key)) is not { } stored)
        {
            return null;
        }

        Subject? resumed;
        try
        {
            resumed = await Authentication.Resume(stored);
        }
        catch (Exception caught) when (caught is HttpRequestException or TimeoutException)
        {
            Logger.LogWarning(caught, "Taking the session back failed; starting logged out.");
            resumed = null;
        }

        if (resumed is null)
        {
            await Session.Remove(SubjectSession.Key);
        }
        else if (resumed != stored)
        {
            await Session.Set(SubjectSession.Key, SubjectSession.Write(resumed)); // a renewed credential
        }

        return resumed;
    }

    /// <summary>Shows <paramref name="message"/> in the error toast for a few seconds.</summary>
    public void ShowError(Message message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Post(() => ShowError(message));
            return;
        }

        Scope.ErrorMessage = message;
        _errorTimer?.Dispose();
        _errorTimer = Time.CreateTimer(_ => Dispatcher.Post(() =>
        {
            if (Equals(Scope.ErrorMessage, message))
            {
                Scope.ErrorMessage = null;
            }
        }), null, ErrorToastDuration, Timeout.InfiniteTimeSpan);
    }

    public static Message GenericError => Texts.ErrorUnexpected();

    /// <summary>
    /// Errors nobody handled: the detail goes to the log, the user reads a message meant for them. Refusals the
    /// application knows (a link to a product or receipt that is not there) say so; anything else is generic.
    /// </summary>
    public override void Unexpected(string message, Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        base.Unexpected(message, error);
        ShowError(error switch
        {
            ProductNotFoundException => Home.HomePresenter.ProductNotFound,
            PurchaseNotFoundException => Home.HomePresenter.ReceiptNotFound,
            _ => GenericError,
        });
    }

    public override void Release()
    {
        _errorTimer?.Dispose();
        base.Release();
    }

    private void OnDismissError() => Scope.ErrorMessage = null;
}
