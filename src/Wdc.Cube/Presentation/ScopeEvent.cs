namespace Wdc.Cube;

/// <summary>
/// An action of a scope that a remote view fires by its code: what the presenter bound with
/// <c>Action(code, ...)</c>, and the values it reads from the form.
/// </summary>
public sealed class ScopeEvent
{
    private readonly Func<FormData, Task> _run;

    internal ScopeEvent(int code, IReadOnlyList<FormParam> parameters, Func<FormData, Task> run)
    {
        Code = code;
        Parameters = parameters;
        _run = run;
    }

    /// <summary>The code the view fires the action by.</summary>
    public int Code { get; }

    /// <summary>The values the action reads from the form, in the order of its arguments.</summary>
    public IReadOnlyList<FormParam> Parameters { get; }

    internal Task Run(FormData form) => _run(form);
}
