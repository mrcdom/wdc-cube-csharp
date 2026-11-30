namespace Wdc.Cube.Maui;

/// <summary>
/// The state of a <see cref="ScopeComponent{TScope}"/>: its binding to the scope it draws. MauiReactor builds a new
/// component object at each render of the parent and hands it this state, so the binding lives here and always reaches
/// the object on screen.
/// </summary>
/// <remarks>
/// The binding follows the scope the component draws now, not the one it was mounted with: MauiReactor reuses a
/// component when its slot receives another scope, and a <c>CollectionView</c> recycles its cells across rows. The
/// view's own state (<see cref="ScopeComponent{TScope, TLocal}.Local"/>) belongs to the scope drawn: another scope
/// starts it anew.
/// </remarks>
public sealed class ScopeComponentState : IScopeView
{
    private Scope? _scope;
    private IDisposable? _binding;
    private Action? _redraw;

    /// <summary>The view's own state, for the scope drawn now; <see langword="null"/> until the view asks for it.</summary>
    internal object? Local { get; set; }

    /// <summary>Binds to <paramref name="scope"/>, unless already bound to it, and redraws through <paramref name="redraw"/>.</summary>
    internal void Follow(Scope scope, Action redraw)
    {
        _redraw = redraw;
        if (ReferenceEquals(scope, _scope))
        {
            return;
        }

        Release();
        _scope = scope;
        _redraw = redraw;
        _binding = scope.Attach(this);
    }

    internal void Release()
    {
        _binding?.Dispose();
        _binding = null;
        _scope = null;
        _redraw = null;
        Local = null;
    }

    void IScopeView.Invalidate(Scope scope)
    {
        if (!ReferenceEquals(scope, _scope) || _redraw is not { } redraw)
        {
            return;
        }

        // MauiReactor renders the component on the UI dispatcher; a post queued after the request runs after the
        // render, so the scope becomes clean only once the screen shows it.
        redraw();
        var dispatcher = scope.Manager?.Dispatcher;
        if (dispatcher is null)
        {
            scope.MarkRendered();
            return;
        }

        dispatcher.Post(() =>
        {
            if (ReferenceEquals(scope, _scope))
            {
                scope.MarkRendered();
            }
        });
    }
}
