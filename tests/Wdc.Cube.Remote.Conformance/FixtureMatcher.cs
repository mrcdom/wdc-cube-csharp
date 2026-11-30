using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Wdc.Cube.Remote.Conformance;

/// <summary>
/// The matching rules of the shared fixtures: an expected object names only the fields it checks (<c>$absent</c>: not
/// there); <c>$any</c>, <c>$string</c>, <c>$number</c>; <c>$capture:name</c> keeps a value that <c>${name}</c> stands for
/// later; arrays element by element, but <c>scopes</c> by id and <c>releasedViews</c> as a set.
/// </summary>
public sealed partial class FixtureMatcher
{
    private readonly Dictionary<string, JsonNode?> _captured = new(StringComparer.Ordinal);

    /// <summary>
    /// <paramref name="template"/> with each <c>${name}</c> replaced (in keys, values and inside strings), and each
    /// <c>$clientKey</c> by a new P-256 public key.
    /// </summary>
    public JsonNode? Fill(JsonNode? template) => template switch
    {
        JsonObject obj => new JsonObject(obj.Select(p => KeyValuePair.Create(Text(p.Key), Fill(p.Value)))),
        JsonArray array => new JsonArray([.. array.Select(Fill)]),
        JsonValue value when value.TryGetValue<string>(out var text) => text == "$clientKey" ? NewPublicKey() : text == "$serverKey" ? ServerKey?.Invoke() : Value(text),
        _ => template?.DeepClone(),
    };

    /// <summary>What stands for <c>$serverKey</c> in what a client fixture receives: the host's key of the handshake.</summary>
    public Func<string>? ServerKey { get; set; }

    /// <summary>A new P-256 public key, Base64 SubjectPublicKeyInfo.</summary>
    public static string NewPublicKey()
    {
        using var key = System.Security.Cryptography.ECDiffieHellman.Create(System.Security.Cryptography.ECCurve.NamedCurves.nistP256);
        return Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
    }

    /// <summary>The differences between <paramref name="expected"/> and <paramref name="actual"/>; empty when they match.</summary>
    public List<string> Match(JsonNode? expected, JsonNode? actual, string path = "$")
    {
        var problems = new List<string>();
        Compare(expected, actual, path, problems);
        return problems;
    }

    private void Compare(JsonNode? expected, JsonNode? actual, string path, List<string> problems)
    {
        switch (expected)
        {
            case JsonValue value when value.TryGetValue<string>(out var text) && text.StartsWith('$') && !text.StartsWith("${", StringComparison.Ordinal):
                Special(text, actual, path, problems);
                break;
            case JsonObject obj:
                if (actual is not JsonObject other)
                {
                    problems.Add($"{path}: expected an object, got {actual?.ToJsonString() ?? "nothing"}");
                    return;
                }

                foreach (var (rawKey, value) in obj)
                {
                    var key = Text(rawKey);
                    var present = other.TryGetPropertyValue(key, out var field);
                    if (value is JsonValue absent && absent.TryGetValue<string>(out var marker) && marker == "$absent")
                    {
                        if (present)
                        {
                            problems.Add($"{path}.{key}: expected absent, got {field?.ToJsonString()}");
                        }
                    }
                    else if (!present)
                    {
                        problems.Add($"{path}.{key}: missing");
                    }
                    else if (key == "scopes" && value is JsonArray scopes)
                    {
                        Scopes(scopes, field, $"{path}.{key}", problems);
                    }
                    else if (key == "releasedViews" && value is JsonArray released)
                    {
                        AsSet(released, field, $"{path}.{key}", problems);
                    }
                    else
                    {
                        Compare(value, field, $"{path}.{key}", problems);
                    }
                }

                break;
            case JsonArray array:
                if (actual is not JsonArray items || items.Count != array.Count)
                {
                    problems.Add($"{path}: expected {array.Count} elements, got {actual?.ToJsonString() ?? "nothing"}");
                    return;
                }

                for (var i = 0; i < array.Count; i++)
                {
                    Compare(array[i], items[i], $"{path}[{i}]", problems);
                }

                break;
            default:
                var wanted = Fill(expected);
                if (!JsonNode.DeepEquals(wanted, actual))
                {
                    problems.Add($"{path}: expected {wanted?.ToJsonString()}, got {actual?.ToJsonString() ?? "nothing"}");
                }

                break;
        }
    }

    private void Special(string marker, JsonNode? actual, string path, List<string> problems)
    {
        var ok = marker switch
        {
            "$any" => actual is not null,
            "$string" => actual is JsonValue s && s.TryGetValue<string>(out _),
            "$number" => actual is JsonValue n && n.TryGetValue<double>(out _),
            _ when marker.StartsWith("$capture:", StringComparison.Ordinal) => Capture(marker["$capture:".Length..], actual),
            _ => throw new InvalidOperationException($"Unknown marker {marker}"),
        };
        if (!ok)
        {
            problems.Add($"{path}: expected {marker}, got {actual?.ToJsonString() ?? "nothing"}");
        }
    }

    private bool Capture(string name, JsonNode? actual)
    {
        _captured[name] = actual?.DeepClone();
        return actual is not null;
    }

    // Each expected scope against the actual one with the same id, in order (an id may use a capture made before it).
    private void Scopes(JsonArray expected, JsonNode? actual, string path, List<string> problems)
    {
        if (actual is not JsonArray scopes || scopes.Count != expected.Count)
        {
            problems.Add($"{path}: expected {expected.Count} scopes, got {actual?.ToJsonString() ?? "nothing"}");
            return;
        }

        foreach (var scope in expected.OfType<JsonObject>())
        {
            var id = Fill(scope["id"])?.ToJsonString();
            var match = scopes.FirstOrDefault(s => s?["id"]?.ToJsonString() == id);
            if (match is null)
            {
                problems.Add($"{path}: no scope {id} in {actual.ToJsonString()}");
                continue;
            }

            Compare(scope, match, $"{path}[{id}]", problems);
        }
    }

    private void AsSet(JsonArray expected, JsonNode? actual, string path, List<string> problems)
    {
        var wanted = expected.Select(e => Fill(e)?.ToJsonString()).Order(StringComparer.Ordinal);
        var got = (actual as JsonArray)?.Select(e => e?.ToJsonString()).Order(StringComparer.Ordinal);
        if (got is null || !wanted.SequenceEqual(got))
        {
            problems.Add($"{path}: expected the set {expected.ToJsonString()}, got {actual?.ToJsonString() ?? "nothing"}");
        }
    }

    private JsonNode? Value(string text)
    {
        var whole = Placeholder().Match(text);
        if (whole.Success && whole.Length == text.Length)
        {
            return _captured[whole.Groups[1].Value]?.DeepClone(); // the value itself, a number stays a number
        }

        return JsonValue.Create(Text(text));
    }

    private string Text(string text) => Placeholder().Replace(text, m => _captured[m.Groups[1].Value] switch
    {
        JsonValue v when v.TryGetValue<string>(out var s) => s,
        var other => other?.ToJsonString() ?? string.Empty,
    });

    [GeneratedRegex(@"\$\{([A-Za-z0-9_]+)\}")]
    private static partial Regex Placeholder();
}
