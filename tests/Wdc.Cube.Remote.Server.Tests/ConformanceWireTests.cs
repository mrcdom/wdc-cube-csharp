using System.Runtime.CompilerServices;

namespace Wdc.Cube.Remote.Server.Tests;

/// <summary>The wires of the conformance application are those its description writes.</summary>
public sealed class ConformanceWireTests
{
    private static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;

    [Fact]
    public void TheWires_AreInStepWithTheDescription()
    {
        var layout = ConformanceScopes.Layout(Folder());
        if (Environment.GetEnvironmentVariable("WDC_REGENERATE") == "1")
        {
            ConformanceScopes.Describe().Write(layout);
        }

        foreach (var file in ConformanceScopes.Describe().Render(layout, File.ReadAllText))
        {
            Assert.True(File.ReadAllText(file.Path).ReplaceLineEndings("\n") == file.Content,
                $"{file.Path} is out of date: run these tests with WDC_REGENERATE=1.");
        }
    }
}
