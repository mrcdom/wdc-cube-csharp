using System.Runtime.CompilerServices;

namespace Wdc.Cube.Remote.Conformance;

/// <summary>
/// Where the conformance application's description and fixtures are: the metadata of its scopes (the vids and fields
/// the shared fixtures expect), from which its wires are generated, and the fixtures of each side.
/// </summary>
public static class ConformanceScopes
{
    /// <summary>The metadata folder of the scopes, in this project's folder.</summary>
    public static string Metadata() => Path.Combine(Folder(), "Metadata");

    /// <summary>The fixtures of <paramref name="side"/> (<c>host</c> or <c>client</c>), as copied next to the tests.</summary>
    public static IReadOnlyList<string> Fixtures(string side) =>
        [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Fixtures", side), "*.json").Order(StringComparer.Ordinal)];

    // This file's folder: the compiler fills in the path here, where the call is.
    private static string Folder([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;
}
