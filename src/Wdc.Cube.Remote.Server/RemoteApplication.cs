namespace Wdc.Cube.Remote.Server;

/// <summary>
/// The application of a session, as the host needs it: the application, its root scope (what the browser tab shows)
/// and how it starts.
/// </summary>
public sealed class RemoteApplication
{
    private RemoteApplication(CubeApplication application, Scope content, Func<Task> start)
    {
        Application = application;
        Content = content;
        Start = start;
    }

    /// <summary>The application the session runs.</summary>
    public CubeApplication Application { get; }

    /// <summary>The application's root scope.</summary>
    public Scope Content { get; }

    /// <summary>Starts the application from the address of its history (<c>app.Start()</c>).</summary>
    public Func<Task> Start { get; }

    /// <summary>
    /// Whether the session outlives its socket, asked when the socket closes: without it, the application is released
    /// at once; with it, the application waits for the client to come back until the session expires (a signed-in
    /// user's).
    /// </summary>
    public Func<bool> KeepsSessionWithoutConnection { get; set; } = static () => false;

    /// <summary>The application <paramref name="application"/>, started by <paramref name="start"/>.</summary>
    public static RemoteApplication Of<TScope>(ApplicationPresenter<TScope> application, Func<Task> start)
        where TScope : Scope
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(start);
        return new RemoteApplication(application, application.Scope, start);
    }
}
