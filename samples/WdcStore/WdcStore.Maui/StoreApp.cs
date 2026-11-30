using System.Reflection;
using Wdc.Cube;
using Wdc.Cube.Maui;
using WdcStore.Client;
using WdcStore.Presentation.Modules;

namespace WdcStore.Maui;

/// <summary>
/// The application on the device: the same presenter as the web and the desktop, with the repositories and the login
/// through the WdcStore server, MAUI's dispatcher, an in-memory history and the session in the device's secure
/// storage. Built once, when MAUI's application exists.
/// </summary>
public static class StoreApp
{
    private static RootPresenter? s_presenter;

    /// <summary>Where the WdcStore server is (the <c>StoreServer</c> build property).</summary>
    public static Uri ServerAddress { get; } = new(typeof(StoreApp).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .First(a => a.Key == "StoreServer").Value!);

    /// <summary>The in-memory history: Back on Android walks it.</summary>
    public static MemoryHistoryManager History { get; } = new();

    /// <summary>The application presenter, built and started on first use.</summary>
    public static RootPresenter Presenter
    {
        get
        {
            if (s_presenter is null)
            {
                var http = new HttpClient { BaseAddress = ServerAddress, Timeout = TimeSpan.FromSeconds(30) };
                var client = new StoreClient(http);
                var dispatcher = MauiPresentation.CreateDispatcher(Microsoft.Maui.Controls.Application.Current!.Dispatcher);
                s_presenter = new RootPresenter(History, client.Repositories, new SecureSessionStore(),
                    dispatcher: dispatcher, logger: new DeviceLog("WdcStore"), authentication: client.Authentication);
                _ = s_presenter.Start();
            }

            return s_presenter;
        }
    }

    /// <summary>The address of a product picture on the server (the scopes carry it relative, as the web uses it).</summary>
    public static Uri ImageAddress(string relative) => new(ServerAddress, relative);
}
