using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Wdc.Generators.Analyzer;

internal enum ShapeKind
{
    Key,
    Scalar,
    Reference,
    Collection,
}

/// <summary>One field of an entity. <c>ValueKind</c> for a scalar; <c>Child</c> for a reference or a collection.</summary>
internal sealed record ShapeField(IPropertySymbol? Symbol, string Property, ShapeKind Kind, string? ValueKind, INamedTypeSymbol? Child);

/// <summary>The fields of an [Entity], read from its source, or from what the generator wrote on its compiled form.</summary>
internal static class EntityShape
{
    /// <summary>The fields in declaration order; problems go to <paramref name="diagnostics"/>.</summary>
    public static List<ShapeField> FromSource(INamedTypeSymbol type, List<DiagnosticInfo> diagnostics, CancellationToken ct)
    {
        var entity = type.Attribute("EntityAttribute");
        var ignored = entity.List("Ignore");
        var keyName = entity.Named<string>("Key") ?? "Id";
        var fields = new List<ShapeField>();
        var privateFields = new HashSet<string>(type.GetMembers().OfType<IFieldSymbol>()
            .Where(f => f is { IsStatic: false, IsImplicitlyDeclared: false, DeclaredAccessibility: Accessibility.Private })
            .Select(f => f.Name));
        var stored = new HashSet<ISymbol>(type.GetMembers().OfType<IFieldSymbol>()
            .Where(f => f.AssociatedSymbol is not null).Select(f => f.AssociatedSymbol!), SymbolEqualityComparer.Default);

        foreach (var property in type.GetMembers().OfType<IPropertySymbol>())
        {
            if (property is not
                {
                    IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public,
                    GetMethod.DeclaredAccessibility: Accessibility.Public
                }
                || property.SetMethod is not { IsInitOnly: false, DeclaredAccessibility: Accessibility.Public or Accessibility.Internal }
                || ignored.Contains(property.Name))
            {
                continue;
            }

            // Computed over other members (no storage of its own): a shortcut to a value, not a field.
            if (!stored.Contains(property))
            {
                if (Reads(property, privateFields, ct))
                {
                    diagnostics.Add(DiagnosticInfo.Of(Diagnostics.HandWrittenStorage, property, property.Name));
                }

                continue;
            }

            var isKey = property.Name == keyName;
            if (Symbols.ValueKind(property.Type) is { } kind)
            {
                if (property.Type.IsReferenceType && property.NullableAnnotation == NullableAnnotation.NotAnnotated)
                {
                    diagnostics.Add(DiagnosticInfo.Of(Diagnostics.NotNullable, property, property.Name));
                }

                fields.Add(new ShapeField(property, property.Name, isKey ? ShapeKind.Key : ShapeKind.Scalar, kind, null));
                continue;
            }

            if (property.Type.IsValueType)
            {
                var scalarWithoutNull = property.Type.TypeKind == TypeKind.Enum || property.Type.SpecialType != SpecialType.None;
                diagnostics.Add(DiagnosticInfo.Of(scalarWithoutNull ? Diagnostics.NotNullable : Diagnostics.UnsupportedType,
                    property, property.Name));
                continue;
            }

            var element = property.Type is INamedTypeSymbol { TypeArguments.Length: 1 } list
                          && list.Is("System.Collections.Generic", "List`1")
                ? list.TypeArguments[0] as INamedTypeSymbol
                : null;
            var child = element ?? property.Type as INamedTypeSymbol;
            if (child is null || !HasModel(child))
            {
                diagnostics.Add(DiagnosticInfo.Of(Diagnostics.UnsupportedType, property, property.Name));
                continue;
            }

            fields.Add(new ShapeField(property, property.Name, element is null ? ShapeKind.Reference : ShapeKind.Collection,
                null, (INamedTypeSymbol)child.WithNullableAnnotation(NullableAnnotation.None)));
        }

        foreach (var (list, names) in new[] { ("Ignore", ignored), ("OutOfDefaultProjection", entity.List("OutOfDefaultProjection")) })
        {
            foreach (var name in names.Where(n => type.GetMembers(n).OfType<IPropertySymbol>().FirstOrDefault() is null
                         || (list != "Ignore" && fields.All(f => f.Property != n))))
            {
                diagnostics.Add(DiagnosticInfo.Of(Diagnostics.UnknownName, type, type.Name, name, "fields"));
            }
        }

        var key = fields.FirstOrDefault(f => f.Kind == ShapeKind.Key);
        if (key is null)
        {
            diagnostics.Add(DiagnosticInfo.Of(Diagnostics.NoKey, type, type.Name));
        }

        return fields;
    }

    /// <summary>The fields of a compiled entity; null when it was not generated.</summary>
    public static List<ShapeField>? FromMetadata(INamedTypeSymbol type)
    {
        var shape = type.Attribute("EntityShapeAttribute");
        if (shape is null || shape.ConstructorArguments.Length != 1)
        {
            return null;
        }

        var properties = type.GetMembers().OfType<IPropertySymbol>().ToDictionary(p => p.Name);
        var fields = new List<ShapeField>();
        foreach (var entry in shape.ConstructorArguments[0].Values.Select(v => (string)v.Value!))
        {
            var parts = entry.Split('|');
            var property = properties[parts[0]];
            var kind = (ShapeKind)Enum.Parse(typeof(ShapeKind), parts[1]);
            var child = kind switch
            {
                ShapeKind.Reference => property.Type,
                ShapeKind.Collection => ((INamedTypeSymbol)property.Type).TypeArguments[0],
                _ => null,
            };
            fields.Add(new ShapeField(property, property.Name, kind, child is null ? Symbols.ValueKind(property.Type) : null,
                (INamedTypeSymbol?)child?.WithNullableAnnotation(NullableAnnotation.None)));
        }

        return fields;
    }

    // An [Entity], or a class that declares its model by hand.
    private static bool HasModel(INamedTypeSymbol type) =>
        type.Attribute("EntityAttribute") is not null || type.GetMembers("Model").Any(m => m.IsStatic);

    private static bool Reads(IPropertySymbol property, HashSet<string> fields, CancellationToken ct) =>
        fields.Count > 0 && property.DeclaringSyntaxReferences
            .SelectMany(r => r.GetSyntax(ct).DescendantNodes().OfType<IdentifierNameSyntax>())
            .Any(i => fields.Contains(i.Identifier.ValueText));
}
