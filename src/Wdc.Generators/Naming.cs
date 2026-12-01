using System.Text;

namespace Wdc.Generators;

/// <summary>
/// The names of the metadata and their C# forms. The metadata writes members as they travel (<c>buyDate</c>), types in
/// Pascal case (<c>PurchaseItem</c>) and orderings as on the wire (<c>MOST_RECENT_FIRST</c>).
/// </summary>
internal static class Naming
{
    /// <summary><c>amountBefore</c> and <c>AmountBefore</c> become <c>amount_before</c>.</summary>
    public static string Snake(string name)
    {
        var text = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c) && i > 0 && (!char.IsUpper(name[i - 1]) || (i + 1 < name.Length && char.IsLower(name[i + 1]))))
            {
                text.Append('_');
            }

            text.Append(char.ToLowerInvariant(c));
        }

        return text.ToString();
    }

    /// <summary><c>BuyDate</c> becomes <c>buyDate</c>.</summary>
    public static string Camel(string name) => char.ToLowerInvariant(name[0]) + name[1..];

    /// <summary><c>buyDate</c> becomes <c>BuyDate</c>.</summary>
    public static string Pascal(string name) => char.ToUpperInvariant(name[0]) + name[1..];

    /// <summary><c>MOST_RECENT_FIRST</c> becomes <c>MostRecentFirst</c>.</summary>
    public static string PascalFromWire(string wireName) =>
        string.Concat(wireName.Split('_').Select(word => word[0] + word[1..].ToLowerInvariant()));

    /// <summary><c>MostRecentFirst</c> becomes <c>MOST_RECENT_FIRST</c>, as the criteria send an ordering.</summary>
    public static string Wire(string pascalName)
    {
        var text = new StringBuilder();
        for (var i = 0; i < pascalName.Length; i++)
        {
            if (i > 0 && char.IsUpper(pascalName[i]))
            {
                text.Append('_');
            }

            text.Append(char.ToUpperInvariant(pascalName[i]));
        }

        return text.ToString();
    }

    /// <summary>Whether <paramref name="name"/> is in camel case: a lower-case letter, then letters and digits.</summary>
    public static bool IsCamel(string name) =>
        name.Length > 0 && char.IsAsciiLetterLower(name[0]) && name.All(char.IsAsciiLetterOrDigit);

    /// <summary>Whether <paramref name="name"/> is in Pascal case: an upper-case letter, then letters and digits.</summary>
    public static bool IsPascal(string name) =>
        name.Length > 0 && char.IsAsciiLetterUpper(name[0]) && name.All(char.IsAsciiLetterOrDigit);

    /// <summary>Whether <paramref name="name"/> is a wire name: upper-case words of letters and digits joined by <c>_</c>.</summary>
    public static bool IsWire(string name) =>
        name.Split('_').All(word => word.Length > 0 && char.IsAsciiLetterUpper(word[0])
                                    && word.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c)));
}
