namespace Wdc.Cube.Remote;

/// <summary>An event a wire declares: its code, the action of the scope that sends it, and the values of its form.</summary>
public sealed class WireEvent
{
    /// <summary>Declares the event <paramref name="code"/>, sent by the action <paramref name="action"/> with <paramref name="parameters"/>.</summary>
    public WireEvent(int code, string action, params FormParam[] parameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(parameters);
        Code = code;
        Action = action;
        Parameters = parameters;
    }

    /// <summary>The event's code on the wire.</summary>
    public int Code { get; }

    /// <summary>The name of the action's property in the scope.</summary>
    public string Action { get; }

    /// <summary>The values of the form, in the order of the action's parameters.</summary>
    public IReadOnlyList<FormParam> Parameters { get; }
}
