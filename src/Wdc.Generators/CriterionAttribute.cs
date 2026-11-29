namespace Wdc.Generators;

/// <summary>
/// The column a criterion filters, when its name does not say it. A criterion named after a field, after a reference
/// plus <c>Id</c>, or after the entity plus <c>Id</c> (its key) needs none.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class CriterionAttribute(string criterion, string column) : Attribute
{
    public string Criterion { get; } = criterion;

    public string Column { get; } = column;
}
