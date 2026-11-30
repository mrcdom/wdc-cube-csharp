namespace Wdc.Cube.Remote.Server;

/// <summary>A new session was refused: there are as many as <see cref="RemoteOptions.MaxSessions"/> allows.</summary>
internal sealed class RemoteSessionLimitException : Exception
{
    public RemoteSessionLimitException()
        : base("There are as many remote sessions as allowed.")
    {
    }
}
