namespace Wdc.Generators;

/// <summary>
/// Writes the criteria class: one criterion per filter, made in the constructor with its name on the wire.
/// </summary>
/// <remarks>
/// <code>
/// public sealed class PurchaseCriteria : Criteria&lt;PurchaseCriteria, Purchase, PurchaseOrderBy&gt;
/// {
///     public PurchaseCriteria()
///     {
///         BuyDate = Comparable(ValueKinds.Instant, "buyDate");
///     }
///
///     public ComparableCriterion&lt;PurchaseCriteria, DateTimeOffset?&gt; BuyDate { get; }
/// }
/// </code>
/// </remarks>
internal sealed class CriteriaWriter(EntityFiles files)
{
    public string Write(EntityDefinition entity, IReadOnlyList<string> kept)
    {
        var name = $"{entity.Name}Criteria";
        var filters = entity.Filters
            .Select(f => (Filter: f, Type: f.CustomType ?? files.Model.TypeOf(entity, f.On!)))
            .ToList();
        var usings = filters.Select(f => f.Type.Namespace).OfType<string>().Prepend("Wdc.Domain");

        var code = files.Start(entity, GeneratedType.Criteria, files.DomainNamespaceOf(entity), usings);
        code.Declaration($"public sealed class {name}", $"Criteria<{name}, {entity.Name}, {entity.Name}OrderBy>");
        code.Line("{");
        code.Indented(() =>
        {
            code.Block($"public {name}()", () =>
            {
                foreach (var (filter, type) in filters)
                {
                    code.Line($"{filter.Name} = {Creation(filter, type)};");
                }
            });
            foreach (var (filter, type) in filters)
            {
                code.Line();
                code.Doc(filter.Doc);
                code.Line($"public {CriterionType(filter, type, name)} {filter.Name} {{ get; }}");
            }

            code.Line();
            code.CustomArea(kept);
        });
        code.Line("}");
        return code.ToString();
    }

    private static string Creation(FilterMember filter, FieldType type)
    {
        var wire = Naming.Camel(filter.Name);
        return filter.Match switch
        {
            Match.Text => $"Text(\"{wire}\")",
            Match.Comparable => $"Comparable({type.ValueKind}, \"{wire}\")",
            _ => $"Equality({type.ValueKind}, \"{wire}\")",
        };
    }

    private static string CriterionType(FilterMember filter, FieldType type, string criteria) => filter.Match switch
    {
        Match.Text => $"TextCriterion<{criteria}>",
        Match.Comparable => $"ComparableCriterion<{criteria}, {type.TypeName}?>",
        _ => $"Criterion<{criteria}, {type.TypeName}?>",
    };
}
