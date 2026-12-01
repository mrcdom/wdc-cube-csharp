namespace Wdc.Cube.Remote.Server;

/// <summary>What a new session gives the application it makes: its history, its dispatcher, the services.</summary>
public sealed class RemoteSessionContext
{
    internal RemoteSessionContext(HistoryManager history, PresentationDispatcher dispatcher, IServiceProvider services, TimeProvider time)
    {
        History = history;
        Dispatcher = dispatcher;
        Services = services;
        Time = time;
    }

    /// <summary>The address the client shows, signed by the host.</summary>
    public HistoryManager History { get; }

    /// <summary>The session's own dispatcher: give it to the application.</summary>
    public PresentationDispatcher Dispatcher { get; }

    /// <summary>The application's services (the root provider).</summary>
    public IServiceProvider Services { get; }

    /// <summary>The clock of the session's timeouts.</summary>
    public TimeProvider Time { get; }
}
