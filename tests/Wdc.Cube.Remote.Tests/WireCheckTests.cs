using Microsoft.Extensions.Time.Testing;
using Wdc.Cube.Testing;

namespace Wdc.Cube.Remote.Tests;

/// <summary>The check of the event codes, written both in the presenters and in the wires.</summary>
public sealed class WireCheckTests
{
    private readonly ManualDispatcher _dispatcher = new();

    [Fact]
    public void WhenTheyAgree_ThereIsNothingToSay()
    {
        var presenter = Start(new ListWire([new WireEvent(1, "OnAdd", FormParam.Text("p.label"))]), new RowWire([new WireEvent(1, "OnRemove")]));

        Assert.Empty(WireCheck.Events(presenter.Scope, presenter.Catalog));
    }

    [Fact]
    public void EachDifference_IsSaid()
    {
        var presenter = Start(
            new ListWire([new WireEvent(1, "OnAdd", FormParam.Int32("p.label")), new WireEvent(2, "OnClear")]),
            new RowWire([]));

        Assert.Equal(
        [
            "ListScope: event 1 (OnAdd) reads p.label (Text), and the wire sends p.label (Int32).",
            "ListScope: the wire declares event 2 (OnClear), and no action is bound to it.",
            "RowScope: an action is bound to event 1, which the wire does not declare.",
        ], WireCheck.Events(presenter.Scope, presenter.Catalog).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AScopeWithoutWire_IsSaid()
    {
        var presenter = Start(new ListWire([new WireEvent(1, "OnAdd", FormParam.Text("p.label"))]));

        Assert.Equal(["RowScope has no wire."], WireCheck.Events(presenter.Scope, presenter.Catalog));
    }

    [Fact]
    public void TheCatalog_RefusesABadOrRepeatedVid()
    {
        Assert.Throws<ArgumentException>(() => new WireCatalog([new ListWire([], "C0FFEE000001")]));
        Assert.Throws<ArgumentException>(() => new WireCatalog([new ListWire([]), new RowWire([], "c0ffee000001")]));
    }

    private ListPresenter Start(params IScopeWire[] wires) =>
        _dispatcher.Run(() => Task.FromResult(new ListPresenter(new TestApp(_dispatcher), new WireCatalog(wires))));

    private sealed class ListScope : Scope
    {
        public ListScope() => Rows = new ScopeList<RowScope>(this, nameof(Rows));

        public ScopeList<RowScope> Rows { get; }

        public Func<string, Task> OnAdd { get; set; } = ScopeActions.Unbound<string>();
    }

    private sealed class RowScope : Scope
    {
        public Func<Task> OnRemove { get; set; } = ScopeActions.Unbound();
    }

    private sealed class TestApp(ManualDispatcher dispatcher)
        : ApplicationPresenter<ListScope>(new ListScope(), new TestHistoryManager(), [], dispatcher: dispatcher,
            timeProvider: new FakeTimeProvider());

    private sealed class ListPresenter : Presenter<TestApp, ListScope>
    {
        public ListPresenter(TestApp app, WireCatalog catalog)
            : base(app, new ListScope())
        {
            Catalog = catalog;
            Scope.OnAdd = Action(1, FormParam.Text("p.label"), _ => { });
            var row = new RowScope();
            row.OnRemove = Action(1, () => { }, target: row);
            Scope.Rows.Add(row);
        }

        public WireCatalog Catalog { get; }
    }

    // Written as the generator writes them.
    private sealed class ListWire(IReadOnlyList<WireEvent> events, string vid = "c0ffee000001") : ScopeWire<ListScope>
    {
        public override string Vid => vid;

        public override IReadOnlyList<WireEvent> Events { get; } = events;

        public override ListScope Create() => new();

        public override void Write(ListScope scope, ScopeWriter json) => json.Views("rows", scope.Rows);

        public override void Read(ListScope scope, ScopeReader json) => scope.Rows.Assign(json.Views<RowScope>("rows") ?? []);

        public override void Bind(ListScope scope, IRemoteView view) =>
            scope.OnAdd = label => view.Send(1, form => form.Text("p.label", label));
    }

    private sealed class RowWire(IReadOnlyList<WireEvent> events, string vid = "c0ffee000002") : ScopeWire<RowScope>
    {
        public override string Vid => vid;

        public override IReadOnlyList<WireEvent> Events { get; } = events;

        public override RowScope Create() => new();

        public override void Write(RowScope scope, ScopeWriter json)
        {
        }

        public override void Read(RowScope scope, ScopeReader json)
        {
        }

        public override void Bind(RowScope scope, IRemoteView view) => scope.OnRemove = () => view.Send(1);
    }
}
