using MauiReactor;

namespace Wdc.Cube.Maui;

/// <summary>
/// Which component draws each scope type (as <c>ViewRegistry</c> does in Blazor). The host draws the root scope with
/// <see cref="Render"/>; each component draws its children through the same catalog.
/// </summary>
/// <example>
/// <code>
/// var views = new ScopeViewCatalog()
///     .Register&lt;RootScope, RootView&gt;()
///     .Register&lt;CartScope, CartView&gt;();
/// // the page: ContentPage(views.Render(presenter.Scope))
/// </code>
/// </example>
public sealed class ScopeViewCatalog
{
    private readonly Dictionary<Type, Func<Scope, VisualNode>> _views = [];

    /// <summary>Registers <typeparamref name="TView"/> as the component that draws <typeparamref name="TScope"/>.</summary>
    public ScopeViewCatalog Register<TScope, TView>()
        where TScope : Scope
        where TView : ScopeComponent<TScope>, new()
    {
        _views[typeof(TScope)] = scope => new TView { Scope = (TScope)scope, Catalog = this };
        return this;
    }

    /// <summary>
    /// The component that draws <paramref name="scope"/>, keyed by the scope instance; a text that names the scope
    /// type when none is registered.
    /// </summary>
    public VisualNode Render(Scope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        return _views.TryGetValue(scope.GetType(), out var create)
            ? create(scope).WithKey(scope)
            : new Label($"No view registered for {scope.GetType().Name}").WithKey(scope);
    }
}
