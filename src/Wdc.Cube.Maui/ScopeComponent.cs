using MauiReactor;

namespace Wdc.Cube.Maui;

/// <summary>
/// Base of a MauiReactor component that draws a scope. It binds itself as the scope's <see cref="IScopeView"/> while on
/// screen, redraws when the scope changes (once per update window, all changes at once) and confirms each render with
/// <see cref="Scope.MarkRendered"/>.
/// </summary>
/// <remarks>
/// <para>
/// Write <see cref="Draw"/> as a function of <see cref="Scope"/>: read its properties, call its actions from event
/// handlers (<c>OnClicked(() => _ = Scope.OnBuy())</c>), and draw the child scopes with <see cref="Slot"/> and
/// <see cref="Item"/>. Keep no state in fields: MauiReactor builds a new component object at each render of the
/// parent, and the same component may draw another scope later (a slot that receives another scope, a recycled cell).
/// What only the view knows (the text being typed, a tab chosen) goes in
/// <see cref="ScopeComponent{TScope, TLocal}.Local"/>.
/// </para>
/// <para>
/// A list of child scopes is a <see cref="ScopeList{T}"/> created with its property name
/// (<c>new ScopeList&lt;LineScope&gt;(this, nameof(Lines))</c>): its <c>CollectionChanged</c> is what makes a
/// <c>CollectionView</c> see rows added or removed.
/// </para>
/// </remarks>
public abstract class ScopeComponent<TScope> : Component<ScopeComponentState>
    where TScope : Scope
{
    /// <summary>The scope drawn. Set by the <see cref="ScopeViewCatalog"/> that creates the component.</summary>
    public TScope Scope { get; internal set; } = null!;

    internal ScopeViewCatalog? Catalog { get; set; }

    /// <summary>Draws <see cref="Scope"/>.</summary>
    protected abstract VisualNode Draw();

    /// <summary>Binds to the scope (again, if it changed) and draws it.</summary>
    public sealed override VisualNode Render()
    {
        State.Follow(Scope, Invalidate);
        return Draw();
    }

    /// <summary>Draws a child scope with its view; nothing for <see langword="null"/>.</summary>
    protected VisualNode? Slot(Scope? scope) => scope is null ? null : Views.Render(scope);

    /// <summary>Draws a row of a list with its view: <c>CollectionView().ItemsSource(Scope.Lines, Item)</c>.</summary>
    protected VisualNode Item(Scope scope) => Views.Render(scope);

    /// <inheritdoc/>
    protected override void OnWillUnmount()
    {
        State.Release();
        base.OnWillUnmount();
    }

    private ScopeViewCatalog Views => Catalog
        ?? throw new InvalidOperationException($"{GetType().Name} was not created by a ScopeViewCatalog: draw the root scope with ScopeViewCatalog.Render.");
}

/// <summary>
/// A <see cref="ScopeComponent{TScope}"/> with state of its own, <see cref="Local"/>: what only the view knows, such as
/// the text being typed before it is sent, or the tab chosen. It lives while the view draws the same scope; another
/// scope starts it anew.
/// </summary>
public abstract class ScopeComponent<TScope, TLocal> : ScopeComponent<TScope>
    where TScope : Scope
    where TLocal : class, new()
{
    /// <summary>The view's own state for the scope drawn now. Changing it does not redraw: see <see cref="UpdateLocal"/>.</summary>
    protected TLocal Local => (TLocal)(State.Local ??= new TLocal());

    /// <summary>Changes <see cref="Local"/> and redraws the view (a tab chosen, a quantity picked).</summary>
    protected void UpdateLocal(Action<TLocal> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        change(Local);
        Invalidate();
    }
}
