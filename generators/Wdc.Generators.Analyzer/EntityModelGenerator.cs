using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Wdc.Generators.Analyzer;

/// <summary>The model of each [Entity]: its fields, and its key.</summary>
[Generator(LanguageNames.CSharp)]
public sealed class EntityModelGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // The criteria of each entity, for the projections of the collections of it.
        var criteria = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                static (ctx, ct) =>
                    ctx.SemanticModel.GetDeclaredSymbol(ctx.Node, ct) is INamedTypeSymbol { IsAbstract: false, IsGenericType: false } type
                    && type.BaseOf("Wdc.Domain", "Criteria`2") is { } filters
                        ? new Pair(filters.TypeArguments[1].Name(), type.Name())
                        : null)
            .Where(static pair => pair is not null)
            .Collect()
            .Select(static (pairs, _) => EquatableArray.Of(pairs.Select(p => p!).Distinct().OrderBy(p => p.Value, StringComparer.Ordinal)));

        var entities = context.SyntaxProvider.ForAttributeWithMetadataName(Symbols.Attributes + "EntityAttribute",
            static (node, _) => node is ClassDeclarationSyntax,
            static (ctx, ct) => Read((INamedTypeSymbol)ctx.TargetSymbol, ct));

        context.RegisterSourceOutput(entities.Combine(criteria), static (ctx, pair) => Write(ctx, pair.Left, pair.Right));
    }

    private static Entity Read(INamedTypeSymbol type, CancellationToken ct)
    {
        var diagnostics = new List<DiagnosticInfo>();
        if (!type.CanBeExtended(ct))
        {
            diagnostics.Add(DiagnosticInfo.Of(Diagnostics.NotPartial, type, type.Name));
        }

        if (type.BaseType is { SpecialType: not SpecialType.System_Object })
        {
            diagnostics.Add(DiagnosticInfo.Of(Diagnostics.Inheritance, type, type.Name));
        }

        var fields = EntityShape.FromSource(type, diagnostics, ct);
        var hidden = type.Attribute("EntityAttribute").List("OutOfDefaultProjection");
        var source = Symbols.File(type);
        var self = type.Name();
        source.Append("[global::Wdc.Generators.EntityShape(")
            .Append(string.Join(", ", fields.Select(f => Symbols.Literal(f.Property + "|" + f.Kind))))
            .Append(")]\npartial class ").Append(type.Name);
        var keyed = type.AllInterfaces.Any(i => i.Is("Wdc.Domain", "IKeyedEntity"));
        if (!keyed)
        {
            source.Append(" : global::Wdc.Domain.IKeyedEntity");
        }

        source.Append("\n{\n    /// <summary>The fields, as the repositories read and write them: no reflection involved.</summary>\n")
            .Append("    public static readonly global::Wdc.Domain.EntityModel<").Append(self).Append("> Model =\n")
            .Append("        global::Wdc.Domain.EntityModel.For(static () => new ").Append(self).Append("())\n");

        // Collections need the child's criteria, known only once all of them are: a mark stands for each.
        var children = new List<Pair>();
        foreach (var field in fields)
        {
            var name = Symbols.Literal(Symbols.Camel(field.Property));
            var access = $"static e => e.{field.Property}, static (e, v) => e.{field.Property} = v";
            var inDefault = !hidden.Contains(field.Property) && field.ValueKind?.EndsWith(".Bytes", StringComparison.Ordinal) != true;
            switch (field.Kind)
            {
                case ShapeKind.Key:
                    source.Append($"            .Key({field.ValueKind}, {name}, {access})\n");
                    break;
                case ShapeKind.Scalar:
                    source.Append($"            .Field({field.ValueKind}, {name}, {access}{(inDefault ? "" : ", inDefaultProjection: false")})\n");
                    break;
                case ShapeKind.Reference:
                    source.Append($"            .Reference({name}, {access}, static () => {field.Child!.Name()}.Model)\n");
                    break;
                default:
                    var child = field.Child!.Name();
                    var chosen = field.Child!.Attribute("EntityAttribute")?.NamedArguments
                        .FirstOrDefault(a => a.Key == "Criteria").Value.Value as INamedTypeSymbol;
                    var mark = $"@@criteria{children.Count}@@";
                    children.Add(new Pair(child, chosen?.Name() ?? string.Empty));
                    source.Append($"            .Collection({name}, {access}, static () => {child}.Model{mark})\n");
                    break;
            }
        }

        source.Append("            .Build();\n");
        if (!keyed && fields.FirstOrDefault(f => f.Kind == ShapeKind.Key) is { } key)
        {
            source.Append("\n    object? global::Wdc.Domain.IKeyedEntity.Key => ").Append(key.Property).Append(";\n");
        }

        source.Append("}\n");
        var failed = diagnostics.Any(d => d.Descriptor.DefaultSeverity == DiagnosticSeverity.Error);
        return new Entity(self, DiagnosticInfo.Of(Diagnostics.ChildCriteria, type), Symbols.HintName(type, "Model"),
            failed ? null : source.ToString(), EquatableArray.Of(children), EquatableArray.Of(diagnostics));
    }

    private static void Write(SourceProductionContext context, Entity entity, EquatableArray<Pair> criteria)
    {
        var source = entity.Source;
        var diagnostics = entity.Diagnostics.ToList();
        var index = 0;
        foreach (var child in entity.Children)
        {
            var found = child.Value.Length > 0 ? [child.Value] : criteria.Where(c => c.Key == child.Key).Select(c => c.Value).ToList();
            if (found.Count > 1)
            {
                diagnostics.Add(entity.Where with { Arguments = EquatableArray.Of(new[] { entity.Name, child.Key }) });
                source = null;
            }

            source = source?.Replace($"@@criteria{index++}@@", found.Count == 1 ? $", static () => new {found[0]}()" : string.Empty);
        }

        Output.Add(context, new Output(entity.HintName, source, EquatableArray.Of(diagnostics)));
    }

    private sealed record Entity(string Name, DiagnosticInfo Where, string HintName, string? Source, EquatableArray<Pair> Children,
        EquatableArray<DiagnosticInfo> Diagnostics);
}
