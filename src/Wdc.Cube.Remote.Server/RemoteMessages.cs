using System.Text.Json;

namespace Wdc.Cube.Remote.Server;

/// <summary>What the host reads in a client message before a session reads the rest, and the refusal it answers.</summary>
internal static class RemoteMessages
{
    /// <summary>The client's key, when the message is a handshake.</summary>
    public static string? ClientKey(JsonElement request) =>
        request.TryGetProperty("clientKey", out var key) && key.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(key.GetString())
            ? key.GetString()
            : null;

    /// <summary>Whether the handshake names a version this host speaks.</summary>
    public static bool SpeaksOurVersion(JsonElement request) =>
        request.TryGetProperty("protocol", out var version) && version.TryGetInt32(out var number) && RemoteProtocol.Versions.Contains(number);

    /// <summary>Whether a session can start with this message: a handshake in a version this host speaks.</summary>
    public static bool IsAcceptedHandshake(JsonElement request) => ClientKey(request) is not null && SpeaksOurVersion(request);

    public static long RequestId(JsonElement request) =>
        request.TryGetProperty("requestId", out var id) && id.TryGetInt64(out var number) ? number : -1;

    /// <summary>The page's address the handshake carries.</summary>
    public static string? Path(JsonElement request) =>
        request.TryGetProperty("path", out var path) && path.ValueKind == JsonValueKind.String ? path.GetString() : null;

    /// <summary>The answer to a client the host cannot talk to: the versions it speaks. Nothing in its message is read.</summary>
    public static string Refusal(long requestId) =>
        $$"""{"requestId":{{requestId}},"error":"{{RemoteProtocol.Unsupported}}","protocols":[{{string.Join(',', RemoteProtocol.Versions)}}]}""";
}
