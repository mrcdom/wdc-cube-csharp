using System.Text.Json;

namespace Wdc.Cube.Remote;

/// <summary>
/// Compares what the presenters bound with what the wires declare: the code of an event is written in both, and a
/// remote view only works when they agree. Call it from a test, on the screens the application shows.
/// </summary>
public static class WireCheck
{
    /// <summary>
    /// The differences, in words, on <paramref name="root"/> and every scope below it: a scope without a wire, an event
    /// declared but not bound or bound but not declared, and an event whose form differs. Empty when they agree.
    /// </summary>
    public static IReadOnlyList<string> Events(Scope root, WireCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(catalog);
        var differences = new List<string>();
        var seen = new HashSet<Scope>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<Scope>([root]);
        while (pending.TryPop(out var scope))
        {
            if (!seen.Add(scope))
            {
                continue;
            }

            var wire = catalog.For(scope);
            if (wire is null)
            {
                differences.Add($"{scope.GetType().Name} has no wire.");
                continue;
            }

            Compare(scope, wire, differences);
            foreach (var child in Children(scope, wire))
            {
                pending.Push(child);
            }
        }

        return differences;
    }

    private static void Compare(Scope scope, IScopeWire wire, List<string> differences)
    {
        var name = scope.GetType().Name;
        var bound = scope.BoundEvents.ToDictionary(e => e.Code);
        foreach (var declared in wire.Events)
        {
            if (!bound.Remove(declared.Code, out var scopeEvent))
            {
                differences.Add($"{name}: the wire declares event {declared.Code} ({declared.Action}), and no action is bound to it.");
            }
            else if (Form(scopeEvent.Parameters) != Form(declared.Parameters))
            {
                differences.Add($"{name}: event {declared.Code} ({declared.Action}) reads {Form(scopeEvent.Parameters)}, "
                    + $"and the wire sends {Form(declared.Parameters)}.");
            }
        }

        foreach (var code in bound.Keys)
        {
            differences.Add($"{name}: an action is bound to event {code}, which the wire does not declare.");
        }
    }

    private static string Form(IReadOnlyList<FormParam> parameters) =>
        parameters.Count == 0 ? "no form" : string.Join(", ", parameters.Select(p => $"{p.Name} ({p.Kind})"));

    // The children are the scopes the wire writes as views.
    private static List<Scope> Children(Scope scope, IScopeWire wire)
    {
        var children = new List<Scope>();
        using var json = new Utf8JsonWriter(Stream.Null);
        json.WriteStartObject();
        wire.Write(scope, new ScopeWriter(json, child =>
        {
            children.Add(child);
            return string.Empty;
        }));
        json.WriteEndObject();
        return children;
    }
}
