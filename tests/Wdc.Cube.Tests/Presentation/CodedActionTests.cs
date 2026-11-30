using Microsoft.Extensions.Time.Testing;
using Wdc.Cube.Testing;

namespace Wdc.Cube.Tests.Presentation;

/// <summary>
/// Actions bound with an event code: the same guarded actions, and also events of their scope that a remote view fires,
/// with the arguments read from its form.
/// </summary>
public sealed class CodedActionTests
{
    private readonly ManualDispatcher _dispatcher = new();
    private readonly EventApp _app;
    private readonly EventPresenter _presenter;

    public CodedActionTests()
    {
        _app = new EventApp(_dispatcher);
        _presenter = _dispatcher.Run(() => Task.FromResult(new EventPresenter(_app)));
    }

    [Fact]
    public void TheEvents_AreListedByCode_WithTheirForms()
    {
        var events = _presenter.Scope.BoundEvents.ToList();

        Assert.Equal([1, 2, 3], events.Select(e => e.Code));
        Assert.Empty(events[0].Parameters);
        Assert.Equal([("p.quantity", FormKind.Int32)], events[1].Parameters.Select(p => (p.Name, p.Kind)));
        Assert.Equal([FormKind.Text, FormKind.Secret], events[2].Parameters.Select(p => p.Kind));
        Assert.Equal([1], _presenter.Row.BoundEvents.Select(e => e.Code)); // bound to another scope
    }

    [Fact]
    public void AnEvent_RunsItsAction_WithTheArgumentsOfTheForm()
    {
        var form = new FormData(new Dictionary<string, string?>
        {
            ["p.quantity"] = "3",
            ["p.user"] = "ana",
            ["p.password"] = "#secret",
        }, decipher: value => value.TrimStart('#'));

        _dispatcher.Run(() => _presenter.Scope.DispatchEvent(1, form));
        _dispatcher.Run(() => _presenter.Scope.DispatchEvent(2, form));
        _dispatcher.Run(() => _presenter.Scope.DispatchEvent(3, form));
        _dispatcher.Run(() => _presenter.Row.DispatchEvent(1, FormData.Empty));

        Assert.Equal(["saved", "quantity 3", "ana/secret", "row removed"], _presenter.Calls);
    }

    [Fact]
    public void TheDelegate_IsTheGuardedAction_ForAViewInTheSameProcess()
    {
        _dispatcher.Run(() => _presenter.Scope.OnQuantity(5));

        Assert.Equal(["quantity 5"], _presenter.Calls);
    }

    [Fact]
    public async Task AnEventWithoutAction_OrWithAMalformedForm_Fails()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _presenter.Scope.DispatchEvent(9, FormData.Empty));
        await Assert.ThrowsAsync<FormatException>(() => _presenter.Scope.DispatchEvent(2, FormData.Empty));
        await Assert.ThrowsAsync<FormatException>(() => _presenter.Scope.DispatchEvent(2, Form(("p.quantity", "three"))));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _presenter.Scope.DispatchEvent(3, Form(("p.password", "x"))));
        Assert.Empty(_presenter.Calls);
    }

    [Fact]
    public void ACode_IsBoundOncePerScope() =>
        Assert.Throws<InvalidOperationException>(() => _dispatcher.Run(() =>
        {
            _presenter.BindAgain();
            return Task.CompletedTask;
        }));

    [Fact]
    public void TheApplication_BindsItsOwnEvents()
    {
        _dispatcher.Run(() => _app.Scope.DispatchEvent(1, Form(("p.text", "hello"))));

        Assert.Equal("hello", _app.Mirrored);
    }

    [Theory]
    [InlineData("1.5", 1.5)]
    [InlineData("-2", -2)]
    public void Numbers_AreReadInTheInvariantCulture(string text, double expected)
    {
        Assert.Equal(expected, FormParam.Double("n").Read(Form(("n", text))));
        Assert.Equal((decimal)expected, FormParam.Decimal("n").Read(Form(("n", text))));
    }

    [Fact]
    public void AMissingText_IsEmpty() => Assert.Equal(string.Empty, FormParam.Text("t").Read(FormData.Empty));

    private static FormData Form(params (string Name, string Value)[] values) =>
        new(values.ToDictionary(v => v.Name, v => (string?)v.Value));

    private sealed class EventScope : Scope
    {
        public Func<Task> OnSave { get; set; } = ScopeActions.Unbound();

        public Func<int, Task> OnQuantity { get; set; } = ScopeActions.Unbound<int>();

        public Func<string, string, Task> OnEnter { get; set; } = ScopeActions.Unbound<string, string>();

        public Func<string, Task> OnType { get; set; } = ScopeActions.Unbound<string>();
    }

    private sealed class RowScope : Scope
    {
        public Func<Task> OnRemove { get; set; } = ScopeActions.Unbound();
    }

    private sealed class EventApp : ApplicationPresenter<EventScope>
    {
        public EventApp(ManualDispatcher dispatcher)
            : base(new EventScope(), new TestHistoryManager(), [], dispatcher: dispatcher, timeProvider: new FakeTimeProvider())
        {
            Scope.OnType = Mirror(1, FormParam.Text("p.text"), text => Mirrored = text);
        }

        public string? Mirrored { get; private set; }
    }

    private sealed class EventPresenter : Presenter<EventApp, EventScope>
    {
        public EventPresenter(EventApp app)
            : base(app, new EventScope())
        {
            Scope.OnSave = Action(1, () => Calls.Add("saved"));
            Scope.OnQuantity = Action(2, FormParam.Int32("p.quantity"), quantity => Calls.Add($"quantity {quantity}"));
            Scope.OnEnter = Action(3, FormParam.Text("p.user"), FormParam.Secret("p.password"), (user, password) =>
            {
                Calls.Add($"{user}/{password}");
                return Task.CompletedTask;
            });
            Row.OnRemove = Action(1, () => Calls.Add("row removed"), target: Row);
        }

        public RowScope Row { get; } = new();

        public List<string> Calls { get; } = [];

        public void BindAgain() => Scope.OnSave = Action(1, () => Calls.Add("again"));
    }
}
