namespace Wdc.Generators;

/// <summary>The text of each type of an entity. The output is meant to be read: one declaration per line.</summary>
internal sealed class TypeWriter(DomainModel model, CodeLayout layout, string header)
{
    public string Entity(EntityDefinition entity, IReadOnlyList<string> kept)
    {
        var usings = Usings(entity, GeneratedType.Entity, "Wdc.Domain");
        foreach (var member in entity.Members)
        {
            switch (member)
            {
                case ScalarMember { Type.Namespace: { } ns }:
                    usings.Add(ns);
                    break;
                case ReferenceMember reference:
                    usings.Add(DomainNamespaceOf(model.Find(reference.Target)));
                    break;
                case CollectionMember collection:
                    usings.Add(DomainNamespaceOf(model.Find(collection.Target)));
                    break;
            }
        }

        var name = entity.Name;
        // The initial of the last word of the name: "a" for PurchaseAmendment.
        var item = char.ToLowerInvariant(name[name.AsSpan().LastIndexOfAnyInRange('A', 'Z') is var at && at < 0 ? 0 : at]).ToString();
        var code = Start(usings, DomainNamespaceOf(entity));
        code.Doc(Summary(entity, GeneratedType.Entity), string.Empty);
        code.Line($"public sealed class {name} : IKeyedEntity");
        code.Line("{");
        code.Line($"    public static readonly EntityModel<{name}> Model = EntityModel.For(() => new {name}())");
        foreach (var member in entity.Members)
        {
            var access = $"\"{Naming.Camel(member.Name)}\", {item} => {item}.{member.Name}, ({item}, value) => {item}.{member.Name} = value";
            switch (member)
            {
                case KeyMember key:
                    code.Line($"        .Key({key.Type.ValueKind}, {access})");
                    break;
                case ScalarMember scalar:
                    var projection = scalar.InDefaultProjection ? string.Empty : ", inDefaultProjection: false";
                    code.Line($"        .Field({scalar.Type.ValueKind}, {access}{projection})");
                    break;
                case ReferenceMember reference:
                    Broken(code, $"        .Reference({access}", $"() => {reference.Target}.Model)");
                    break;
                case CollectionMember collection:
                    Broken(code, $"        .Collection({access}",
                        $"() => {collection.Target}.Model, () => new {collection.Target}Criteria())");
                    break;
            }
        }

        code.Line("        .Build();");
        foreach (var member in entity.Members)
        {
            var type = member switch
            {
                ScalarMember scalar => scalar.Type.TypeName,
                ReferenceMember reference => reference.Target,
                CollectionMember collection => $"List<{collection.Target}>",
                _ => throw new ModelException($"Unknown member {member.Name}."),
            };
            code.Line();
            code.Doc(member.Doc, "    ");
            code.Line($"    public {type}? {member.Name} {{ get; set; }}");
        }

        code.Line();
        code.Line($"    object? IKeyedEntity.Key => {entity.KeyField!.Name};");
        code.Line();
        code.CustomArea(kept);
        code.Line("}");
        return code.ToString();
    }

    public string Criteria(EntityDefinition entity, IReadOnlyList<string> kept)
    {
        var usings = Usings(entity, GeneratedType.Criteria, "Wdc.Domain");
        var filters = entity.Filters
            .Select(f => (Filter: f, Type: f.CustomType ?? model.TypeOf(entity, f.On!)))
            .ToList();
        usings.UnionWith(filters.Select(f => f.Type.Namespace).OfType<string>());

        var name = $"{entity.Name}Criteria";
        var code = Start(usings, DomainNamespaceOf(entity));
        code.Doc(Summary(entity, GeneratedType.Criteria), string.Empty);
        var declaration = $"public sealed class {name} : Criteria<{name}, {entity.Name}, {entity.Name}OrderBy>";
        if (declaration.Length <= CodeText.Width)
        {
            code.Line(declaration);
        }
        else
        {
            code.Line($"public sealed class {name}");
            code.Line($"    : Criteria<{name}, {entity.Name}, {entity.Name}OrderBy>");
        }

        code.Line("{");
        code.Line($"    public {name}()");
        code.Line("    {");
        foreach (var (filter, type) in filters)
        {
            var wire = Naming.Camel(filter.Name);
            code.Line(filter.Match switch
            {
                Match.Text => $"        {filter.Name} = Text(\"{wire}\");",
                Match.Comparable => $"        {filter.Name} = Comparable({type.ValueKind}, \"{wire}\");",
                _ => $"        {filter.Name} = Equality({type.ValueKind}, \"{wire}\");",
            });
        }

        code.Line("    }");
        foreach (var (filter, type) in filters)
        {
            var declared = filter.Match switch
            {
                Match.Text => $"TextCriterion<{name}>",
                Match.Comparable => $"ComparableCriterion<{name}, {type.TypeName}?>",
                _ => $"Criterion<{name}, {type.TypeName}?>",
            };
            code.Line();
            code.Doc(filter.Doc, "    ");
            code.Line($"    public {declared} {filter.Name} {{ get; }}");
        }

        code.Line();
        code.CustomArea(kept);
        code.Line("}");
        return code.ToString();
    }

    public string OrderBy(EntityDefinition entity)
    {
        var code = Start(Usings(entity, GeneratedType.OrderBy), DomainNamespaceOf(entity));
        code.Doc(Summary(entity, GeneratedType.OrderBy), string.Empty);
        code.Line($"public enum {entity.Name}OrderBy");
        code.Line("{");
        foreach (var ordering in entity.Orderings)
        {
            code.Line($"    {ordering.Name},");
        }

        code.Line("}");
        return code.ToString();
    }

    public string Contract(EntityDefinition entity, IReadOnlyList<string> kept)
    {
        var code = Start(Usings(entity, GeneratedType.Contract, "Wdc.Domain"), DomainNamespaceOf(entity));
        code.Doc(Summary(entity, GeneratedType.Contract), string.Empty);
        var key = entity.KeyField!.Type.TypeName;
        var declaration = $"public interface I{entity.Name}Repository : IRepository<{entity.Name}, {entity.Name}Criteria, {key}>";
        if (declaration.Length <= CodeText.Width)
        {
            code.Line(declaration);
        }
        else
        {
            code.Line($"public interface I{entity.Name}Repository");
            code.Line($"    : IRepository<{entity.Name}, {entity.Name}Criteria, {key}>");
        }

        code.Line("{");
        code.CustomArea(kept);
        code.Line("}");
        return code.ToString();
    }

    public string Repository(EntityDefinition entity, IReadOnlyList<string> kept)
    {
        var usings = Usings(entity, GeneratedType.Repository, "Wdc.Persistence", DomainNamespaceOf(entity));
        var name = entity.Name;
        var repository = $"{name}Repository";
        var criteria = $"{name}Criteria";
        var orderBy = $"{name}OrderBy";
        var key = entity.KeyField!;

        var code = Start(usings, layout.PersistenceNamespace);
        code.Doc(Summary(entity, GeneratedType.Repository), string.Empty);
        code.Line($"public sealed class {repository}(Database database)");
        code.Line($"    : SqlRepository<{name}, {criteria}, {key.Type.TypeName}>(database, Mapping), I{name}Repository");
        code.Line("{");
        code.Doc(entity.MappingDoc, "    ");
        var start = $"    public static readonly EntityMapping<{name}> Mapping = ";
        var create = $"EntityMapping.For({name}.Model, \"{entity.Table}\", \"{entity.Alias}\")";
        var chain = "        ";
        if (start.Length + create.Length <= CodeText.Width)
        {
            code.Line(start + create);
        }
        else
        {
            code.Line(start.TrimEnd());
            code.Line(chain + create);
            chain += "    ";
        }

        foreach (var member in entity.Members)
        {
            var field = Naming.Camel(member.Name);
            code.Line(chain + member switch
            {
                KeyMember k => $".Key(\"{k.Column}\"{(k.Generated ? ", generated: true" : string.Empty)})",
                ScalarMember s when s.Column == field => $".Column(\"{field}\")",
                ScalarMember s => $".Column(\"{field}\", \"{s.Column}\")",
                ReferenceMember r => $".Reference(\"{field}\", \"{r.Column}\", () => {r.Target}Repository.Mapping)",
                CollectionMember c => $".Collection(\"{field}\", \"{c.Column}\", () => {c.Target}Repository.Mapping"
                                      + (c.CascadeDelete ? ", cascadeDelete: true)" : ")"),
                _ => throw new ModelException($"Unknown member {member.Name}."),
            });
        }

        code.Line($"{chain}.Conditions<{criteria}>(Conditions)");
        code.Line($"{chain}.Ordering<{orderBy}>(order => order switch");
        code.Line(chain + "{");
        foreach (var ordering in entity.Orderings.Skip(1))
        {
            code.Line($"{chain}    {orderBy}.{ordering.Name} => {Sort(entity, ordering)},");
        }

        var first = entity.Orderings[0];
        code.Line($"{chain}    _ => {Sort(entity, first)}, // {first.Name}");
        code.Line(chain + "})");
        code.Line(chain + ".Build();");
        code.Line();
        code.Doc($"The criteria of {name} as SQL conditions on its table.", "    ");
        code.Line($"    private static ISqlFragment? Conditions({criteria} criteria, FilterContext context) => Sql.And([");
        foreach (var filter in entity.Filters)
        {
            code.Line(filter.On is { } on
                ? $"        context.Translate(\"{DomainModel.ColumnOf(entity, on)}\", criteria.{filter.Name}),"
                : $"        {filter.Name}Condition(criteria, context), // not a column: written in the custom area");
        }

        code.Line("        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),");
        code.Line("    ]);");
        code.Line();
        code.CustomArea(kept);
        code.Line("}");
        return code.ToString();
    }

    private static string Sort(EntityDefinition entity, OrderingMember ordering) =>
        "[" + string.Join(", ", ordering.Columns.Select(c =>
            $"SortSpec.{(c.Descending ? "Desc" : "Asc")}(\"{DomainModel.ColumnOf(entity, c.Field)}\")")) + "]";

    // A call whose last arguments go to the next line when it does not fit in one.
    private static void Broken(CodeText code, string start, string rest)
    {
        if (start.Length + 2 + rest.Length <= CodeText.Width)
        {
            code.Line($"{start}, {rest}");
            return;
        }

        code.Line(start + ",");
        code.Line("            " + rest);
    }

    private string DomainNamespaceOf(EntityDefinition entity) => $"{layout.DomainNamespace}.{entity.Group}";

    private static string? Summary(EntityDefinition entity, GeneratedType type) => entity.Docs.GetValueOrDefault(type);

    private static HashSet<string> Usings(EntityDefinition entity, GeneratedType type, params string[] needed)
    {
        var usings = new HashSet<string>(needed, StringComparer.Ordinal);
        if (entity.Usings.TryGetValue(type, out var extra))
        {
            usings.UnionWith(extra);
        }

        return usings;
    }

    // The header, the imports (System first, then by name, without those already in reach) and the namespace.
    private CodeText Start(HashSet<string> usings, string @namespace)
    {
        var code = new CodeText().Line(header);
        var needed = usings
            .Where(u => u != @namespace && !@namespace.StartsWith(u + ".", StringComparison.Ordinal))
            .OrderBy(u => u == "System" || u.StartsWith("System.", StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(u => u, StringComparer.OrdinalIgnoreCase)
            .ToList();
        foreach (var u in needed)
        {
            code.Line($"using {u};");
        }

        if (needed.Count > 0)
        {
            code.Line();
        }

        return code.Line($"namespace {@namespace};").Line();
    }
}
