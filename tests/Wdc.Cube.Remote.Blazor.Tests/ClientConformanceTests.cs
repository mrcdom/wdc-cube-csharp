using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Wdc.Cube.Remote.Conformance;

namespace Wdc.Cube.Remote.Blazor.Tests;

/// <summary>The shared client fixtures of the bridge protocol, each on a new client of the conformance application.</summary>
public sealed class ClientConformanceTests
{
    public static TheoryData<string> Fixtures() => [.. ConformanceScopes.Fixtures("client").Select(f => Path.GetFileName(f))];

    [Theory]
    [MemberData(nameof(Fixtures))]
    public async Task TheClient_BehavesAsTheFixtureSays(string fixture)
    {
        var steps = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "client", fixture)))!["steps"]!.AsArray();
        ClientHarness? harness = null;
        var matcher = new FixtureMatcher();
        try
        {
            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i]!.AsObject();
                var at = $"{fixture}, step {i + 1}";
                var (kind, value) = step.Single();
                switch (kind)
                {
                    case "start":
                        harness = new ClientHarness((string?)value!["hash"] ?? string.Empty);
                        matcher.ServerKey = () => harness.Host.Handshake(harness.ClientKey!);
                        await harness.Start();
                        break;
                    case "expectSent":
                        var sent = await harness!.NextSent();
                        Assert.True(sent is not null, $"{at}: nothing sent");
                        Assert.True(matcher.Match(value, sent) is { Count: 0 } problems, $"{at}: {Problems(matcher, value, sent)}");
                        break;
                    case "expectNothingSent":
                        var unexpected = await harness!.NextSent(TimeSpan.FromMilliseconds(300));
                        Assert.True(unexpected is null, $"{at}: sent {unexpected?.ToJsonString()}");
                        break;
                    case "receive":
                        harness!.Socket.Deliver(matcher.Fill(value)!.ToJsonString());
                        break;
                    case "setField":
                        var (vsid, name, field) = ((string)value!["vsid"]!, (string)value["name"]!, (string)value["value"]!);
                        await harness!.On(() => harness.Client.SetField(vsid, name, field));
                        break;
                    case "fire":
                        var (view, code) = ((string)value!["vsid"]!, (int)value["event"]!);
                        await harness!.Dispatcher.InvokeAsync(() => harness.Client.Submit(view, code));
                        break;
                    case "expectScope":
                        var id = (string)value!["vsid"]!;
                        await Eventually(at, async () => matcher.Match(value["scope"], await ScopeOf(harness!, id)));
                        break;
                    case "expectNoView":
                        await Eventually(at, async () => await harness!.On(() => harness.Client.Find((string)value!)) is null ? [] : ["the view is there"]);
                        break;
                    case "expectOutdated":
                        await Eventually(at, async () => await harness!.On(() => harness.Client.State) == RemoteClientState.Outdated ? [] : ["not outdated"]);
                        break;
                    default:
                        throw new InvalidOperationException($"{at}: unknown step {kind}");
                }
            }
        }
        finally
        {
            if (harness is not null)
            {
                await harness.DisposeAsync();
            }
        }
    }

    private static string Problems(FixtureMatcher matcher, JsonNode? expected, JsonNode? actual) =>
        string.Join("; ", new FixtureMatcher().Match(expected, actual)) + " in " + actual?.ToJsonString();

    // The client's scope of a view, written back as the host would write it.
    private static Task<JsonNode?> ScopeOf(ClientHarness harness, string id) => harness.On(() =>
    {
        if (harness.Client.Find(id) is not { } view)
        {
            return (JsonNode?)null;
        }

        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            view.Wire.Write(view.Scope, new ScopeWriter(json, s => harness.Client.IdOf(s) ?? "?"));
            json.WriteEndObject();
        }

        return JsonNode.Parse(Encoding.UTF8.GetString(buffer.ToArray()));
    });

    private static async Task Eventually(string at, Func<Task<List<string>>> check)
    {
        var problems = await check();
        for (var i = 0; i < 100 && problems.Count > 0; i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
            problems = await check();
        }

        Assert.True(problems.Count == 0, $"{at}: {string.Join("; ", problems)}");
    }
}
