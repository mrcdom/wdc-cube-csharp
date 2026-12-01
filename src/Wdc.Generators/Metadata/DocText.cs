using System.Text;

namespace Wdc.Generators;

/// <summary>
/// The documentation texts of the metadata, in a small part of Markdown that every language can render:
/// <c>`code`</c> and <c>[TypeName]</c> (a link to a type or member). Everything else is plain text.
/// </summary>
internal static class DocText
{
    /// <summary>
    /// The text as the content of a C# documentation comment: <c>`code`</c> becomes <c>&lt;c&gt;</c>,
    /// <c>[Name]</c> becomes <c>&lt;see cref="Name"/&gt;</c>, and the XML characters are escaped.
    /// </summary>
    /// <exception cref="FormatException">A <c>`</c> that is never closed.</exception>
    public static string ToCSharp(string markdown)
    {
        var xml = new StringBuilder(markdown.Length + 16);
        var i = 0;
        while (i < markdown.Length)
        {
            var c = markdown[i];
            if (c == '`')
            {
                var end = markdown.IndexOf('`', i + 1);
                if (end < 0)
                {
                    throw new FormatException("a ` is never closed.");
                }

                xml.Append("<c>").Append(Escape(markdown[(i + 1)..end])).Append("</c>");
                i = end + 1;
            }
            else if (c == '[' && LinkEnd(markdown, i) is { } close)
            {
                xml.Append("<see cref=\"").Append(markdown[(i + 1)..close]).Append("\"/>");
                i = close + 1;
            }
            else
            {
                xml.Append(Escape(c.ToString()));
                i++;
            }
        }

        return xml.ToString();
    }

    // The ']' of a link: a name (letters, digits, '_' and '.', starting with a letter) right after the '['. Any other
    // bracket is text.
    private static int? LinkEnd(string text, int open)
    {
        var i = open + 1;
        if (i >= text.Length || !char.IsAsciiLetter(text[i]))
        {
            return null;
        }

        while (i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] is '_' or '.'))
        {
            i++;
        }

        return i < text.Length && text[i] == ']' ? i : null;
    }

    private static string Escape(string text) =>
        text.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);
}
