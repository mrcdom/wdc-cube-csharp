using Wdc.Cube.Remote.Conformance;
using Wdc.Generators;

namespace Wdc.Cube.Remote.Server.Tests;

/// <summary>The wires of the conformance application are those its description writes.</summary>
public sealed class ConformanceWireTests
{
    [Fact]
    public void TheWires_AreInStepWithTheDescription()
    {
        var metadata = ConformanceScopes.Metadata();
        if (Environment.GetEnvironmentVariable("WDC_REGENERATE") == "1")
        {
            CodeGenerator.Write(metadata);
        }

        var files = CodeGenerator.Render(metadata, File.ReadAllText);
        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            Assert.True(File.ReadAllText(file.Path).ReplaceLineEndings("\n") == file.Content,
                $"{file.Path} is out of date: run these tests with WDC_REGENERATE=1.");
        }
    }
}
