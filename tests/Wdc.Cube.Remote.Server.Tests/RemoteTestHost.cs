using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Wdc.Cube.Remote.Server.Tests.App;
using Wdc.Cube.Remote.Server.Tests.App.Wire;

namespace Wdc.Cube.Remote.Server.Tests;

/// <summary>The host in memory, serving the conformance application; each session's application is kept to look at.</summary>
internal sealed class RemoteTestHost : IAsyncDisposable
{
    private readonly WebApplication _app;

    private RemoteTestHost(WebApplication app) => _app = app;

    public List<ConformanceApp> Apps { get; } = [];

    /// <summary>Whether a session outlives its socket.</summary>
    public bool KeepSessions { get; set; }

    public TestServer Server => _app.GetTestServer();

    internal RemoteSessions Sessions => _app.Services.GetRequiredService<RemoteSessions>();

    public static async Task<RemoteTestHost> Start(Action<RemoteOptions>? configure = null, TimeProvider? time = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.WebHost.UseTestServer();
        if (time is not null)
        {
            builder.Services.AddSingleton(time);
        }

        RemoteTestHost? host = null;
        builder.Services.AddCubeRemote(ConformanceWires.Catalog, session =>
        {
            var app = new ConformanceApp(session.History, session.Dispatcher, session.Time);
            host!.Apps.Add(app);
            var remote = RemoteApplication.Of(app, app.Start);
            remote.KeepsSessionWithoutConnection = () => host.KeepSessions;
            return remote;
        }, configure);

        var web = builder.Build();
        web.UseWebSockets();
        web.UseCubeRemoteSession();
        web.MapCubeRemote();
        web.MapGet("/", () => "page");
        host = new RemoteTestHost(web);
        await web.StartAsync(TestContext.Current.CancellationToken);
        return host;
    }

    public string NewSessionId() => Sessions.Signer.NewSessionId();

    public string Sign(string address) => Sessions.Signer.Sign(address);

    /// <summary>A socket on the session <paramref name="sessionId"/>.</summary>
    public async Task<RemoteClient> Connect(string sessionId)
    {
        var client = Server.CreateWebSocketClient();
        client.SubProtocols.Add(RemoteProtocol.Subprotocol);
        var socket = await client.ConnectAsync(new Uri(Server.BaseAddress, "/dispatcher/" + sessionId), TestContext.Current.CancellationToken);
        return new RemoteClient(socket);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync(TestContext.Current.CancellationToken);
        await _app.DisposeAsync();
    }
}

/// <summary>A client's socket: sends JSON, receives the host's answers.</summary>
internal sealed class RemoteClient(WebSocket socket) : IAsyncDisposable
{
    public WebSocket Socket => socket;

    public Task Send(JsonNode message) => Send(message.ToJsonString());

    public Task Send(string text) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, TestContext.Current.CancellationToken);

    /// <summary>The next answer, or null when none comes within <paramref name="wait"/> (or the host closed).</summary>
    public async Task<JsonObject?> Receive(TimeSpan? wait = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(wait ?? TimeSpan.FromSeconds(5));
        var buffer = new byte[256 * 1024];
        var length = 0;
        try
        {
            while (true)
            {
                var result = await socket.ReceiveAsync(buffer.AsMemory(length), timeout.Token);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    return null;
                }

                length += result.Count;
                if (result.EndOfMessage)
                {
                    return JsonNode.Parse(buffer.AsSpan(0, length))!.AsObject();
                }
            }
        }
        catch (OperationCanceledException) when (!TestContext.Current.CancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    /// <summary>The handshake of a new client, on version 1.</summary>
    public async Task<JsonObject> Hello(long requestId = -1, string? path = null)
    {
        var hello = new JsonObject { ["requestId"] = requestId, ["ping"] = true, ["clientKey"] = ClientKey(), ["protocol"] = 1 };
        if (path is not null)
        {
            hello["path"] = path;
        }

        await Send(hello);
        return await Receive() ?? throw new InvalidOperationException("The host did not answer the handshake.");
    }

    public static string ClientKey()
    {
        using var key = System.Security.Cryptography.ECDiffieHellman.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        return Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
    }

    public async ValueTask DisposeAsync()
    {
        if (socket.State == WebSocketState.Open)
        {
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, TestContext.Current.CancellationToken);
        }

        socket.Dispose();
    }
}
