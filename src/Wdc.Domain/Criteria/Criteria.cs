using System.Text;

namespace Wdc.Domain;

/// <summary>
/// The filter of one entity: one criterion per filterable field, declared in the constructor.
/// <code>
/// public sealed class ProductCriteria : Criteria&lt;ProductCriteria, Product, ProductOrderBy&gt;
/// {
///     public ProductCriteria()
///     {
///         Id = Comparable(ValueKinds.Int64, "id");
///         Name = Text("name");
///         Price = Comparable(ValueKinds.Decimal, "price");
///     }
///     public ComparableCriterion&lt;ProductCriteria, long?&gt; Id { get; }
///     public TextCriterion&lt;ProductCriteria&gt; Name { get; }
///     public ComparableCriterion&lt;ProductCriteria, decimal?&gt; Price { get; }
/// }
/// </code>
/// Requests on one field combine with AND (or OR after <c>Or()</c>); different fields always combine with AND.
/// </summary>
public abstract class Criteria<TSelf, TEntity> : ICriteria, IProjectionCarrier<TEntity>
    where TSelf : Criteria<TSelf, TEntity>
    where TEntity : class
{
    private readonly List<Criterion> _criterions = [];
    private TSelf[] _anyOf = [];

    /// <summary>The criteria's fields, in the order the constructor declared them.</summary>
    public IReadOnlyList<Criterion> Criterions => _criterions;

    /// <summary>
    /// Whether anything restricts the result: a field with a value or a restriction, or alternative groups that all
    /// filter (one empty group would accept everything).
    /// </summary>
    public bool HasFilter =>
        _criterions.Exists(c => c.IsSet || c.IsRestricted) || (_anyOf.Length > 0 && Array.TrueForAll(_anyOf, g => g.HasFilter));

    /// <inheritdoc cref="ICriteria.AnyOf"/>
    public IReadOnlyList<TSelf> AnyOf => _anyOf;

    IReadOnlyList<ICriteria> ICriteria.AnyOf => _anyOf;

    /// <summary>What to fetch (a bean filled with <see cref="Mark"/> values); the repository's default when null.</summary>
    public TEntity? Projection { get; set; }

    /// <summary>The ordering as it travels on the wire (<c>CHEAPEST_FIRST</c>); null for the repository's default.</summary>
    public virtual string? OrderByName => null;

    /// <summary>The wire names <see cref="SetOrderByName"/> accepts; empty when the criteria has no ordering.</summary>
    public virtual IReadOnlyList<string> AcceptedOrderBy => [];

    private TSelf Self => (TSelf)this;

    /// <summary>Sets <see cref="Projection"/> and returns this criteria, for chaining.</summary>
    public TSelf WithProjection(TEntity? projection)
    {
        Projection = projection;
        return Self;
    }

    /// <summary>Sets the ordering from its wire name; null clears it.</summary>
    /// <exception cref="InvalidRequestException">The name is not one of <see cref="AcceptedOrderBy"/>.</exception>
    public virtual void SetOrderByName(string? name)
    {
        if (name is not null)
        {
            throw new InvalidRequestException($"unknown ordering: '{name}' — {GetType().Name} has none");
        }
    }

    /// <summary>Replaces the alternative groups (none clears them).</summary>
    public TSelf WithAnyOf(params IEnumerable<TSelf> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        var list = groups.ToArray();
        foreach (var group in list)
        {
            ArgumentNullException.ThrowIfNull(group, nameof(groups));
            if (ReferenceEquals(group, this))
            {
                throw new ArgumentException("A criteria cannot be one of its own groups.", nameof(groups));
            }
        }

        _anyOf = list;
        return Self;
    }

    /// <summary>The field with this name, or null.</summary>
    public Criterion? Find(string name) => _criterions.Find(c => c.Name == name);

    /// <summary>The fields in use, the groups and the ordering, for logs and test messages.</summary>
    public override string ToString()
    {
        var parts = _criterions.Where(c => c.IsSet || c.IsRestricted).Select(c => c.ToString()).ToList();
        if (_anyOf.Length > 0)
        {
            parts.Add($"anyOf [{string.Join(" | ", _anyOf.Select(g => g.ToString()))}]");
        }

        if (OrderByName is { } o)
        {
            parts.Add($"orderBy {o}");
        }

        return $"{GetType().Name}({string.Join("; ", parts)})";
    }

    /// <summary>A field compared for identity only.</summary>
    protected Criterion<TSelf, T> Equality<T>(ValueKind<T> kind, string name) => Register(new Criterion<TSelf, T>(Self, name, kind));

    /// <summary>An ordered field.</summary>
    protected ComparableCriterion<TSelf, T> Comparable<T>(ValueKind<T> kind, string name) =>
        Register(new ComparableCriterion<TSelf, T>(Self, name, kind));

    /// <summary>A text field.</summary>
    protected TextCriterion<TSelf> Text(string name) => Register(new TextCriterion<TSelf>(Self, name));

    private TCriterion Register<TCriterion>(TCriterion criterion)
        where TCriterion : Criterion
    {
        if (Find(criterion.Name) is not null)
        {
            throw new ArgumentException($"{GetType().Name} declares '{criterion.Name}' twice.", nameof(criterion));
        }

        _criterions.Add(criterion);
        return criterion;
    }
}

/// <summary>
/// A criteria with a named ordering. The ordering is named by its effect (<c>CheapestFirst</c>), not by columns: the
/// repository turns the name into columns and adds the key as a tie-breaker. On the wire it travels as
/// <c>CHEAPEST_FIRST</c>.
/// </summary>
public abstract class Criteria<TSelf, TEntity, TOrderBy> : Criteria<TSelf, TEntity>
    where TSelf : Criteria<TSelf, TEntity, TOrderBy>
    where TEntity : class
    where TOrderBy : struct, Enum
{
    private static readonly (TOrderBy Value, string Wire)[] s_names =
        [.. Enum.GetValues<TOrderBy>().Select(v => (v, OrderByNames.ToWire(v.ToString())))];

    /// <summary>The ordering asked for; null for the repository's default.</summary>
    public TOrderBy? OrderBy { get; set; }

    /// <inheritdoc/>
    public override string? OrderByName =>
        OrderBy is { } value ? Array.Find(s_names, n => EqualityComparer<TOrderBy>.Default.Equals(n.Value, value)).Wire : null;

    /// <inheritdoc/>
    public override IReadOnlyList<string> AcceptedOrderBy => [.. s_names.Select(n => n.Wire)];

    /// <summary>Sets <see cref="OrderBy"/> and returns this criteria, for chaining.</summary>
    public TSelf WithOrderBy(TOrderBy? orderBy)
    {
        OrderBy = orderBy;
        return (TSelf)this;
    }

    /// <inheritdoc/>
    public override void SetOrderByName(string? name)
    {
        if (name is null)
        {
            OrderBy = null;
            return;
        }

        foreach (var (value, wire) in s_names)
        {
            if (wire == name)
            {
                OrderBy = value;
                return;
            }
        }

        // Unlike an unknown operator, an unknown ordering is refused: dropping it would show a list in some order
        // presented as the order asked for.
        throw new InvalidRequestException($"unknown ordering: '{name}' — accepted: {string.Join(", ", AcceptedOrderBy)}");
    }
}

internal static class OrderByNames
{
    /// <summary><c>CheapestFirst</c> → <c>CHEAPEST_FIRST</c>; <c>NameAToZ</c> → <c>NAME_A_TO_Z</c>.</summary>
    public static string ToWire(string name)
    {
        var sb = new StringBuilder(name.Length + 8);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]))
            {
                sb.Append('_');
            }

            sb.Append(char.ToUpperInvariant(name[i]));
        }

        return sb.ToString();
    }
}
