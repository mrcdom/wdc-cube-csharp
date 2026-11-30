namespace Wdc.Cube;

/// <summary>
/// Guards an action, as <c>Action(...)</c> does, and also binds it to an event code of a scope, with the arguments it
/// reads from the form of a remote view.
/// </summary>
internal static class CodedActions
{
    public static Func<Task> Bind(IActionHost host, Scope target, int code, Func<Task> action, string? name)
    {
        var guarded = ActionGuard.Wrap(host, action, name);
        target.AddEvent(new ScopeEvent(code, [], _ => guarded()));
        return guarded;
    }

    public static Func<T, Task> Bind<T>(IActionHost host, Scope target, int code, FormParam<T> param,
        Func<T, Task> action, string? name)
    {
        Func<T, Task> guarded = arg => ActionGuard.Wrap(host, () => action(arg), name)();
        target.AddEvent(new ScopeEvent(code, [param], form => guarded(param.Read(form))));
        return guarded;
    }

    public static Func<T1, T2, Task> Bind<T1, T2>(IActionHost host, Scope target, int code, FormParam<T1> first,
        FormParam<T2> second, Func<T1, T2, Task> action, string? name)
    {
        Func<T1, T2, Task> guarded = (a, b) => ActionGuard.Wrap(host, () => action(a, b), name)();
        target.AddEvent(new ScopeEvent(code, [first, second], form => guarded(first.Read(form), second.Read(form))));
        return guarded;
    }

    public static Func<T1, T2, T3, Task> Bind<T1, T2, T3>(IActionHost host, Scope target, int code,
        FormParam<T1> first, FormParam<T2> second, FormParam<T3> third, Func<T1, T2, T3, Task> action, string? name)
    {
        Func<T1, T2, T3, Task> guarded = (a, b, c) => ActionGuard.Wrap(host, () => action(a, b, c), name)();
        target.AddEvent(new ScopeEvent(code, [first, second, third],
            form => guarded(first.Read(form), second.Read(form), third.Read(form))));
        return guarded;
    }

    /// <summary>A mirror (not guarded: see <c>Mirror</c>) bound to an event code.</summary>
    public static Func<T, Task> Mirror<T>(Scope target, int code, FormParam<T> param, Func<T, Task> mirror)
    {
        target.AddEvent(new ScopeEvent(code, [param], form => mirror(param.Read(form))));
        return mirror;
    }

    public static Func<Task> Sync(System.Action action) => () =>
    {
        action();
        return Task.CompletedTask;
    };

    public static Func<T, Task> Sync<T>(Action<T> action) => arg =>
    {
        action(arg);
        return Task.CompletedTask;
    };
}
