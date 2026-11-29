using Avalonia;

namespace WdcStore.Avalonia;

internal static class Program
{
    /// <summary>
    /// Starts the desktop app. The server is <c>--server http://host:port</c>, or <c>WDC_STORE_SERVER</c>, or
    /// <c>http://localhost:5200</c> (the WdcStore.Server profile).
    /// </summary>
    [STAThread]
    public static int Main(string[] args)
    {
        var index = Array.IndexOf(args, "--server");
        App.ServerAddress = new Uri(index >= 0 && index + 1 < args.Length
            ? args[index + 1]
            : Environment.GetEnvironmentVariable("WDC_STORE_SERVER") ?? "http://localhost:5200");
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace(); // the system font, as the web app's system-ui
}
