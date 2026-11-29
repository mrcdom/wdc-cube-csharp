using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Wdc.Generators.Analyzer;

/// <summary>
/// The partial criterion properties of a criteria class: each one's body, and the constructor that creates them, in
/// the order they are declared.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class CriteriaGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var criteria = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax { BaseList: not null } type
                                    && type.Members.Any(m => m is PropertyDeclarationSyntax p && p.Modifiers.Any(SyntaxKind.PartialKeyword)),
                static (ctx, ct) => Read((INamedTypeSymbol?)ctx.SemanticModel.GetDeclaredSymbol(ctx.Node, ct), ct))
            .Where(static output => output is not null)
            .Collect();

        // A class declared in several files is read once per part with partial properties.
        context.RegisterSourceOutput(criteria, static (ctx, outputs) =>
        {
            foreach (var output in outputs.GroupBy(o => o!.HintName).Select(g => g.First()!))
            {
                Output.Add(ctx, output);
            }
        });
    }

    private static Output? Read(INamedTypeSymbol? type, CancellationToken ct)
    {
        if (type?.BaseOf("Wdc.Domain", "Criteria`2") is null)
        {
            return null;
        }

        var properties = type.GetMembers().OfType<IPropertySymbol>()
            .Where(p => p.IsPartialDefinition && IsCriterion(p.Type))
            .OrderBy(p => p.Locations[0].SourceTree?.FilePath, StringComparer.Ordinal)
            .ThenBy(p => p.Locations[0].SourceSpan.Start)
            .ToList();
        if (properties.Count == 0)
        {
            return null;
        }

        var diagnostics = new List<DiagnosticInfo>();
        if (!type.CanBeExtended(ct))
        {
            diagnostics.Add(DiagnosticInfo.Of(Diagnostics.NotPartial, type, type.Name));
        }

        if (type.InstanceConstructors.Any(c => !c.IsImplicitlyDeclared))
        {
            diagnostics.Add(DiagnosticInfo.Of(Diagnostics.HasConstructor, type, type.Name));
        }

        var constructor = new System.Text.StringBuilder();
        var members = new System.Text.StringBuilder();
        foreach (var property in properties)
        {
            var name = Symbols.Literal(Symbols.Camel(property.Name));
            var criterion = (INamedTypeSymbol)property.Type;
            var create = criterion.Name switch
            {
                "TextCriterion" => $"Text({name})",
                "ComparableCriterion" => Symbols.ValueKind(criterion.TypeArguments[1]) is { } ordered ? $"Comparable({ordered}, {name})" : null,
                _ => Symbols.ValueKind(criterion.TypeArguments[1]) is { } identity ? $"Equality({identity}, {name})" : null,
            };
            if (create is null || property.SetMethod is not null)
            {
                diagnostics.Add(DiagnosticInfo.Of(Diagnostics.CriterionType, property, property.Name));
                continue;
            }

            var field = "_criterion" + property.Name;
            constructor.Append($"        {field} = {create};\n");
            members.Append($"\n    private readonly {criterion.Full()} {field};\n\n")
                .Append($"    {SyntaxFacts.GetText(property.DeclaredAccessibility)} partial {criterion.Full()} {property.Name} => {field};\n");
        }

        var source = Symbols.File(type);
        source.Append("partial class ").Append(type.Name).Append("\n{\n")
            .Append("    /// <summary>Its criteria, in the order they are declared.</summary>\n")
            .Append("    public ").Append(type.Name).Append("()\n    {\n").Append(constructor).Append("    }\n")
            .Append(members).Append("}\n");
        return new Output(Symbols.HintName(type, "Criteria"), diagnostics.Count > 0 ? null : source.ToString(),
            EquatableArray.Of(diagnostics));
    }

    private static bool IsCriterion(ITypeSymbol type) => type.BaseOf("Wdc.Domain", "Criterion") is not null
        && type is INamedTypeSymbol { TypeArguments.Length: >= 1 };
}
