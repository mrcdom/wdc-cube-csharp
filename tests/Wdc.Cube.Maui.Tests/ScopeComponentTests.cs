using MauiReactor;
using Microsoft.Extensions.Time.Testing;
using Wdc.Cube.Testing;
using NativeLabel = Microsoft.Maui.Controls.Label;

namespace Wdc.Cube.Maui.Tests;

/// <summary>
/// The MAUI bridge on MauiReactor's own host: with no MAUI application running, MauiReactor renders at once, so each
/// test sees the screen right after the update window.
/// </summary>
[Collection(nameof(ScopeComponentTests))] // the views count renders in static fields
public sealed class ScopeComponentTests
{
    private readonly ManualDispatcher _dispatcher = new();
    private readonly FakeTimeProvider _time = new();
    private readonly UpdateScheduler _scheduler;
    private readonly ScopeViewCatalog _views = new ScopeViewCatalog()
        .Register<TextScope, TextView>()
        .Register<PanelScope, PanelView>()
        .Register<PickScope, PickView>();

    public ScopeComponentTests()
    {
        _scheduler = new UpdateScheduler(_dispatcher, _time);
        TextView.Renders.Clear();
        PanelView.Renders = 0;
    }

    private T Owned<T>(T scope)
        where T : Scope
    {
        _ = new ScopeUpdateManager(_scheduler, scope);
        return scope;
    }

    private ITemplateHost Show(Scope scope)
    {
        ITemplateHost? host = null;
        _dispatcher.Run(() =>
        {
            host = TemplateHost.Create(new ContentPage { _views.Render(scope) });
            return Task.CompletedTask;
        });
        return host!;
    }

    private void Change(Action change)
    {
        _dispatcher.Run(() =>
        {
            change();
            return Task.CompletedTask;
        });
    }

    private void EndWindow()
    {
        _time.Advance(UpdateScheduler.DefaultWindow);
        _dispatcher.RunPending();
    }

    private void Click(ITemplateHost host, string id)
    {
        _dispatcher.Run(() =>
        {
            host.Find<Microsoft.Maui.Controls.Button>(id).SendClicked();
            return Task.CompletedTask;
        });
    }

    private static string Text(ITemplateHost host, string id) => host.Find<NativeLabel>(id).Text;

    [Fact]
    public void ScopeChange_RedrawsAfterTheWindow_AndTheScopeIsCleanOnlyAfterRendering()
    {
        var scope = Owned(new TextScope { Text = "first" });
        var host = Show(scope);
        Assert.Equal("first", Text(host, "text"));

        Change(() => scope.Text = "second");
        Assert.Equal("first", Text(host, "text")); // still inside the window
        Assert.Equal(ScopeRenderState.Dirty, scope.RenderState);

        _time.Advance(UpdateScheduler.DefaultWindow);
        _dispatcher.RunOne(); // the flush: the view redraws and posts its confirmation
        Assert.Equal("second", Text(host, "text"));
        Assert.Equal(ScopeRenderState.Rendering, scope.RenderState);

        _dispatcher.RunPending();
        Assert.Equal(ScopeRenderState.Clean, scope.RenderState);
    }

    [Fact]
    public void ABurstOfChanges_IsOneRender()
    {
        var scope = Owned(new TextScope { Text = "0" });
        var host = Show(scope);

        Change(() =>
        {
            for (var i = 1; i <= 50; i++)
            {
                scope.Text = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
        });
        EndWindow();

        Assert.Equal("50", Text(host, "text"));
        Assert.Equal(2, TextView.Renders[scope]);
    }

    [Fact]
    public void ChildChange_RedrawsOnlyTheChild_AlsoAfterTheParentRedrew()
    {
        var child = new TextScope { Text = "a" };
        var panel = Owned(new PanelScope { Title = "t1", Child = child });
        var host = Show(panel);

        Change(() => panel.Title = "t2"); // the parent redraws: MauiReactor gives the child a new component object
        EndWindow();
        Assert.Equal("t2", Text(host, "title"));
        var parentRenders = PanelView.Renders;
        var childRenders = TextView.Renders[child];

        Change(() => child.Text = "b"); // must reach the component now on screen
        EndWindow();

        Assert.Equal("b", Text(host, "text"));
        Assert.Equal(parentRenders, PanelView.Renders);
        Assert.Equal(childRenders + 1, TextView.Renders[child]);
        Assert.Equal(ScopeRenderState.Clean, child.RenderState);
    }

    [Fact]
    public void AnotherScopeInTheSlot_IsDrawnAndBound_AndTheOldOneIsReleased()
    {
        var first = new TextScope { Text = "first" };
        var panel = Owned(new PanelScope { Child = first });
        var host = Show(panel);

        var second = new TextScope { Text = "second" };
        Change(() => panel.Child = second);
        EndWindow();
        Assert.Equal("second", Text(host, "text"));

        var firstRenders = TextView.Renders[first];
        Change(() => first.Text = "changed");
        EndWindow();
        Assert.Equal(firstRenders, TextView.Renders[first]);

        Change(() => second.Text = "second, changed");
        EndWindow();
        Assert.Equal("second, changed", Text(host, "text"));
    }

    [Fact]
    public void RemovedChild_IsReleased()
    {
        var child = new TextScope { Text = "a" };
        var panel = Owned(new PanelScope { Child = child });
        var host = Show(panel);

        Change(() => panel.Child = null);
        EndWindow();
        Assert.Null(host.FindOptional<NativeLabel>("text"));

        var renders = TextView.Renders[child];
        Change(() => child.Text = "b");
        EndWindow();
        Assert.Equal(renders, TextView.Renders[child]);
    }

    [Fact]
    public void Local_SurvivesTheParentRedrawing_AndUpdateLocalRedraws()
    {
        var panel = Owned(new PanelScope { Title = "t1", Pick = new PickScope { Name = "a" } });
        var host = Show(panel);
        Assert.Equal("a x1", Text(host, "pick"));

        Click(host, "more");
        Assert.Equal("a x2", Text(host, "pick"));

        Change(() => panel.Title = "t2");
        EndWindow();
        Assert.Equal("t2", Text(host, "title"));
        Assert.Equal("a x2", Text(host, "pick"));
    }

    [Fact]
    public void Local_StartsAnew_ForAnotherScope()
    {
        var panel = Owned(new PanelScope { Pick = new PickScope { Name = "a" } });
        var host = Show(panel);
        Click(host, "more");
        Assert.Equal("a x2", Text(host, "pick"));

        Change(() => panel.Pick = new PickScope { Name = "b" });
        EndWindow();

        Assert.Equal("b x1", Text(host, "pick"));
    }

    [Fact]
    public void ScopeWithNoView_IsDrawnAsATextThatNamesIt()
    {
        var host = Show(Owned(new UnknownScope()));

        Assert.NotNull(host.Find<NativeLabel>(l => l.Text == "No view registered for UnknownScope"));
    }
}

internal sealed class TextScope : Scope
{
    public string Text { get; set => Set(ref field, value); } = "";
}

internal sealed class PanelScope : Scope
{
    public string Title { get; set => Set(ref field, value); } = "";

    public TextScope? Child { get; set => Set(ref field, value); }

    public PickScope? Pick { get; set => Set(ref field, value); }
}

internal sealed class PickScope : Scope
{
    public string Name { get; set => Set(ref field, value); } = "";
}

internal sealed class UnknownScope : Scope;

/// <summary>Counts its renders per scope, so a test sees which views redrew.</summary>
internal sealed class TextView : ScopeComponent<TextScope>
{
    public static readonly Dictionary<Scope, int> Renders = [];

    protected override VisualNode Draw()
    {
        Renders[Scope] = Renders.GetValueOrDefault(Scope) + 1;
        return new Label(Scope.Text).AutomationId("text");
    }
}

internal sealed class PanelView : ScopeComponent<PanelScope>
{
    public static int Renders;

    protected override VisualNode Draw()
    {
        Renders++;
        return new VStack
        {
            new Label(Scope.Title).AutomationId("title"),
            Slot(Scope.Child),
            Slot(Scope.Pick),
        };
    }
}

/// <summary>A count only the view knows, as a quantity picked before it is sent.</summary>
internal sealed class PickView : ScopeComponent<PickScope, PickView.Picked>
{
    internal sealed class Picked
    {
        public int Count { get; set; } = 1;
    }

    protected override VisualNode Draw() => new VStack
    {
        new Label($"{Scope.Name} x{Local.Count}").AutomationId("pick"),
        new Button("+").AutomationId("more").OnClicked(() => UpdateLocal(p => p.Count++)),
    };
}
