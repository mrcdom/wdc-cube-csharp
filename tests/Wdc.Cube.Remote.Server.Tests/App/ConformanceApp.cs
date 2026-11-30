using Wdc.Cube;

namespace Wdc.Cube.Remote.Server.Tests.App;

/// <summary>
/// The application the shared host fixtures run against, and a place of its own (<c>other</c>) to try addresses on.
/// </summary>
public sealed class ConformanceApp : ApplicationPresenter<ConformanceScope>
{
    public static readonly Place Other = Place.Create("other", _ => new OtherPresenter());

    public ConformanceApp(HistoryManager history, PresentationDispatcher dispatcher, TimeProvider time)
        : base(new ConformanceScope(), history, [Other], dispatcher: dispatcher, timeProvider: time)
    {
        Scope.OnIncrement = Action(1, () => Scope.Count++);
        Scope.OnAdd = Action(2, FormParam.Text("p.label"), AddRow);
    }

    public List<string> Failures { get; } = [];

    public Task Start() => InvokeAsync(() => KickStart(Place.Root));

    public override void Unexpected(string message, Exception error)
    {
        Failures.Add(message);
        base.Unexpected(message, error);
    }

    private void AddRow(string label)
    {
        var row = new ConformanceRowScope { Label = label };
        row.OnRemove = Action(1, () => Scope.Rows.Remove(row), target: row);
        Scope.Rows.Add(row);
    }

    private sealed class OtherPresenter : ICubePresenter
    {
        public Task<bool> ApplyParameters(FlipIntent intent, bool initialization, bool last) => Task.FromResult(true);

        public void PublishParameters(FlipIntent intent)
        {
        }

        public void Release()
        {
        }
    }
}
