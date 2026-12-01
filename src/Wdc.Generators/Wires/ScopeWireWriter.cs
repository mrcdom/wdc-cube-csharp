using System.Text;

namespace Wdc.Generators;

/// <summary>
/// Writes the wire of a scope: its vid and events, and how the scope is written as JSON on the host, read back on
/// the client, and how its actions are bound to the events the client sends.
/// </summary>
/// <remarks>
/// <code>
/// public sealed class CartLineScopeWire : ScopeWire&lt;CartLineScope&gt;
/// {
///     public override string Vid => "5d9e3c7a1f42";
///     public override IReadOnlyList&lt;WireEvent&gt; Events { get; } = [new(2, "OnChangeQuantity", FormParam.Int32("p.quantity"))];
///     public override CartLineScope Create() => new();
///     public override void Write(CartLineScope scope, ScopeWriter json) { json.Int32("quantity", scope.Quantity); }
///     public override void Read(CartLineScope scope, ScopeReader json) { scope.Quantity = json.Int32("quantity") ?? 0; }
///     public override void Bind(CartLineScope scope, IRemoteView view)
///     {
///         scope.OnChangeQuantity = quantity => view.Send(2, form => form.Int32("p.quantity", quantity));
///     }
/// }
/// </code>
/// </remarks>
internal sealed class ScopeWireWriter(WireFiles files)
{
    // An argument named after one of these would hide them in the lambda of the binding.
    private static readonly HashSet<string> s_keywords =
    [
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
        "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit", "extern",
        "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int", "interface",
        "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
        "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof",
        "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong",
        "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
    ];

    public string Write(ScopeDefinition scope, IReadOnlyList<string> kept)
    {
        var name = scope.Name;
        var code = files.Start(scope.Source, Usings(scope),
            $"How a {name} travels to the client of a remote host, whose component {scope.Vid} draws it.");
        code.Block($"public sealed class {name}Wire : ScopeWire<{name}>", () =>
        {
            code.Line($"public override string Vid => \"{scope.Vid}\";");
            code.Line();
            WriteEvents(code, scope);
            code.Line();
            code.Line($"public override {name} Create() => new();");
            code.Line();
            code.Block($"public override void Write({name} scope, ScopeWriter json)", () =>
            {
                foreach (var member in scope.Members)
                {
                    code.Line($"{WireExpressions.WriteOf(member, "scope")};");
                }
            });
            code.Line();
            code.Block($"public override void Read({name} scope, ScopeReader json)", () =>
            {
                foreach (var member in scope.Members)
                {
                    code.Line(member is WireViews views
                        ? $"scope.{views.Name}.Assign(json.Views<{views.Of}>(\"{views.WireName}\") ?? []);"
                        : $"scope.{member.Name} = {WireExpressions.ReadOf(member)};");
                }
            });
            code.Line();
            code.Block($"public override void Bind({name} scope, IRemoteView view)", () =>
            {
                foreach (var action in scope.Actions)
                {
                    WriteBinding(code, action);
                }
            });
            code.Line();
            code.CustomArea(kept);
        });
        return code.ToString();
    }

    // The events the client may send: the code, the action, and the values of its form.
    private static void WriteEvents(CodeText code, ScopeDefinition scope)
    {
        if (scope.Actions.Count == 0)
        {
            code.Line("public override IReadOnlyList<WireEvent> Events { get; } = [];");
            return;
        }

        code.Line("public override IReadOnlyList<WireEvent> Events { get; } =");
        code.Line("[");
        code.Indented(() =>
        {
            foreach (var action in scope.Actions)
            {
                var form = action.Parameters.Select(p => $", FormParam.{p.Kind}(\"{p.Name}\")");
                code.Line($"new({action.Code}, \"{action.Name}\"{string.Concat(form)}),");
            }
        });
        code.Line("];");
    }

    // scope.OnChangeQuantity = quantity => view.Send(2, form => form.Int32("p.quantity", quantity));
    // When it does not fit in a line, each value of the form goes on a line of its own.
    private static void WriteBinding(CodeText code, WireAction action)
    {
        var assignment = $"scope.{action.Name} = ";
        if (action.Parameters.Count == 0)
        {
            code.Line($"{assignment}() => view.Send({action.Code});");
            return;
        }

        var args = ArgumentNames(action.Parameters);
        var lambda = args.Count == 1 ? args[0] : $"({string.Join(", ", args)})";
        var writes = action.Parameters.Select((p, i) => $".{p.Kind}(\"{p.Name}\", {args[i]})").ToList();
        var oneLine = $"{assignment}{lambda} => view.Send({action.Code}, form => form{string.Concat(writes)});";
        if (code.Fits(oneLine))
        {
            code.Line(oneLine);
            return;
        }

        code.Line($"{assignment}{lambda} => view.Send({action.Code}, form => form");
        code.Indented(() =>
        {
            for (var i = 0; i < writes.Count; i++)
            {
                code.Line(i < writes.Count - 1 ? writes[i] : $"{writes[i]});");
            }
        });
    }

    // The argument of "p.quantity" is "quantity": the last part of the name, in camel case, kept apart from the
    // lambda's other names and from the keywords.
    private static List<string> ArgumentNames(IReadOnlyList<Param> parameters)
    {
        var names = new List<string>();
        foreach (var parameter in parameters)
        {
            var last = parameter.Name[(parameter.Name.LastIndexOf('.') + 1)..];
            var letters = new StringBuilder();
            foreach (var c in last.Where(char.IsAsciiLetterOrDigit))
            {
                letters.Append(c);
            }

            var name = letters.Length == 0 || char.IsAsciiDigit(letters[0]) ? "value" : Naming.Camel(letters.ToString());
            if (name is "scope" or "view" or "form" or "json" or "value" || s_keywords.Contains(name))
            {
                name += "Value";
            }

            var unique = name;
            for (var n = 2; names.Contains(unique); n++)
            {
                unique = $"{name}{n}";
            }

            names.Add(unique);
        }

        return names;
    }

    // The wires' own namespace and the scope's; Wdc.Cube for a form or a view of any scope; the namespaces of the
    // enums and child scopes it holds; and what its custom area asked for.
    private IEnumerable<string> Usings(ScopeDefinition scope)
    {
        yield return "Wdc.Cube.Remote";
        yield return files.NamespaceOf(scope.Module);
        if (scope.Actions.Any(a => a.Parameters.Count > 0) || scope.Members.Any(m => m is WireView { Of: null }))
        {
            yield return "Wdc.Cube";
        }

        foreach (var member in scope.Members)
        {
            switch (member)
            {
                case WireField { Type.Kind: WireKind.Enum } field:
                    yield return field.Type.Namespace!;
                    break;
                case WireView { Of: { } of }:
                    yield return files.NamespaceOf(files.Model.FindScope(of).Module);
                    break;
                case WireViews views:
                    yield return files.NamespaceOf(files.Model.FindScope(views.Of).Module);
                    break;
            }
        }

        foreach (var @namespace in scope.Usings)
        {
            yield return @namespace;
        }
    }
}
