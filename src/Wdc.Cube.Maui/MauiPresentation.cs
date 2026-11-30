using Microsoft.Maui.Dispatching;

namespace Wdc.Cube.Maui;

/// <summary>Bridges a Cube application to .NET MAUI.</summary>
public static class MauiPresentation
{
    /// <summary>
    /// The presentation dispatcher on MAUI's UI thread (the application's or the window's <see cref="IDispatcher"/>):
    /// presenters, flushes and views share one thread, and <c>await</c> comes back to it through MAUI's
    /// synchronization context.
    /// </summary>
    public static PresentationDispatcher CreateDispatcher(IDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        return PresentationDispatcher.FromHost(action => dispatcher.Dispatch(action), () => !dispatcher.IsDispatchRequired);
    }
}
