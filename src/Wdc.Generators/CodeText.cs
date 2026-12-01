using System.Text;

namespace Wdc.Generators;

/// <summary>
/// Writes C# text line by line. Each line gets the indentation of the block it is in, so a writer only says what the
/// line holds and which block it belongs to.
/// </summary>
internal sealed class CodeText
{
    /// <summary>Lines longer than this are broken.</summary>
    public const int Width = 120;

    private const string IndentStep = "    ";

    private readonly StringBuilder _text = new();
    private string _indent = string.Empty;

    /// <summary>A line at the current indentation; an empty one stays empty.</summary>
    public CodeText Line(string line = "") => Raw(line.Length == 0 ? line : _indent + line);

    /// <summary>Whether <paramref name="line"/> fits within <see cref="Width"/> at the current indentation.</summary>
    public bool Fits(string line) => _indent.Length + line.Length <= Width;

    /// <summary><paramref name="declaration"/>, then its body between braces, one level in.</summary>
    public CodeText Block(string declaration, Action body)
    {
        Line(declaration);
        Line("{");
        Indented(body);
        return Line("}");
    }

    /// <summary><c>type : base</c> on one line, or the base on the next one, one level in, when they do not fit together.</summary>
    public CodeText Declaration(string type, string @base)
    {
        if (Fits($"{type} : {@base}"))
        {
            return Line($"{type} : {@base}");
        }

        Line(type);
        return Indented(() => Line($": {@base}"));
    }

    /// <summary>Writes <paramref name="body"/> one level in: a block's body, or the lines that continue a statement.</summary>
    public CodeText Indented(Action body)
    {
        var outer = _indent;
        _indent += IndentStep;
        try
        {
            body();
        }
        finally
        {
            _indent = outer;
        }

        return this;
    }

    /// <summary>A <c>summary</c> comment at the current indentation, on one line when it fits; nothing when null.</summary>
    public CodeText Doc(string? text) => Doc(text, _indent);

    /// <summary>A <c>summary</c> comment at the indentation <paramref name="indent"/>.</summary>
    public CodeText Doc(string? text, string indent)
    {
        if (text is null)
        {
            return this;
        }

        var oneLine = $"{indent}/// <summary>{text}</summary>";
        if (oneLine.Length <= Width)
        {
            return Raw(oneLine);
        }

        Raw($"{indent}/// <summary>");
        var line = new StringBuilder();
        foreach (var word in Words(text))
        {
            if (line.Length > 0 && indent.Length + "/// ".Length + line.Length + 1 + word.Length > Width)
            {
                Raw($"{indent}/// {line}");
                line.Clear();
            }

            line.Append(line.Length > 0 ? " " : string.Empty).Append(word);
        }

        Raw($"{indent}/// {line}");
        return Raw($"{indent}/// </summary>");
    }

    /// <summary>The area kept between generations, with what it held, exactly as it was written.</summary>
    public CodeText CustomArea(IReadOnlyList<string> kept)
    {
        Line(CustomAreas.Open);
        foreach (var line in kept)
        {
            Raw(line);
        }

        return Line(CustomAreas.Close);
    }

    public override string ToString() => _text.ToString();

    private CodeText Raw(string line)
    {
        _text.Append(line).Append('\n');
        return this;
    }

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
