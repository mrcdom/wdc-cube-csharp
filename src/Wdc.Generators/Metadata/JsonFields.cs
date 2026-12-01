using System.Text.Json;

namespace Wdc.Generators;

/// <summary>
/// The properties of one JSON object of a metadata file, read one by one. Every problem names the file and where in it
/// the property is (<c>entities/Purchase.json: filters[2].match: ...</c>), and <see cref="Done"/> refuses a property
/// nobody read, so a misspelled name is reported instead of ignored.
/// </summary>
internal sealed class JsonFields
{
    private readonly JsonElement _object;
    private readonly HashSet<string> _read = new(StringComparer.Ordinal);

    private JsonFields(JsonElement @object, string file, string path)
    {
        _object = @object;
        File = file;
        Path = path;
    }

    /// <summary>The metadata file, as the messages name it.</summary>
    public string File { get; }

    /// <summary>Where this object is in the file: empty at the top, <c>filters[2]</c> further in.</summary>
    public string Path { get; }

    /// <summary>The object at the top of <paramref name="json"/>.</summary>
    public static JsonFields Root(string file, string json)
    {
        JsonElement root;
        try
        {
            using var document = JsonDocument.Parse(json);
            root = document.RootElement.Clone();
        }
        catch (JsonException e)
        {
            throw new ModelException($"{file}: not valid JSON ({e.Message})");
        }

        return root.ValueKind == JsonValueKind.Object
            ? new JsonFields(root, file, string.Empty)
            : throw new ModelException($"{file}: the file must hold a JSON object.");
    }

    /// <summary>A text that must be there and not be empty.</summary>
    public string Text(string name) =>
        OptionalText(name) ?? throw Error(name, "is missing.");

    /// <summary>A text, or null when the property is absent.</summary>
    public string? OptionalText(string name)
    {
        if (Value(name) is not { } value)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String || value.GetString() is not { Length: > 0 } text)
        {
            throw Error(name, "must be a text that is not empty.");
        }

        return text;
    }

    /// <summary>A whole number that must be there.</summary>
    public int Number(string name)
    {
        var value = Value(name) ?? throw Error(name, "is missing.");
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : throw Error(name, "must be a whole number.");
    }

    /// <summary>A true or false, or <paramref name="absent"/> when the property is not there.</summary>
    public bool Flag(string name, bool absent)
    {
        if (Value(name) is not { } value)
        {
            return absent;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw Error(name, "must be true or false."),
        };
    }

    /// <summary>An object that must be there.</summary>
    public JsonFields Object(string name) => OptionalObject(name) ?? throw Error(name, "is missing.");

    /// <summary>An object, or null when the property is absent.</summary>
    public JsonFields? OptionalObject(string name)
    {
        if (Value(name) is not { } value)
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.Object
            ? new JsonFields(value, File, Inner(name))
            : throw Error(name, "must be an object.");
    }

    /// <summary>The objects of an array; none when the property is absent.</summary>
    public IReadOnlyList<JsonFields> Objects(string name)
    {
        var items = new List<JsonFields>();
        var index = 0;
        foreach (var item in Array(name))
        {
            items.Add(item.ValueKind == JsonValueKind.Object
                ? new JsonFields(item, File, $"{Inner(name)}[{index}]")
                : throw Error($"{name}[{index}]", "must be an object."));
            index++;
        }

        return items;
    }

    /// <summary>The texts of an array; none when the property is absent.</summary>
    public IReadOnlyList<string> Texts(string name)
    {
        var texts = new List<string>();
        var index = 0;
        foreach (var item in Array(name))
        {
            texts.Add(item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } text
                ? text
                : throw Error($"{name}[{index}]", "must be a text that is not empty."));
            index++;
        }

        return texts;
    }

    /// <summary>The names of the properties of this object, each one counted as read.</summary>
    public IReadOnlyList<string> Names()
    {
        var names = _object.EnumerateObject().Select(p => p.Name).ToList();
        _read.UnionWith(names);
        return names;
    }

    /// <summary>Refuses the properties no one read, apart from <paramref name="ignored"/>.</summary>
    public void Done(params string[] ignored)
    {
        foreach (var property in _object.EnumerateObject())
        {
            if (!_read.Contains(property.Name) && !ignored.Contains(property.Name, StringComparer.Ordinal))
            {
                throw Error(property.Name, "is not a property known here.");
            }
        }
    }

    /// <summary>A problem with the property <paramref name="name"/> of this object.</summary>
    public ModelException Error(string name, string problem) => new($"{File}: {Inner(name)} {problem}");

    /// <summary>A problem with this object as a whole.</summary>
    public ModelException Error(string problem) =>
        new(Path.Length == 0 ? $"{File}: {problem}" : $"{File}: {Path}: {problem}");

    private JsonElement? Value(string name)
    {
        _read.Add(name);
        return _object.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null ? value : null;
    }

    private IEnumerable<JsonElement> Array(string name)
    {
        if (Value(name) is not { } value)
        {
            return [];
        }

        return value.ValueKind == JsonValueKind.Array ? value.EnumerateArray() : throw Error(name, "must be an array.");
    }

    private string Inner(string name) => Path.Length == 0 ? name : $"{Path}.{name}";
}
