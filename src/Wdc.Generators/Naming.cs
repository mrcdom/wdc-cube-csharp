using System.Text;

namespace Wdc.Generators;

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

    public static string Camel(string name) => char.ToLowerInvariant(name[0]) + name[1..];
}
