using System.Text.Json.Nodes;
using Wdc.Cube.Remote.Conformance;

namespace Wdc.Cube.Remote.Blazor.Tests;

/// <summary>What the client does beyond the shared fixtures: secrets, reconnections, the address, keep-alive.</summary>
public sealed class RemoteClientTests
{
    private const string Counter = "c0ffee000001:1";

    private static readonly JsonObject s_screen = new()
    {
        ["scopes"] = new JsonArray(
            new JsonObject { ["id"] = RemoteProtocol.BrowserViewId, ["contentViewId"] = Counter },
            new JsonObject { ["id"] = Counter, ["count"] = 3, ["rowsViewIds"] = new JsonArray() }),
    };

    [Fact]
    public async Task TheScopes_AreRebuiltInTheScopeClasses_AndTheirActionsSendEvents()
    {
        await using var harness = new ClientHarness();
        await harness.Start();
        await harness.Greet(more: s_screen);
        await Sent(harness, RemoteProtocol.BrowserViewId + ":-1");

        var counter = await harness.On(() => Assert.IsType<ConformanceScope>(harness.Client.Browser.Content));
        Assert.Equal(3, counter.Count);

        await harness.Dispatcher.InvokeAsync(() => counter.OnAdd("third"));

        var sent = await Sent(harness, Counter + ":2");
        Assert.Equal("third", (string?)sent[Counter]!["p.label"]);
    }

    [Fact]
    public async Task ASecret_GoesCipheredWithTheSessionsKey()
    {
        await using var harness = new ClientHarness();
        await harness.Start();
        await harness.Greet(more: s_screen);
        await Sent(harness, RemoteProtocol.BrowserViewId + ":-1");

        await harness.Dispatcher.InvokeAsync(() => harness.Client.Submit(Counter, 7, form => form.Secret("p.password", "pässwörd")));

        var sent = await Sent(harness, Counter + ":7");
        var ciphered = (string)sent[Counter]!["p.password"]!;
        Assert.NotEqual("pässwörd", ciphered);
        Assert.Equal("pässwörd", harness.Host.Decipher(ciphered));
    }

    [Fact]
    public async Task RequestsMadeBeforeTheHandshakeIsAnswered_WaitAndGoTogether()
    {
        await using var harness = new ClientHarness();
        await harness.Start();
        await harness.Dispatcher.InvokeAsync(() => harness.Client.Submit(Counter, 1));
        await harness.Dispatcher.InvokeAsync(() => harness.Client.Submit(Counter, 1));

        await harness.Greet();

        var sent = await harness.NextSent();
        Assert.Equal([RemoteProtocol.BrowserViewId + ":-1", Counter + ":1", Counter + ":1"], sent!["event"]!.AsArray().Select(e => (string?)e));
        Assert.Equal(2, (long?)sent["requestId"]);
    }

    [Fact]
    public async Task ALostSocket_IsOpenedAgain_AndWhatTheHostDidNotAnswerGoesAgain()
    {
        await using var harness = new ClientHarness();
        await harness.Start();
        await harness.Greet();
        await Sent(harness, RemoteProtocol.BrowserViewId + ":-1");
        harness.Socket.Deliver("""{"requestId":0}""");
        await harness.Dispatcher.InvokeAsync(() => harness.Client.Submit(Counter, 1));
        await Sent(harness, Counter + ":1");

        harness.Socket.CloseFromHost();
        await Until(async () => await harness.On(() => harness.Client.State) == RemoteClientState.Reconnecting);
        Assert.Equal(1, await harness.On(() => harness.Client.Attempt));
        Assert.Single(harness.Sockets);

        harness.Time.Advance(TimeSpan.FromSeconds(2));
        await Until(() => Task.FromResult(harness.Sockets.Count == 2));
        var hello = await harness.Greet(requestId: 0);
        Assert.Equal(0, (long?)hello["requestId"]); // the last request the client saw answered

        var again = await harness.NextSent();
        Assert.Equal([Counter + ":1"], again!["event"]!.AsArray().Select(e => (string?)e));
        Assert.Equal(RemoteClientState.Connected, await harness.On(() => harness.Client.State));
    }

    [Fact]
    public async Task ASessionTheHostDoesNotKnow_StartsThePageOver()
    {
        await using var harness = new ClientHarness();
        await harness.Start();
        await harness.NextSent();

        harness.Socket.CloseFromHost(RemoteProtocol.InvalidSessionClose);

        await Until(() => Task.FromResult(harness.InvalidSessions == 1));
        harness.Time.Advance(TimeSpan.FromMinutes(5));
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Single(harness.Sockets);
    }

    [Fact]
    public async Task APageThatCannotCipher_SaysSo_AndSendsNothing()
    {
        await using var harness = new ClientHarness(cipher: new NoCipher());
        await harness.Start();

        await Until(async () => await harness.On(() => harness.Client.State) == RemoteClientState.Insecure);
        var alert = await harness.On(() => harness.Client.Browser.AlertMessage);
        Assert.Contains("HTTPS", alert!.Args[0], StringComparison.Ordinal);
        Assert.Null(await harness.NextSent(TimeSpan.FromMilliseconds(200)));

        await harness.Dispatcher.InvokeAsync(() => harness.Client.Browser.OnAlertOk());
        Assert.Equal(1, harness.Reloads); // its OK loads the page again
    }

    [Fact]
    public async Task TheAddress_IsShown_AndTheUsersMovesGoToTheHost()
    {
        await using var harness = new ClientHarness(hash: "other?sign=abc");
        await harness.Start();
        var hello = await harness.Greet(more: new JsonObject { ["uri"] = "other?sign=abc" });
        Assert.Equal("other?sign=abc", (string?)hello["path"]);
        Assert.Equal("other?sign=abc", (string?)(await Sent(harness, RemoteProtocol.BrowserViewId + ":-1"))[RemoteProtocol.BrowserViewId]!["p.path"]);

        harness.Socket.Deliver("""{"requestId":0,"uri":"?sign=xyz"}""");
        await Until(() => Task.FromResult(harness.Address.Shown.Contains("?sign=xyz")));

        await harness.On(() => harness.Address.Move("other?sign=abc"));
        var moved = await Sent(harness, RemoteProtocol.BrowserViewId + ":-2");
        Assert.Equal("other?sign=abc", (string?)moved[RemoteProtocol.BrowserViewId]!["p.path"]);
    }

    [Fact]
    public async Task AnIdleClient_TellsTheHostItIsStillThere()
    {
        await using var harness = new ClientHarness();
        await harness.Start();
        await harness.Greet();
        await Sent(harness, RemoteProtocol.BrowserViewId + ":-1");
        harness.Socket.Deliver("""{"requestId":0}""");
        await Task.Delay(50, TestContext.Current.CancellationToken);

        harness.Time.Advance(TimeSpan.FromSeconds(15));

        var text = await harness.Socket.Sent.Reader.ReadAsync(TestContext.Current.CancellationToken);
        Assert.Contains(RemoteProtocol.BrowserViewId + ":2", text, StringComparison.Ordinal);
    }

    // The next message, which must carry the event.
    private static async Task<JsonObject> Sent(ClientHarness harness, string @event)
    {
        var sent = await harness.NextSent();
        Assert.True(sent?["event"] is JsonArray events && events.Any(e => (string?)e == @event), $"expected {@event} in {sent?.ToJsonString()}");
        return sent!;
    }

    private static async Task Until(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 100 && !await condition(); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.True(await condition());
    }

    private sealed class NoCipher : IClientCipher
    {
        public bool Ready => false;

        public Task<string?> Offer() => Task.FromResult<string?>(null);

        public Task Accept(string hostKey) => Task.CompletedTask;

        public Task<string> Cipher(string text) => throw new NotSupportedException();
    }
}
