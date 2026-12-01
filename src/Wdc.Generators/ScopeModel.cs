namespace Wdc.Generators;

/// <summary>
/// The scopes and values of an application, read from their metadata files, and what holds between them: one vid per
/// scope, one code per event, child views and values that are described, and no field that would go as the view's own
/// <c>id</c>. Problems are reported in the terms of the metadata (its file, its camel-case names).
/// </summary>
/// <remarks>
/// The scopes are written by hand. A wire repeats their fields and actions, and does not compile when they disagree;
/// the codes of the events are also in the presenters, and <c>WireCheck</c> compares them in a test.
/// </remarks>
internal sealed class ScopeModel(IReadOnlyList<ScopeDefinition> scopes, IReadOnlyList<ValueDefinition> values)
{
    public IReadOnlyList<ScopeDefinition> Scopes { get; } = scopes;

    public IReadOnlyList<ValueDefinition> Values { get; } = values;

    public ScopeDefinition FindScope(string name) =>
        Scopes.FirstOrDefault(s => s.Name == name) ?? throw new ModelException($"No scope named {name} is described.");

    /// <summary>Refuses a description the generated wires could not compile or run with.</summary>
    public void Validate()
    {
        Unique(null, "scope or value", Scopes.Select(s => s.Name).Concat(Values.Select(v => v.Name)), describedTwice: true);
        if (Scopes.GroupBy(s => s.Vid, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } shared)
        {
            throw new ModelException($"{string.Join(" and ", shared.Select(s => s.Source))} have the same vid, {shared.Key}.");
        }

        foreach (var scope in Scopes)
        {
            Validate(scope);
        }

        foreach (var value in Values)
        {
            Unique(value.Source, "field", value.Fields.Select(f => f.WireName));
            foreach (var field in value.Fields)
            {
                CheckType(value.Source, field.Type);
            }
        }
    }

    private void Validate(ScopeDefinition scope)
    {
        Unique(scope.Source, "field", scope.Members.Select(m => m.WireName));
        Unique(scope.Source, "action", scope.Actions.Select(a => Naming.Camel(a.Name)));
        Unique(scope.Source, "event code", scope.Actions.Select(a => a.Code.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        if (scope.Members.Any(m => m.WireName == "id"))
        {
            throw new ModelException($"{scope.Source}: a field named id would go as \"id\", the id of the view: name it otherwise.");
        }

        foreach (var member in scope.Members)
        {
            switch (member)
            {
                case WireField field:
                    CheckType(scope.Source, field.Type);
                    break;
                case WireView { Of: { } of }:
                    RequireScope(scope, member, of);
                    break;
                case WireViews views:
                    RequireScope(scope, member, views.Of);
                    break;
            }
        }

        foreach (var action in scope.Actions)
        {
            Unique(scope.Source, $"form value of {Naming.Camel(action.Name)}", action.Parameters.Select(p => p.Name));
        }
    }

    private void RequireScope(ScopeDefinition scope, WireMember member, string child)
    {
        if (Scopes.All(s => s.Name != child))
        {
            throw new ModelException($"{scope.Source}: {member.WireName} is a view of {child}, and no scope named {child} is described.");
        }
    }

    // A value a field holds, itself or in a list, is described.
    private void CheckType(string source, WireType type)
    {
        if (type.Kind == WireKind.Value && Values.All(v => v.Name != type.TypeName))
        {
            throw new ModelException($"{source}: {type.TypeName} is used as a value, and no value named {type.TypeName} is described.");
        }

        if (type.Element is { } element)
        {
            CheckType(source, element);
        }
    }

    private static void Unique(string? source, string kind, IEnumerable<string> names, bool describedTwice = false)
    {
        if (names.GroupBy(n => n, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is not { } repeated)
        {
            return;
        }

        throw new ModelException(describedTwice
            ? $"The {kind} {repeated.Key} is described twice."
            : $"{source}: there are two {kind}s named {repeated.Key}.");
    }
}
