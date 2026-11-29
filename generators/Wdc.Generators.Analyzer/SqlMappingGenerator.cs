using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Wdc.Generators.Analyzer;

/// <summary>
/// The mapping of each [SqlTable] repository: its columns and relations, and the translation of its criteria.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class SqlMappingGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var repositories = context.SyntaxProvider.ForAttributeWithMetadataName(Symbols.Attributes + "SqlTableAttribute",
            static (node, _) => node is ClassDeclarationSyntax,
            static (ctx, ct) => Read((INamedTypeSymbol)ctx.TargetSymbol, ct));

        // Which repository maps each entity, for the relations that do not name one.
        var byEntity = repositories.Select(static (r, _) => new Pair(r.Entity, r.Name)).Collect()
            .Select(static (pairs, _) => EquatableArray.Of(pairs.Distinct().OrderBy(p => p.Value, StringComparer.Ordinal)));

        context.RegisterSourceOutput(repositories.Combine(byEntity), static (ctx, pair) => Write(ctx, pair.Left, pair.Right));
    }

    private static Repository Read(INamedTypeSymbol type, CancellationToken ct)
    {
        var diagnostics = new List<DiagnosticInfo>();
        var table = type.Attribute("SqlTableAttribute")!;
        var entity = table.ConstructorArguments.Length == 3 ? table.ConstructorArguments[0].Value as INamedTypeSymbol : null;
        var self = type.Name();
        if (!type.CanBeExtended(ct))
        {
            diagnostics.Add(DiagnosticInfo.Of(Diagnostics.NotPartial, type, type.Name));
        }

        var repository = type.BaseOf("Wdc.Persistence", "SqlRepository`3");
        if (entity is null || repository is null || !SymbolEqualityComparer.Default.Equals(repository.TypeArguments[0], entity))
        {
            diagnostics.Add(DiagnosticInfo.Of(Diagnostics.NotARepository, type, type.Name, entity?.Name ?? "the entity"));
            return Failed(entity?.Name() ?? string.Empty);
        }

        // An entity of this project is read from its source; of another, from what the generator wrote on it.
        var fields = entity.DeclaringSyntaxReferences.Length > 0
            ? entity.Attribute("EntityAttribute") is null ? null : EntityShape.FromSource(entity, [], ct)
            : EntityShape.FromMetadata(entity);
        if (fields is null)
        {
            diagnostics.Add(DiagnosticInfo.Of(Diagnostics.NotGenerated, type, entity.Name));
            return Failed(entity.Name());
        }

        var columns = Overrides(type, "ColumnAttribute", fields.Where(f => f.Kind is ShapeKind.Key or ShapeKind.Scalar)
            .Select(f => f.Property), "scalar fields", diagnostics);
        var references = Relations(type, "ReferenceAttribute", fields, ShapeKind.Reference, diagnostics);
        var collections = Relations(type, "CollectionAttribute", fields, ShapeKind.Collection, diagnostics);

        var tableName = Symbols.Literal((string)table.ConstructorArguments[1].Value!);
        var alias = Symbols.Literal((string)table.ConstructorArguments[2].Value!);
        var model = entity.Name();
        var criteria = (INamedTypeSymbol)repository.TypeArguments[1];
        var ordering = criteria.BaseOf("Wdc.Domain", "Criteria`3")?.TypeArguments[2];

        var mapping = new StringBuilder();
        mapping.Append("    /// <summary>How the entity is stored; the relations that reach it use it, its conditions included.</summary>\n")
            .Append($"    public static readonly global::Wdc.Persistence.EntityMapping<{model}> Mapping =\n")
            .Append($"        global::Wdc.Persistence.EntityMapping.For({model}.Model, {tableName}, {alias})\n");

        var children = new List<Pair>();
        var keyColumn = "id";
        foreach (var field in fields)
        {
            var name = Symbols.Literal(Symbols.Camel(field.Property));
            var column = columns.TryGetValue(field.Property, out var chosen) ? chosen : Symbols.Snake(field.Property);
            switch (field.Kind)
            {
                case ShapeKind.Key:
                    keyColumn = column;
                    mapping.Append($"            .Key({Symbols.Literal(column)}{(table.Flag("GeneratedKey") ? ", generated: true" : "")})\n");
                    break;
                case ShapeKind.Scalar:
                    mapping.Append($"            .Column({name}, {Symbols.Literal(column)})\n");
                    break;
                default:
                    var declared = field.Kind == ShapeKind.Reference ? references : collections;
                    if (!declared.TryGetValue(field.Property, out var relation))
                    {
                        diagnostics.Add(DiagnosticInfo.Of(Diagnostics.UnmappedRelation, type, type.Name, field.Property,
                            field.Kind == ShapeKind.Reference ? "Reference" : "Collection"));
                        break;
                    }

                    var mark = $"@@repository{children.Count}@@";
                    children.Add(new Pair(field.Child!.Name(), relation.Repository ?? string.Empty));
                    var call = field.Kind == ShapeKind.Reference ? "Reference" : "Collection";
                    var cascade = relation.CascadeDelete ? ", cascadeDelete: true" : string.Empty;
                    mapping.Append($"            .{call}({name}, {Symbols.Literal(relation.Column)}, static () => {mark}.Mapping{cascade})\n");
                    break;
            }
        }

        var conditions = Conditions(type, entity, criteria, fields, keyColumn, columns, references, diagnostics);
        mapping.Append($"            .Conditions<{criteria.Name()}>(GeneratedConditions)\n");
        if (ordering is not null)
        {
            mapping.Append($"            .Ordering<{ordering.Name()}>(Sorting)\n");
        }

        mapping.Append("            .Build();\n");

        var source = Symbols.File(type);
        source.Append("partial class ").Append(type.Name).Append("\n{\n").Append(mapping).Append(conditions);
        if (ordering is not null)
        {
            source.Append("\n    /// <summary>The columns of each ordering (the key is added as tie-breaker).</summary>\n")
                .Append("    private static partial global::System.Collections.Generic.IReadOnlyList<global::Wdc.Persistence.SortSpec> ")
                .Append($"Sorting({ordering.Name()} order);\n");
        }

        source.Append("}\n");
        return new Repository(self, model, DiagnosticInfo.Of(Diagnostics.ChildRepository, type), Symbols.HintName(type, "Mapping"),
            diagnostics.Count > 0 ? null : source.ToString(), EquatableArray.Of(children), EquatableArray.Of(diagnostics));

        Repository Failed(string entityName) => new(self, entityName, DiagnosticInfo.Of(Diagnostics.ChildRepository, type),
            Symbols.HintName(type, "Mapping"), null, default, EquatableArray.Of(diagnostics));
    }

    // Each criterion filters a column, or, when no column answers to its name, is translated by a method by hand.
    private static string Conditions(INamedTypeSymbol type, INamedTypeSymbol entity, INamedTypeSymbol criteria,
        List<ShapeField> fields, string keyColumn, Dictionary<string, string> columns, Dictionary<string, Relation> references,
        List<DiagnosticInfo> diagnostics)
    {
        var criterions = criteria.GetMembers().OfType<IPropertySymbol>()
            .Where(p => !p.IsStatic && p.DeclaredAccessibility == Accessibility.Public && p.Type.BaseOf("Wdc.Domain", "Criterion") is not null)
            .ToList();
        var explicitColumns = Overrides(type, "CriterionAttribute", criterions.Select(c => c.Name), "criteria", diagnostics);
        var terms = new StringBuilder();
        var virtuals = new StringBuilder();
        var context = "global::Wdc.Persistence.FilterContext";
        foreach (var name in criterions.Select(c => c.Name))
        {
            var column = explicitColumns.TryGetValue(name, out var chosen) ? chosen : ColumnOf(name);
            if (column is not null)
            {
                terms.Append($"            t.Translate({Symbols.Literal(column)}, criteria.{name}),\n");
                continue;
            }

            terms.Append($"            {name}Condition(criteria, t),\n");
            virtuals.Append($"\n    /// <summary>The condition of <c>{name}</c>, which is not a column of the table.</summary>\n")
                .Append($"    private static partial global::Wdc.Persistence.ISqlFragment? {name}Condition({criteria.Name()} criteria, {context} t);\n");
        }

        return "\n    private static global::Wdc.Persistence.ISqlFragment? GeneratedConditions(" + criteria.Name() + " criteria, "
               + context + " t) =>\n        global::Wdc.Persistence.Sql.And([\n" + terms
               + "            t.AnyOf(criteria.AnyOf, g => GeneratedConditions(g, t)),\n        ]);\n" + virtuals;

        string? ColumnOf(string name)
        {
            if (name == "Id" || name == entity.Name + "Id")
            {
                return keyColumn;
            }

            if (fields.Any(f => f.Kind is ShapeKind.Key or ShapeKind.Scalar && f.Property == name))
            {
                return columns.TryGetValue(name, out var column) ? column : Symbols.Snake(name);
            }

            var reference = fields.FirstOrDefault(f => f.Kind == ShapeKind.Reference && f.Property + "Id" == name);
            return reference is not null && references.TryGetValue(reference.Property, out var relation) ? relation.Column : null;
        }
    }

    private static Dictionary<string, string> Overrides(INamedTypeSymbol type, string attribute, IEnumerable<string> known,
        string what, List<DiagnosticInfo> diagnostics)
    {
        var names = new HashSet<string>(known);
        var result = new Dictionary<string, string>();
        foreach (var data in type.AttributesNamed(attribute).Where(a => a.ConstructorArguments.Length == 2))
        {
            var name = data.ConstructorArguments[0].Value as string ?? string.Empty;
            if (!names.Contains(name))
            {
                diagnostics.Add(DiagnosticInfo.Of(Diagnostics.UnknownName, type, type.Name, name, what));
                continue;
            }

            result[name] = data.ConstructorArguments[1].Value as string ?? string.Empty;
        }

        return result;
    }

    private static Dictionary<string, Relation> Relations(INamedTypeSymbol type, string attribute, List<ShapeField> fields,
        ShapeKind kind, List<DiagnosticInfo> diagnostics)
    {
        var names = new HashSet<string>(fields.Where(f => f.Kind == kind).Select(f => f.Property));
        var result = new Dictionary<string, Relation>();
        foreach (var data in type.AttributesNamed(attribute).Where(a => a.ConstructorArguments.Length == 2))
        {
            var name = data.ConstructorArguments[0].Value as string ?? string.Empty;
            if (!names.Contains(name))
            {
                diagnostics.Add(DiagnosticInfo.Of(Diagnostics.UnknownName, type, type.Name, name,
                    kind == ShapeKind.Reference ? "references" : "collections"));
                continue;
            }

            var repository = data.NamedArguments.FirstOrDefault(a => a.Key == "Repository").Value.Value as INamedTypeSymbol;
            result[name] = new Relation(data.ConstructorArguments[1].Value as string ?? string.Empty, repository?.Name(),
                data.Flag("CascadeDelete"));
        }

        return result;
    }

    private static void Write(SourceProductionContext context, Repository repository, EquatableArray<Pair> byEntity)
    {
        var source = repository.Source;
        var diagnostics = repository.Diagnostics.ToList();
        var index = 0;
        foreach (var child in repository.Children)
        {
            var found = child.Value.Length > 0 ? [child.Value] : byEntity.Where(p => p.Key == child.Key).Select(p => p.Value).ToList();
            if (found.Count != 1)
            {
                var arguments = new[] { repository.Name, found.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), child.Key };
                diagnostics.Add(repository.Where with { Arguments = EquatableArray.Of(arguments) });
                source = null;
                continue;
            }

            source = source?.Replace($"@@repository{index}@@", found[0]);
            index++;
        }

        Output.Add(context, new Output(repository.HintName, source, EquatableArray.Of(diagnostics)));
    }

    private sealed record Relation(string Column, string? Repository, bool CascadeDelete);

    private sealed record Repository(string Name, string Entity, DiagnosticInfo Where, string HintName, string? Source,
        EquatableArray<Pair> Children, EquatableArray<DiagnosticInfo> Diagnostics);
}
