namespace Wdc.Generators;

/// <summary>What every generated file shares: the header, the imports, and how the files are written.</summary>
internal static class CodeFiles
{
    /// <summary>How the first line of a generated file starts: a file that does not is never written over.</summary>
    public const string HeaderStart = "// Generated from ";

    public static string Header(string source) =>
        $"{HeaderStart}{source}: change the description there.\n// In this file, only the custom area is kept.";

    /// <summary>What the custom area of <paramref name="path"/> holds now.</summary>
    public static IReadOnlyList<string> Kept(string path, Func<string, string?> read) =>
        CustomAreas.Read(path, read(path), HeaderStart);

    /// <summary>The header, the imports (System first, then by name, without those already in reach) and the namespace.</summary>
    public static CodeText Start(string header, IEnumerable<string> usings, string @namespace)
    {
        var code = new CodeText().Line(header);
        var needed = usings
            .Distinct(StringComparer.Ordinal)
            .Where(u => u != @namespace && !@namespace.StartsWith(u + ".", StringComparison.Ordinal))
            .OrderBy(u => u == "System" || u.StartsWith("System.", StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(u => u, StringComparer.OrdinalIgnoreCase)
            .ToList();
        foreach (var u in needed)
        {
            code.Line($"using {u};");
        }

        if (needed.Count > 0)
        {
            code.Line();
        }

        return code.Line($"namespace {@namespace};").Line();
    }

    /// <summary>Writes the files that changed, and returns their paths.</summary>
    public static IReadOnlyList<string> Write(IReadOnlyList<GeneratedFile> files)
    {
        var written = new List<string>();
        foreach (var file in files)
        {
            if (File.Exists(file.Path) && File.ReadAllText(file.Path).Replace("\r\n", "\n", StringComparison.Ordinal) == file.Content)
            {
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file.Path))!);
            File.WriteAllText(file.Path, file.Content);
            written.Add(file.Path);
        }

        return written;
    }
}
