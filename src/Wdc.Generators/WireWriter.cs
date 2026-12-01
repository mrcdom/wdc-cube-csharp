using System.Text;

namespace Wdc.Generators;

/// <summary>The text of each wire. The output is meant to be read: one field, one event per line.</summary>
internal sealed class WireWriter(ScopeModel model, WireLayout layout, string header)
{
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

    public string Scope(ScopeDefinition scope, IReadOnlyList<string> kept)
    {
        var name = scope.Name;
        var code = CodeFiles.Start(header, Usings(scope), layout.Namespace);
        code.Doc($"How a {name} travels to the client of a remote host, whose component {scope.Vid} draws it.", string.Empty);
        code.Line($"public sealed class {name}Wire : ScopeWire<{name}>");
        code.Line("{");
        code.Line($"    public override string Vid => \"{scope.Vid}\";");
        code.Line();
        Events(code, scope);
        code.Line();
        code.Line($"    public override {name} Create() => new();");
        code.Line();

        code.Line($"    public override void Write({name} scope, ScopeWriter json)");
        code.Line("    {");
        foreach (var member in scope.Members)
        {
            code.Line($"        {WriteOf(member, "scope")};");
        }

        code.Line("    }");
        code.Line();

        code.Line($"    public override void Read({name} scope, ScopeReader json)");
        code.Line("    {");
        foreach (var member in scope.Members)
        {
            code.Line(member is WireViews views
                ? $"        scope.{views.Name}.Assign(json.Views<{views.Of}>(\"{views.WireName}\") ?? []);"
                : $"        scope.{member.Name} = {ReadOf(member)};");
        }

        code.Line("    }");
        code.Line();

        code.Line($"    public override void Bind({name} scope, IRemoteView view)");
        code.Line("    {");
        foreach (var action in scope.Actions)
        {
            Bind(code, action);
        }

        code.Line("    }");
        code.Line();
        code.Indented(() => code.CustomArea(kept));
        code.Line("}");
        return code.ToString();
    }

    public string Value(ValueDefinition value, IReadOnlyList<string> kept)
    {
        var usings = new List<string> { "Wdc.Cube.Remote", value.Namespace };
        usings.AddRange(value.Fields.Select(f => f.Type.Namespace).OfType<string>());
        var code = CodeFiles.Start(header, usings, layout.Namespace);
        code.Doc($"How a {value.Name} travels, inside the scopes that hold it.", string.Empty);
        code.Line($"public static class {value.Name}Wire");
        code.Line("{");
        code.Line($"    public static void Write(ScopeWriter json, {value.Name} value)");
        code.Line("    {");
        foreach (var field in value.Fields)
        {
            code.Line($"        {WriteOf(field, "value")};");
        }

        code.Line("    }");
        code.Line();
        code.Line($"    public static {value.Name} Read(ScopeReader json) => new(");
        for (var i = 0; i < value.Fields.Count; i++)
        {
            code.Line($"        {ReadOf(value.Fields[i])}{(i < value.Fields.Count - 1 ? "," : ");")}");
        }

        code.Line();
        code.Indented(() => code.CustomArea(kept));
        code.Line("}");
        return code.ToString();
    }

    public string Catalog(IReadOnlyList<string> kept)
    {
        var code = CodeFiles.Start(header, ["Wdc.Cube.Remote"], layout.Namespace);
        code.Doc($"The wires of every scope described in {layout.Source}.", string.Empty);
        code.Line($"public static class {layout.Catalog}");
        code.Line("{");
        code.Line("    public static WireCatalog Catalog { get; } = new(");
        code.Line("    [");
        foreach (var scope in model.Scopes)
        {
            code.Line($"        new {scope.Name}Wire(),");
        }

        code.Line("    ]);");
        code.Line();
        code.Indented(() => code.CustomArea(kept));
        code.Line("}");
        return code.ToString();
    }

    private static void Events(CodeText code, ScopeDefinition scope)
    {
        if (scope.Actions.Count == 0)
        {
            code.Line("    public override IReadOnlyList<WireEvent> Events { get; } = [];");
            return;
        }

        code.Line("    public override IReadOnlyList<WireEvent> Events { get; } =");
        code.Line("    [");
        foreach (var action in scope.Actions)
        {
            var form = action.Parameters.Select(p => $", FormParam.{p.Kind}(\"{p.Name}\")");
            code.Line($"        new({action.Code}, \"{action.Name}\"{string.Concat(form)}),");
        }

        code.Line("    ];");
    }

    // scope.OnChangeQuantity = quantity => view.Send(2, form => form.Int32("p.quantity", quantity));
    private static void Bind(CodeText code, WireAction action)
    {
        var start = $"        scope.{action.Name} = ";
        if (action.Parameters.Count == 0)
        {
            code.Line($"{start}() => view.Send({action.Code});");
            return;
        }

        var args = ArgumentNames(action.Parameters);
        var lambda = args.Count == 1 ? args[0] : $"({string.Join(", ", args)})";
        var writes = action.Parameters.Select((p, i) => $".{p.Kind}(\"{p.Name}\", {args[i]})").ToList();
        var oneLine = $"{start}{lambda} => view.Send({action.Code}, form => form{string.Concat(writes)});";
        if (oneLine.Length <= CodeText.Width)
        {
            code.Line(oneLine);
            return;
        }

        code.Line($"{start}{lambda} => view.Send({action.Code}, form => form");
        for (var i = 0; i < writes.Count; i++)
        {
            code.Line($"            {writes[i]}{(i < writes.Count - 1 ? string.Empty : ");")}");
        }
    }

    // The argument of "p.quantity" is "quantity": the last part of the name, in camel case.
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

    private static string WriteOf(WireMember member, string owner) => member switch
    {
        WireField { Type.Kind: WireKind.Value } field =>
            $"json.Value(\"{field.WireName}\", {owner}.{field.Name}, {field.Type.TypeName}Wire.Write)",
        WireField { Type: { Kind: WireKind.List, Element.Kind: WireKind.Value } } list =>
            $"json.Values(\"{list.WireName}\", {owner}.{list.Name}, {list.Type.Element!.TypeName}Wire.Write)",
        WireField { Type: { Kind: WireKind.List } } list =>
            $"json.{(list.Type.Element!.Kind == WireKind.Text ? "Texts" : "Messages")}(\"{list.WireName}\", {owner}.{list.Name})",
        WireField { Type.Kind: WireKind.Enum } field => $"json.Enum<{field.Type.TypeName}>(\"{field.WireName}\", {owner}.{field.Name})",
        WireField field => $"json.{field.Type.Kind}(\"{field.WireName}\", {owner}.{field.Name})",
        WireView view => $"json.View(\"{view.WireName}\", {owner}.{view.Name})",
        WireViews views => $"json.Views(\"{views.WireName}\", {owner}.{views.Name})",
        _ => throw new InvalidOperationException(member.GetType().Name),
    };

    private static string ReadOf(WireMember member) => member switch
    {
        WireField { Type.Kind: WireKind.Value } field => $"json.Value(\"{field.WireName}\", {field.Type.TypeName}Wire.Read)",
        WireField { Type: { Kind: WireKind.List, Element.Kind: WireKind.Value } } list =>
            $"json.Values(\"{list.WireName}\", {list.Type.Element!.TypeName}Wire.Read) ?? []",
        WireField { Type: { Kind: WireKind.List } } list =>
            $"json.{(list.Type.Element!.Kind == WireKind.Text ? "Texts" : "Messages")}(\"{list.WireName}\") ?? []",
        WireField { Type.Kind: WireKind.Enum } field => $"json.Enum<{field.Type.TypeName}>(\"{field.WireName}\"){Default(field.Type)}",
        WireField field => $"json.{field.Type.Kind}(\"{field.WireName}\"){Default(field.Type)}",
        WireView view => $"json.View<{view.Of ?? "Scope"}>(\"{view.WireName}\")",
        _ => throw new InvalidOperationException(member.GetType().Name),
    };

    // What a field that did not come reads as.
    private static string Default(WireType type) => type.IsOptional
        ? string.Empty
        : type.Kind switch
        {
            WireKind.Int32 or WireKind.Int64 or WireKind.Double or WireKind.Decimal => " ?? 0",
            WireKind.Boolean => " ?? false",
            WireKind.Text => " ?? string.Empty",
            _ => " ?? default",
        };

    private List<string> Usings(ScopeDefinition scope)
    {
        var usings = new List<string> { "Wdc.Cube.Remote", scope.Namespace };
        if (scope.Actions.Any(a => a.Parameters.Count > 0) || scope.Members.Any(m => m is WireView { Of: null }))
        {
            usings.Add("Wdc.Cube");
        }

        foreach (var member in scope.Members)
        {
            switch (member)
            {
                case WireField { Type.Kind: WireKind.Enum } field:
                    usings.Add(field.Type.Namespace!);
                    break;
                case WireView { Of: { } of }:
                    usings.Add(model.FindScope(of).Namespace);
                    break;
                case WireViews views:
                    usings.Add(model.FindScope(views.Of).Namespace);
                    break;
            }
        }

        usings.AddRange(scope.Usings);
        return usings;
    }
}
