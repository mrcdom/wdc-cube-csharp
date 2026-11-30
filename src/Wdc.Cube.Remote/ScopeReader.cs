using System.Globalization;
using System.Text.Json;

namespace Wdc.Cube.Remote;

/// <summary>
/// Reads the fields of a scope from the JSON object of its view (see <see cref="ScopeWriter"/> for the rules). A field
/// that is not there reads as <see langword="null"/>: the reader of each field says its default
/// (<c>json.Int32("quantity") ?? 0</c>).
/// </summary>
public sealed class ScopeReader
{
    private readonly JsonElement _json;
    private readonly Func<string, Scope?> _viewOf;

    /// <param name="json">The object of the view.</param>
    /// <param name="viewOf">The scope of a view, by its id; <see langword="null"/> when the client has no such view.</param>
    public ScopeReader(JsonElement json, Func<string, Scope?> viewOf)
    {
        ArgumentNullException.ThrowIfNull(viewOf);
        _json = json;
        _viewOf = viewOf;
    }

    public int? Int32(string name) => Number(name) is { } number && number.TryGetInt32(out var value) ? value : null;

    public long? Int64(string name) => Number(name) is { } number && number.TryGetInt64(out var value) ? value : null;

    public double? Double(string name) => Number(name) is { } number && number.TryGetDouble(out var value) ? value : null;

    public decimal? Decimal(string name) => Number(name) is { } number && number.TryGetDecimal(out var value) ? value : null;

    public bool? Boolean(string name) => Field(name) switch
    {
        { ValueKind: JsonValueKind.True } => true,
        { ValueKind: JsonValueKind.False } => false,
        _ => null,
    };

    public string? Text(string name) => Field(name) is { ValueKind: JsonValueKind.String } text ? text.GetString() : null;

    public DateTimeOffset? Instant(string name) =>
        DateTimeOffset.TryParse(Text(name), CultureInfo.InvariantCulture, DateTimeStyles.None, out var value) ? value : null;

    public DateOnly? Date(string name) =>
        DateOnly.TryParseExact(Text(name), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
            ? value
            : null;

    /// <summary>An enum value by its name; an unknown name reads as missing.</summary>
    public TEnum? Enum<TEnum>(string name)
        where TEnum : struct, System.Enum =>
        System.Enum.TryParse<TEnum>(Text(name), ignoreCase: false, out var value) ? value : null;

    public Message? Message(string name) => Field(name) is { ValueKind: JsonValueKind.Object } message ? ReadMessage(message) : null;

    /// <summary>The scope of the child view <c>&lt;name&gt;ViewId</c>.</summary>
    public TScope? View<TScope>(string name)
        where TScope : Scope =>
        Field(name + "ViewId") is { ValueKind: JsonValueKind.String } id ? _viewOf(id.GetString()!) as TScope : null;

    /// <summary>The scopes of the child views <c>&lt;name&gt;ViewIds</c>, without those the client does not have.</summary>
    public IReadOnlyList<TScope>? Views<TScope>(string name)
        where TScope : Scope
    {
        if (Field(name + "ViewIds") is not { ValueKind: JsonValueKind.Array } ids)
        {
            return null;
        }

        var scopes = new List<TScope>(ids.GetArrayLength());
        foreach (var id in ids.EnumerateArray())
        {
            if (id.ValueKind == JsonValueKind.String && _viewOf(id.GetString()!) is TScope scope)
            {
                scopes.Add(scope);
            }
        }

        return scopes;
    }

    /// <summary>A value with fields of its own, made by <paramref name="read"/> from its object.</summary>
    public T? Value<T>(string name, Func<ScopeReader, T> read)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(read);
        return Field(name) is { ValueKind: JsonValueKind.Object } value ? read(new ScopeReader(value, _viewOf)) : null;
    }

    /// <summary>A list of values with fields of their own.</summary>
    public IReadOnlyList<T>? Values<T>(string name, Func<ScopeReader, T> read)
    {
        ArgumentNullException.ThrowIfNull(read);
        return Field(name) is { ValueKind: JsonValueKind.Array } items
            ? [.. items.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.Object).Select(i => read(new ScopeReader(i, _viewOf)))]
            : null;
    }

    public IReadOnlyList<string>? Texts(string name) =>
        Field(name) is { ValueKind: JsonValueKind.Array } items
            ? [.. items.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.String).Select(i => i.GetString()!)]
            : null;

    public IReadOnlyList<Message>? Messages(string name) =>
        Field(name) is { ValueKind: JsonValueKind.Array } items
            ? [.. items.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.Object).Select(ReadMessage).OfType<Message>()]
            : null;

    private JsonElement? Field(string name) =>
        _json.ValueKind == JsonValueKind.Object && _json.TryGetProperty(name, out var value) ? value : null;

    private JsonElement? Number(string name) => Field(name) is { ValueKind: JsonValueKind.Number } number ? number : null;

    private static Message? ReadMessage(JsonElement json)
    {
        if (!json.TryGetProperty("key", out var key) || key.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(key.GetString()))
        {
            return null;
        }

        var args = new Dictionary<string, object>(StringComparer.Ordinal);
        if (json.TryGetProperty("args", out var values) && values.ValueKind == JsonValueKind.Object)
        {
            foreach (var arg in values.EnumerateObject())
            {
                object? value = arg.Value.ValueKind switch
                {
                    JsonValueKind.String => arg.Value.GetString(),
                    JsonValueKind.Object => ReadMessage(arg.Value),
                    _ => null,
                };
                if (value is not null)
                {
                    args[arg.Name] = value;
                }
            }
        }

        return new Message(key.GetString()!, args);
    }
}
