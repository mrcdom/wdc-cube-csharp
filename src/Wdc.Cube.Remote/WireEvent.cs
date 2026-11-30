namespace Wdc.Cube.Remote;

/// <summary>An event a wire declares: its code, the action of the scope that sends it, and the values of its form.</summary>
public sealed class WireEvent
{
    public WireEvent(int code, string action, params FormParam[] parameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(parameters);
        Code = code;
        Action = action;
        Parameters = parameters;
    }

    public int Code { get; }

    /// <summary>The name of the action's property in the scope.</summary>
    public string Action { get; }

    public IReadOnlyList<FormParam> Parameters { get; }
}
