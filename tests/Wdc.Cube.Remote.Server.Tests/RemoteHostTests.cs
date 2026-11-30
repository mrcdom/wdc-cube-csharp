using System.Net.WebSockets;
using System.Text.Json.Nodes;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Wdc.Cube.Remote.Conformance;
using Wdc.Cube.Remote.Conformance.Wire;

namespace Wdc.Cube.Remote.Server.Tests;

/// <summary>What the host does beyond the shared fixtures: sessions, addresses, reconnections, limits.</summary>
public sealed class RemoteHostTests
{
    private const string Counter = "c0ffee000001:1";

    [Fact]
    public async Task ASessionIdTheHostDidNotMake_IsRefused()
    {
        await using var host = await RemoteTestHost.Start();
        await using var client = await host.Connect("made-up.signature");

        Assert.Null(await client.Receive());
        Assert.Equal(RemoteProtocol.InvalidSessionClose, (int?)client.Socket.CloseStatus);
    }

    [Fact]
    public async Task ThePage_GetsASessionIdOfTheHost()
    {
        await using var host = await RemoteTestHost.Start();
        using var http = host.Server.CreateClient();

        using var page = await http.GetAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        var cookie = Assert.Single(page.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith(RemoteProtocol.SessionCookie + "=", cookie, StringComparison.Ordinal);
        Assert.True(host.Sessions.Signer.IsSessionId(cookie[(RemoteProtocol.SessionCookie.Length + 1)..cookie.IndexOf(';', StringComparison.Ordinal)]));
        Assert.Contains("no-store", page.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheHandshake_OpensTheAddressOfThePage_WhenTheHostSignedIt()
    {
        await using var host = await RemoteTestHost.Start();

        await using var signed = await host.Connect(host.NewSessionId());
        var answer = await signed.Hello(path: "#other?sign=" + host.Sign("other"));
        Assert.Equal("other?sign=" + host.Sign("other"), (string?)answer["uri"]);

        await using var forged = await host.Connect(host.NewSessionId());
        answer = await forged.Hello(path: "#other");
        Assert.Equal("?sign=" + host.Sign(string.Empty), (string?)answer["uri"]);
    }

    [Fact]
    public async Task AnAddressFromTheClient_IsFollowedOnlyWithTheHostsSignature()
    {
        await using var host = await RemoteTestHost.Start();
        await using var client = await host.Connect(host.NewSessionId());
        await client.Hello();

        await client.Send(HistoryEvent(0, "other?sign=forged"));
        var answer = await client.Receive();
        Assert.Equal("?sign=" + host.Sign(string.Empty), (string?)answer!["uri"]); // corrected
        Assert.Equal(string.Empty, host.Apps[0].History.Location);

        await client.Send(HistoryEvent(1, "other?sign=" + host.Sign("other")));
        Assert.Null(await client.Receive(TimeSpan.FromMilliseconds(300))); // the client shows it already
        Assert.Equal("other", host.Apps[0].History.Location);
    }

    [Fact]
    public async Task TheAddress_GoesOnlyWhenItChanges()
    {
        await using var host = await RemoteTestHost.Start();
        await using var client = await host.Connect(host.NewSessionId());
        await client.Hello();

        await client.Send(Events(0, Counter + ":1"));

        var answer = await client.Receive();
        Assert.False(answer!.ContainsKey("uri"));
        Assert.Equal(1, (int?)answer["scopes"]![0]!["count"]);
    }

    [Fact]
    public async Task ARequestSentAgain_AfterAReconnection_IsAnsweredButNotRunAgain()
    {
        await using var host = await RemoteTestHost.Start();
        host.KeepSessions = true;
        var id = host.NewSessionId();
        var first = await host.Connect(id);
        await first.Hello();
        await first.Send(Events(0, Counter + ":1"));
        await first.Receive();
        await first.Send(Events(1, Counter + ":1")); // runs, but the client never sees the answer
        await first.Receive();
        await first.DisposeAsync();

        await using var second = await host.Connect(id);
        var hello = await second.Hello(requestId: 0); // the last answer the client saw
        Assert.Equal(0, (long?)hello["requestId"]);
        Assert.Contains(hello["scopes"]!.AsArray(), s => (string?)s!["id"] == Counter); // everything again

        await second.Send(Events(1, Counter + ":1"));
        var answer = await second.Receive();
        Assert.Equal(1, (long?)answer!["requestId"]);
        Assert.Equal(2, host.Apps[0].Scope.Count);
    }

    [Fact]
    public async Task APageLoadedAgain_NumbersItsRequestsAnew_AndTheyRun()
    {
        await using var host = await RemoteTestHost.Start();
        host.KeepSessions = true;
        var id = host.NewSessionId();
        var first = await host.Connect(id);
        await first.Hello();
        await first.Send(Events(0, Counter + ":1"));
        await first.Receive();
        await first.DisposeAsync();

        await using var reloaded = await host.Connect(id);
        var hello = await reloaded.Hello(requestId: -1); // a new page has seen nothing
        Assert.Equal(-1, (long?)hello["requestId"]);

        await reloaded.Send(Events(0, Counter + ":1"));
        await reloaded.Receive();
        Assert.Equal(2, host.Apps[0].Scope.Count);
    }

    [Fact]
    public async Task ASession_EndsWithItsSocket_UnlessItOutlivesIt()
    {
        await using var host = await RemoteTestHost.Start();
        var client = await host.Connect(host.NewSessionId());
        await client.Hello();
        Assert.Equal(1, host.Sessions.Count);

        await client.DisposeAsync();

        await Until(() => host.Sessions.Count == 0);
        Assert.True(host.Apps[0].IsReleased);
    }

    [Fact]
    public async Task AKeptSession_Expires_OnlyWithoutASocket()
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var host = await RemoteTestHost.Start(time: time);
        host.KeepSessions = true;
        var connected = await host.Connect(host.NewSessionId());
        await connected.Hello();
        var goneId = host.NewSessionId();
        var gone = await host.Connect(goneId);
        await gone.Hello();
        await gone.DisposeAsync();
        await Until(() => host.Sessions.Find(goneId) is { Connection: null }); // the close landed; the session stays

        time.Advance(TimeSpan.FromMinutes(4));
        await host.Sessions.RemoveExpired();

        Assert.Equal(1, host.Sessions.Count);
        await connected.DisposeAsync();
    }

    [Fact]
    public async Task AChangeOutsideAMessage_GoesToTheClient()
    {
        await using var host = await RemoteTestHost.Start();
        await using var client = await host.Connect(host.NewSessionId());
        await client.Hello();
        var app = host.Apps[0];

        await app.InvokeAsync(() => app.Scope.Count = 100);

        var pushed = await client.Receive();
        Assert.Equal(-1, (long?)pushed!["requestId"]);
        Assert.Equal(100, (int?)pushed["scopes"]![0]!["count"]);
    }

    [Fact]
    public async Task AnEventWithoutAction_GoesToTheApplication_AndTheViewIsSentAgain()
    {
        await using var host = await RemoteTestHost.Start();
        await using var client = await host.Connect(host.NewSessionId());
        await client.Hello();

        await client.Send(Events(0, Counter + ":9"));

        var answer = await client.Receive();
        Assert.Equal(Counter, (string?)answer!["scopes"]![0]!["id"]);
        Assert.Single(host.Apps[0].Failures);
    }

    [Fact]
    public async Task AnEventOfAViewTheHostDoesNotHave_SendsEveryViewAgain()
    {
        await using var host = await RemoteTestHost.Start();
        await using var client = await host.Connect(host.NewSessionId());
        await client.Hello();

        await client.Send(Events(0, "c0ffee000002:99:1"));

        var answer = await client.Receive();
        Assert.Equal([RemoteProtocol.BrowserViewId, Counter], answer!["scopes"]!.AsArray().Select(s => (string?)s!["id"]).Order());
    }

    [Fact]
    public async Task AMessageTooBig_ClosesTheSocket()
    {
        await using var host = await RemoteTestHost.Start(o => o.MaxMessageBytes = 512);
        await using var client = await host.Connect(host.NewSessionId());

        await client.Send(new string(' ', 4096));

        Assert.Null(await client.Receive());
        Assert.Equal(WebSocketCloseStatus.MessageTooBig, client.Socket.CloseStatus);
    }

    [Fact]
    public async Task SessionsBeyondTheLimit_AreRefused()
    {
        await using var host = await RemoteTestHost.Start(o => o.MaxSessions = 1);
        await using var first = await host.Connect(host.NewSessionId());
        await first.Hello();
        await using var second = await host.Connect(host.NewSessionId());

        await second.Send(new JsonObject { ["requestId"] = -1, ["clientKey"] = FixtureMatcher.NewPublicKey(), ["protocol"] = 1 });

        Assert.Null(await second.Receive());
        Assert.Equal(1013, (int?)second.Socket.CloseStatus);
    }

    [Fact]
    public void OutsideDevelopment_TheKeyIsRequired()
    {
        var production = new Environment { EnvironmentName = Environments.Production };

        var refused = Assert.Throws<InvalidOperationException>(() =>
            new RemoteSessions(new RemoteOptions(), ConformanceWires.Catalog, _ => throw new NotSupportedException(), null!, production));
        Assert.Contains("Key", refused.Message, StringComparison.Ordinal);
        _ = new RemoteSessions(new RemoteOptions { Key = new byte[32] }, ConformanceWires.Catalog, _ => throw new NotSupportedException(), null!, production);
    }

    private static JsonObject Events(long requestId, params string[] events) =>
        new() { ["requestId"] = requestId, ["event"] = new JsonArray([.. events.Select(e => JsonValue.Create(e))]) };

    private static JsonObject HistoryEvent(long requestId, string path) => new()
    {
        ["requestId"] = requestId,
        ["event"] = new JsonArray(RemoteProtocol.BrowserViewId + ":-2"),
        [RemoteProtocol.BrowserViewId] = new JsonObject { ["p.path"] = path },
    };

    private static async Task Until(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.True(condition());
    }

    private sealed class Environment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;

        public string ApplicationName { get; set; } = "test";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
