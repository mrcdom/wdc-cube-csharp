namespace Wdc.Generators;

/// <summary>
/// The part of a generated file written by hand, between two marks inside the type. It is copied as it is into the next
/// generation; a file that cannot be read that way is never written over.
/// </summary>
internal static class CustomAreas
{
    public const string Open = "// <custom-code>";
    public const string Close = "// </custom-code>";

    /// <summary>The lines between the marks of an existing file, or none.</summary>
    public static IReadOnlyList<string> Read(string path, string? existing, string headerStart)
    {
        if (existing is null)
        {
            return [];
        }

        var lines = existing.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (!lines[0].StartsWith(headerStart, StringComparison.Ordinal))
        {
            throw new ModelException($"{path} was not generated: move or delete it before generating.");
        }

        var open = Marks(lines, Open);
        var close = Marks(lines, Close);
        if (open.Count != 1 || close.Count != 1 || close[0] < open[0])
        {
            throw new ModelException(
                $"{path} must have one '{Open}' followed by one '{Close}': restore the marks so that no code is lost.");
        }

        return lines[(open[0] + 1)..close[0]];
    }

    private static List<int> Marks(string[] lines, string mark) =>
        [.. Enumerable.Range(0, lines.Length).Where(i => lines[i].Trim() == mark)];
}
