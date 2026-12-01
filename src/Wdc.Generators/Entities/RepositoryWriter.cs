namespace Wdc.Generators;

/// <summary>
/// Writes the SQL repository: its <c>Mapping</c> (table, columns, relations, orderings) and the translation of its
/// criteria into conditions on the table.
/// </summary>
/// <remarks>
/// <code>
/// public sealed class PurchaseRepository(Database database)
///     : SqlRepository&lt;Purchase, PurchaseCriteria, long&gt;(database, Mapping), IPurchaseRepository
/// {
///     public static readonly EntityMapping&lt;Purchase&gt; Mapping = EntityMapping.For(Purchase.Model, "purchase", "pu")
///         .Key("id", generated: true)
///         .Reference("user", "user_id", () => UserRepository.Mapping)
///         .Conditions&lt;PurchaseCriteria&gt;(Conditions)
///         .Ordering&lt;PurchaseOrderBy&gt;(order => order switch { ... })
///         .Build();
///
///     private static ISqlFragment? Conditions(PurchaseCriteria criteria, FilterContext context) => Sql.And([ ... ]);
/// }
/// </code>
/// </remarks>
internal sealed class RepositoryWriter(EntityFiles files)
{
    public string Write(EntityDefinition entity, IReadOnlyList<string> kept)
    {
        var name = entity.Name;
        var usings = new[] { "Wdc.Persistence", files.DomainNamespaceOf(entity) };
        var code = files.Start(entity, GeneratedType.Repository, files.Target.Persistence.Namespace, usings);
        code.Line($"public sealed class {name}Repository(Database database)");
        code.Indented(() => code.Line(
            $": SqlRepository<{name}, {name}Criteria, {entity.KeyField!.Type.TypeName}>(database, Mapping), I{name}Repository"));
        code.Line("{");
        code.Indented(() =>
        {
            WriteMapping(code, entity);
            code.Line();
            WriteConditions(code, entity);
            code.Line();
            code.CustomArea(kept);
        });
        code.Line("}");
        return code.ToString();
    }

    // The mapping is one chain of calls. It starts on the declaration's line when that fits; otherwise the chain starts
    // on the next line, and its calls go one level further in.
    private static void WriteMapping(CodeText code, EntityDefinition entity)
    {
        code.Doc(entity.MappingDoc);
        var declaration = $"public static readonly EntityMapping<{entity.Name}> Mapping = ";
        var start = $"EntityMapping.For({entity.Name}.Model, \"{entity.Table}\", \"{entity.Alias}\")";
        if (code.Fits(declaration + start))
        {
            code.Line(declaration + start);
            code.Indented(() => WriteMappingCalls(code, entity));
            return;
        }

        code.Line(declaration.TrimEnd());
        code.Indented(() =>
        {
            code.Line(start);
            code.Indented(() => WriteMappingCalls(code, entity));
        });
    }

    private static void WriteMappingCalls(CodeText code, EntityDefinition entity)
    {
        foreach (var member in entity.Members)
        {
            code.Line(MappingCall(member));
        }

        code.Line($".Conditions<{entity.Name}Criteria>(Conditions)");
        WriteOrderings(code, entity);
        code.Line(".Build();");
    }

    private static string MappingCall(Member member)
    {
        var field = Naming.Camel(member.Name);
        return member switch
        {
            KeyMember key => key.Generated ? $".Key(\"{key.Column}\", generated: true)" : $".Key(\"{key.Column}\")",
            ScalarMember scalar when scalar.Column == field => $".Column(\"{field}\")",
            ScalarMember scalar => $".Column(\"{field}\", \"{scalar.Column}\")",
            ReferenceMember reference => $".Reference(\"{field}\", \"{reference.Column}\", () => {reference.Target}Repository.Mapping)",
            CollectionMember collection => $".Collection(\"{field}\", \"{collection.Column}\", () => {collection.Target}Repository.Mapping"
                                           + (collection.CascadeDelete ? ", cascadeDelete: true)" : ")"),
            _ => throw new ModelException($"Unknown member {member.Name}."),
        };
    }

    // A switch over the orderings: the default one (the first) is the discard arm, so an ordering not asked for sorts
    // as the default.
    private static void WriteOrderings(CodeText code, EntityDefinition entity)
    {
        var orderBy = $"{entity.Name}OrderBy";
        code.Line($".Ordering<{orderBy}>(order => order switch");
        code.Line("{");
        code.Indented(() =>
        {
            foreach (var ordering in entity.Orderings.Skip(1))
            {
                code.Line($"{orderBy}.{ordering.Name} => {SortSpecs(entity, ordering)},");
            }

            var byDefault = entity.Orderings[0];
            code.Line($"_ => {SortSpecs(entity, byDefault)}, // {byDefault.Name}");
        });
        code.Line("})");
    }

    private static string SortSpecs(EntityDefinition entity, OrderingMember ordering)
    {
        var specs = ordering.Columns.Select(column =>
            $"SortSpec.{(column.Descending ? "Desc" : "Asc")}(\"{DomainModel.ColumnOf(entity, column.Field)}\")");
        return $"[{string.Join(", ", specs)}]";
    }

    // Each filter over a field becomes the translation of its column; a custom filter calls the condition written by
    // hand in the custom area. The alternative groups (AnyOf) go through the same conditions.
    private static void WriteConditions(CodeText code, EntityDefinition entity)
    {
        var criteria = $"{entity.Name}Criteria";
        code.Doc($"The criteria of {entity.Name} as SQL conditions on its table.");
        code.Line($"private static ISqlFragment? Conditions({criteria} criteria, FilterContext context) => Sql.And([");
        code.Indented(() =>
        {
            foreach (var filter in entity.Filters)
            {
                code.Line(filter.On is { } field
                    ? $"context.Translate(\"{DomainModel.ColumnOf(entity, field)}\", criteria.{filter.Name}),"
                    : $"{filter.Name}Condition(criteria, context), // not a column: written in the custom area");
            }

            code.Line("context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),");
        });
        code.Line("]);");
    }
}
