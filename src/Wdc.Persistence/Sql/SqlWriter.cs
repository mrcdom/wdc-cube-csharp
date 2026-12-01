using System.Text;

namespace Wdc.Persistence;

/// <summary>
/// Builds a statement. Values always go as parameters, never into the text. Aliases are numbered per statement, so
/// nested subqueries never collide.
/// </summary>
public sealed class SqlWriter
{
    private readonly StringBuilder _text = new();
    private readonly List<object?> _parameters = [];
    private int _aliases;

    /// <summary>Starts an empty statement for <paramref name="dialect"/>, with tables qualified by <paramref name="schema"/>.</summary>
    public SqlWriter(ISqlDialect dialect, string? schema = null)
    {
        ArgumentNullException.ThrowIfNull(dialect);
        Dialect = dialect;
        Schema = schema;
    }

    /// <summary>The database the statement is for.</summary>
    public ISqlDialect Dialect { get; }

    /// <summary>The schema tables are qualified with, if any.</summary>
    public string? Schema { get; }

    /// <summary>Appends text as it is.</summary>
    public SqlWriter Append(string text)
    {
        _text.Append(text);
        return this;
    }

    /// <summary>Appends a character as it is.</summary>
    public SqlWriter Append(char ch)
    {
        _text.Append(ch);
        return this;
    }

    /// <summary>Appends a name quoted by the dialect.</summary>
    public SqlWriter Identifier(string name) => Append(Dialect.QuoteIdentifier(name));

    /// <summary>A table, qualified with the schema.</summary>
    public SqlWriter Table(string name)
    {
        if (Schema is not null)
        {
            Identifier(Schema).Append('.');
        }

        return Identifier(name);
    }

    /// <summary><c>alias.column</c>.</summary>
    public SqlWriter Column(string alias, string column) => Identifier(alias).Append('.').Identifier(column);

    /// <summary>A parameter placeholder for <paramref name="value"/> (already in its database form).</summary>
    public SqlWriter Parameter(object? value)
    {
        _parameters.Add(value);
        return Append("@p").Append((_parameters.Count - 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>A fresh alias: <c>prefix1</c>, <c>prefix2</c>...</summary>
    public string NextAlias(string prefix) =>
        prefix + (++_aliases).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Writes <paramref name="items"/> separated by <paramref name="separator"/>.</summary>
    public SqlWriter Join<T>(string separator, IEnumerable<T> items, Action<SqlWriter, T> write)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(write);
        var first = true;
        foreach (var item in items)
        {
            if (!first)
            {
                Append(separator);
            }

            write(this, item);
            first = false;
        }

        return this;
    }

    /// <summary>The text and the parameters written so far.</summary>
    public SqlStatement ToStatement() => new(_text.ToString(), [.. _parameters]);

    /// <summary>The text written so far.</summary>
    public override string ToString() => _text.ToString();
}
