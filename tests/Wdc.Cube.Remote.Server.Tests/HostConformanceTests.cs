using System.Text.Json.Nodes;

namespace Wdc.Cube.Remote.Server.Tests;

/// <summary>The shared host fixtures of the bridge protocol, each on a new session of the conformance application.</summary>
public sealed class HostConformanceTests
{
    public static TheoryData<string> Fixtures() =>
        [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Conformance", "host"), "*.json").Select(f => Path.GetFileName(f)).Order()];

    [Theory]
    [MemberData(nameof(Fixtures))]
    public async Task TheHost_AnswersAsTheFixtureSays(string fixture)
    {
        var steps = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Conformance", "host", fixture)))!["steps"]!.AsArray();
        await using var host = await RemoteTestHost.Start();
        await using var client = await host.Connect(host.NewSessionId());
        var matcher = new FixtureMatcher();

        for (var i = 0; i < steps.Count; i++)
        {
            var step = steps[i]!.AsObject();
            await client.Send(matcher.Fill(step["send"])!);
            if (step["expect"] is { } expected)
            {
                var answer = await client.Receive();
                Assert.True(answer is not null, $"{fixture}, step {i + 1}: no answer");
                var problems = matcher.Match(expected, answer);
                Assert.True(problems.Count == 0, $"{fixture}, step {i + 1}: {string.Join("; ", problems)}\n{answer.ToJsonString()}");
            }
            else if (step["expectNothing"] is not null)
            {
                var answer = await client.Receive(TimeSpan.FromMilliseconds(300));
                Assert.True(answer is null, $"{fixture}, step {i + 1}: unexpected {answer?.ToJsonString()}");
            }
        }
    }
}
