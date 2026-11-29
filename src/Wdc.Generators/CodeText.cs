using System.Text;

namespace Wdc.Generators;

/// <summary>Writes C# text: indentation, documentation comments and the file around a type.</summary>
internal sealed class CodeText
{
    /// <summary>Lines longer than this are broken.</summary>
    public const int Width = 120;

    private readonly StringBuilder _text = new();

    public CodeText Line(string line = "")
    {
        _text.Append(line).Append('\n');
        return this;
    }

    /// <summary>A <c>summary</c> comment, on one line when it fits.</summary>
    public CodeText Doc(string? text, string indent)
    {
        if (text is null)
        {
            return this;
        }

        var oneLine = $"{indent}/// <summary>{text}</summary>";
        if (oneLine.Length <= Width)
        {
            return Line(oneLine);
        }

        Line($"{indent}/// <summary>");
        var line = new StringBuilder();
        foreach (var word in Words(text))
        {
            if (line.Length > 0 && indent.Length + 4 + line.Length + 1 + word.Length > Width)
            {
                Line($"{indent}/// {line}");
                line.Clear();
            }

            line.Append(line.Length > 0 ? " " : string.Empty).Append(word);
        }

        Line($"{indent}/// {line}");
        return Line($"{indent}/// </summary>");
    }

    /// <summary>The area kept between generations, with what it held.</summary>
    public CodeText CustomArea(IReadOnlyList<string> kept)
    {
        Line($"    {CustomAreas.Open}");
        foreach (var line in kept)
        {
            Line(line);
        }

        return Line($"    {CustomAreas.Close}");
    }

    public override string ToString() => _text.ToString();

    // Words, keeping a tag such as <see cref="X"/> in one piece.
    private static IEnumerable<string> Words(string text)
    {
        var word = new StringBuilder();
        var inTag = false;
        foreach (var c in text)
        {
            if (c == '<')
            {
                inTag = true;
            }
            else if (c == '>')
            {
                inTag = false;
            }

            if (char.IsWhiteSpace(c) && !inTag)
            {
                if (word.Length > 0)
                {
                    yield return word.ToString();
                    word.Clear();
                }
            }
            else
            {
                word.Append(c);
            }
        }

        if (word.Length > 0)
        {
            yield return word.ToString();
        }
    }
}
