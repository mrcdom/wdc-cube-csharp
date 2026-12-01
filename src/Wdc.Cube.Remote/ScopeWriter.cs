using System.Globalization;
using System.Text.Json;

namespace Wdc.Cube.Remote;

/// <summary>
/// Writes the fields of a scope into the JSON object of its view, by the rules of the wire: a missing value (null, or
/// text with nothing but blanks) is left out, and the client reads it as its default; a child scope goes out as the id
/// of its view (<c>&lt;name&gt;ViewId</c>), a list of them as the ids (<c>&lt;name&gt;ViewIds</c>, empty included).
/// </summary>
public sealed class ScopeWriter
{
    private readonly Utf8JsonWriter _json;
    private readonly Func<Scope, string> _viewIdOf;

    /// <param name="json">Where the fields go, inside an object already open.</param>
    /// <param name="viewIdOf">The id of the view of a child scope (made when the child has none yet).</param>
    public ScopeWriter(Utf8JsonWriter json, Func<Scope, string> viewIdOf)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(viewIdOf);
        _json = json;
        _viewIdOf = viewIdOf;
    }

    /// <summary>Writes a 32-bit integer; null writes nothing.</summary>
    public ScopeWriter Int32(string name, int? value)
    {
        if (value is { } number)
        {
            _json.WriteNumber(name, number);
        }

        return this;
    }

    /// <summary>Writes a 64-bit integer; null writes nothing.</summary>
    public ScopeWriter Int64(string name, long? value)
    {
        if (value is { } number)
        {
            _json.WriteNumber(name, number);
        }

        return this;
    }

    /// <summary>Writes a double-precision number; null writes nothing.</summary>
    public ScopeWriter Double(string name, double? value)
    {
        if (value is { } number)
        {
            _json.WriteNumber(name, number);
        }

        return this;
    }

    /// <summary>Writes a decimal number; null writes nothing.</summary>
    public ScopeWriter Decimal(string name, decimal? value)
    {
        if (value is { } number)
        {
            _json.WriteNumber(name, number);
        }

        return this;
    }

    /// <summary>Writes a flag; null writes nothing.</summary>
    public ScopeWriter Boolean(string name, bool? value)
    {
        if (value is { } flag)
        {
            _json.WriteBoolean(name, flag);
        }

        return this;
    }

    /// <summary>Text; text with nothing but blanks is left out, as a missing one.</summary>
    public ScopeWriter Text(string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            _json.WriteString(name, value);
        }

        return this;
    }

    /// <summary>An instant, as ISO 8601 text with its offset.</summary>
    public ScopeWriter Instant(string name, DateTimeOffset? value)
    {
        if (value is { } instant)
        {
            _json.WriteString(name, instant.ToString("O", CultureInfo.InvariantCulture));
        }

        return this;
    }

    /// <summary>A date, as <c>yyyy-MM-dd</c>.</summary>
    public ScopeWriter Date(string name, DateOnly? value)
    {
        if (value is { } date)
        {
            _json.WriteString(name, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        return this;
    }

    /// <summary>An enum value, by its name.</summary>
    public ScopeWriter Enum<TEnum>(string name, TEnum? value)
        where TEnum : struct, System.Enum
    {
        if (value is { } member)
        {
            _json.WriteString(name, member.ToString());
        }

        return this;
    }

    /// <summary>A message: <c>{"key": …, "args": {…}}</c>, each argument a text or a message.</summary>
    public ScopeWriter Message(string name, Message? value)
    {
        if (value is not null)
        {
            _json.WritePropertyName(name);
            WriteMessage(value);
        }

        return this;
    }

    /// <summary>The view of a child scope: <c>&lt;name&gt;ViewId</c>.</summary>
    public ScopeWriter View(string name, Scope? scope)
    {
        if (scope is not null)
        {
            _json.WriteString(name + "ViewId", _viewIdOf(scope));
        }

        return this;
    }

    /// <summary>The views of a list of child scopes: <c>&lt;name&gt;ViewIds</c>, always written.</summary>
    public ScopeWriter Views<TScope>(string name, IEnumerable<TScope> scopes)
        where TScope : Scope
    {
        ArgumentNullException.ThrowIfNull(scopes);
        _json.WriteStartArray(name + "ViewIds");
        foreach (var scope in scopes)
        {
            _json.WriteStringValue(_viewIdOf(scope));
        }

        _json.WriteEndArray();
        return this;
    }

    /// <summary>A value with fields of its own (a record), as an object that <paramref name="write"/> fills.</summary>
    public ScopeWriter Value<T>(string name, T? value, Action<ScopeWriter, T> write)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(write);
        if (value is not null)
        {
            _json.WriteStartObject(name);
            write(this, value);
            _json.WriteEndObject();
        }

        return this;
    }

    /// <summary>A list of values with fields of their own, always written.</summary>
    public ScopeWriter Values<T>(string name, IEnumerable<T> values, Action<ScopeWriter, T> write)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(write);
        _json.WriteStartArray(name);
        foreach (var value in values)
        {
            _json.WriteStartObject();
            write(this, value);
            _json.WriteEndObject();
        }

        _json.WriteEndArray();
        return this;
    }

    /// <summary>A list of texts, always written.</summary>
    public ScopeWriter Texts(string name, IEnumerable<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        _json.WriteStartArray(name);
        foreach (var value in values)
        {
            _json.WriteStringValue(value);
        }

        _json.WriteEndArray();
        return this;
    }

    /// <summary>A list of messages, always written.</summary>
    public ScopeWriter Messages(string name, IEnumerable<Message> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        _json.WriteStartArray(name);
        foreach (var value in values)
        {
            WriteMessage(value);
        }

        _json.WriteEndArray();
        return this;
    }

    private void WriteMessage(Message message)
    {
        _json.WriteStartObject();
        _json.WriteString("key", message.Key);
        if (message.Args.Count > 0)
        {
            _json.WriteStartObject("args");
            foreach (var (name, value) in message.Args)
            {
                if (value is Message inner)
                {
                    _json.WritePropertyName(name);
                    WriteMessage(inner);
                }
                else
                {
                    _json.WriteString(name, (string)value);
                }
            }

            _json.WriteEndObject();
        }

        _json.WriteEndObject();
    }
}
