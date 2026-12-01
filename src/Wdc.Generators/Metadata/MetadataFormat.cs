namespace Wdc.Generators;

/// <summary>The version of the metadata format, which every file declares in <c>"format"</c>.</summary>
internal static class MetadataFormat
{
    /// <summary>The version this generator reads.</summary>
    public const int Version = 1;

    /// <summary>The languages whose blocks a file may hold; each generator reads its own and leaves the others.</summary>
    public static readonly string[] Languages = ["csharp", "java", "kotlin", "php", "rust", "typescript"];

    /// <summary>Refuses a file of another version.</summary>
    public static void Check(JsonFields file)
    {
        var format = file.Number("format");
        if (format != Version)
        {
            throw file.Error("format", $"is {format}: this generator reads format {Version}.");
        }
    }
}
