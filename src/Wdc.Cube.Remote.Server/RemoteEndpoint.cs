using System.Buffers;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Wdc.Cube.Remote.Server;

/// <summary>
/// The WebSocket of a client, <c>/dispatcher/{id}</c>: checks the session id (the host signed it), then reads one
/// message at a time and hands it to the session, made on the first handshake.
/// </summary>
internal static class RemoteEndpoint
{
    /// <summary>The session id is not one this host made: the page must be loaded again.</summary>
    public const int InvalidSession = 4001;

    public static async Task Handle(HttpContext context, RemoteSessions sessions)
    {
        if (!context.WebSockets.IsWebSocketRequest || !context.WebSockets.WebSocketRequestedProtocols.Contains(RemoteProtocol.Subprotocol))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        var options = sessions.Options;
        var id = context.Request.RouteValues["id"] as string ?? string.Empty;
        using var socket = await context.WebSockets.AcceptWebSocketAsync(new WebSocketAcceptContext
        {
            SubProtocol = RemoteProtocol.Subprotocol,
            KeepAliveInterval = options.KeepAliveInterval,
        });

        var cancellation = context.RequestAborted;
        if (!sessions.Signer.IsSessionId(id))
        {
            sessions.Logger.LogWarning("A socket with a session id this host did not make was refused.");
            await Close(socket, (WebSocketCloseStatus)InvalidSession, "reload_required", cancellation);
            return;
        }

        var connection = new RemoteConnection(socket, options.MaxPendingAnswers);
        var sending = connection.Run(cancellation);
        RemoteSession? session = null;
        try
        {
            while (await Receive(socket, options.MaxMessageBytes, cancellation) is { } text)
            {
                session = await Read(text, id, connection, session, sessions);
            }

            await Close(socket, WebSocketCloseStatus.NormalClosure, string.Empty, cancellation);
        }
        catch (MessageTooBigException)
        {
            await Close(socket, WebSocketCloseStatus.MessageTooBig, "message too big", cancellation);
        }
        catch (RemoteSessionLimitException)
        {
            sessions.Logger.LogWarning("A new remote session was refused: there are {Count} already.", sessions.Count);
            await Close(socket, (WebSocketCloseStatus)1013, "try again later", cancellation);
        }
        catch (Exception caught) when (caught is WebSocketException or IOException or OperationCanceledException)
        {
            // the client went away
        }
        finally
        {
            connection.Complete();
            if (session is { IsReleased: false } open)
            {
                try
                {
                    await open.Dispatcher.InvokeAsync(() => open.Closed(connection));
                }
                catch (ObjectDisposedException)
                {
                    // released meanwhile
                }
            }

            await sending;
        }
    }

    private static async Task<RemoteSession?> Read(string text, string id, RemoteConnection connection, RemoteSession? session,
        RemoteSessions sessions)
    {
        var started = Stopwatch.GetTimestamp();
        var failed = true;
        try
        {
            using var document = JsonDocument.Parse(text);
            var request = document.RootElement;
            if (request.ValueKind != JsonValueKind.Object)
            {
                return session;
            }

            if (session is null or { IsReleased: true })
            {
                session = sessions.Find(id);
            }

            if (session is null)
            {
                if (!RemoteMessages.IsAcceptedHandshake(request))
                {
                    connection.Send(RemoteMessages.Refusal(RemoteMessages.RequestId(request)));
                    failed = false;
                    return null;
                }

                session = await sessions.GetOrCreate(id, RemoteMessages.Path(request));
            }

            var reading = session;
            await reading.Dispatcher.InvokeAsync(() => reading.Receive(connection, request));
            failed = false;
            return session;
        }
        catch (JsonException)
        {
            sessions.Logger.LogWarning("A client message that is not JSON was ignored.");
            return session;
        }
        catch (Exception caught) when (caught is not (RemoteSessionLimitException or OperationCanceledException or WebSocketException or IOException))
        {
            sessions.Logger.LogError(caught, "A client message failed.");
            return session;
        }
        finally
        {
            sessions.Metrics.Message(Stopwatch.GetElapsedTime(started), failed);
        }
    }

    // A whole text message, or null when the client closed.
    private static async Task<string?> Receive(WebSocket socket, int maxBytes, CancellationToken cancellation)
    {
        var buffer = new ArrayBufferWriter<byte>();
        while (true)
        {
            var result = await socket.ReceiveAsync(buffer.GetMemory(4096), cancellation);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return null;
            }

            buffer.Advance(result.Count);
            if (buffer.WrittenCount > maxBytes)
            {
                throw new MessageTooBigException();
            }

            if (result.EndOfMessage)
            {
                return result.MessageType == WebSocketMessageType.Text ? Encoding.UTF8.GetString(buffer.WrittenSpan) : string.Empty;
            }
        }
    }

    private static async Task Close(WebSocket socket, WebSocketCloseStatus status, string reason, CancellationToken cancellation)
    {
        if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            try
            {
                await socket.CloseAsync(status, reason, cancellation);
            }
            catch (Exception caught) when (caught is WebSocketException or IOException or OperationCanceledException)
            {
            }
        }
    }

    private sealed class MessageTooBigException : Exception;
}
