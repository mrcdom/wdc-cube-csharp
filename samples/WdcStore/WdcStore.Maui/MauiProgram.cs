using MauiReactor;
using Microsoft.Maui.LifecycleEvents;

namespace WdcStore.Maui;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        // A view that fails to draw leaves the screen as it was: say why in the device's log.
        builder.UseMauiReactorApp<MainPage>(unhandledExceptionAction: e => Console.Error.WriteLine($"WdcStore: a view failed to draw: {e.ExceptionObject}"));
        builder.ConfigureLifecycleEvents(events =>
        {
#if ANDROID
            // The system's Back walks the application's history; with nothing behind, Android does what it does.
            events.AddAndroid(android => android.OnBackPressed(_ => StoreApp.History.GoBack()));
#endif
        });
        return builder.Build();
    }
}
