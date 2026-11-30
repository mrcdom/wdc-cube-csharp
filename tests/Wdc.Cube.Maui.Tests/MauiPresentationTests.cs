using Microsoft.Maui.Dispatching;

namespace Wdc.Cube.Maui.Tests;

public sealed class MauiPresentationTests
{
    [Fact]
    public void Dispatcher_PostsThroughMaui_AndHasAccessWhenMauiNeedsNoDispatch()
    {
        var maui = new FakeMauiDispatcher();
        var dispatcher = MauiPresentation.CreateDispatcher(maui);

        maui.IsDispatchRequired = true;
        Assert.False(dispatcher.CheckAccess());
        maui.IsDispatchRequired = false;
        Assert.True(dispatcher.CheckAccess());

        var ran = false;
        dispatcher.Post(() => ran = true);
        Assert.False(ran);
        Assert.Single(maui.Queue).Invoke();
        Assert.True(ran);
    }

    private sealed class FakeMauiDispatcher : IDispatcher
    {
        public List<Action> Queue { get; } = [];

        public bool IsDispatchRequired { get; set; }

        public bool Dispatch(Action action)
        {
            Queue.Add(action);
            return true;
        }

        public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();

        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
    }
}
