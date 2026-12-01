namespace Wdc.Generators;

/// <summary>
/// Reads the files of <c>scopes/</c> and <c>values/</c>: how each scope travels (its fields and child views, in order,
/// and its actions) and the fields of each value a scope holds.
/// </summary>
/// <remarks>
/// The type of a field is written as text: <c>int32</c>, <c>int64</c>, <c>double</c>, <c>decimal</c>, <c>boolean</c>,
/// <c>text</c>, <c>instant</c>, <c>date</c> (each with <c>?</c> when it may not come), <c>enum:Name</c>,
/// <c>message</c>, the name of a value (<c>ProductCard</c>), <c>list&lt;text&gt;</c>, <c>list&lt;message&gt;</c>,
/// <c>list&lt;ProductCard&gt;</c>; and, in a scope, <c>view</c> (a child scope of any kind),
/// <c>view&lt;RowScope&gt;</c> and <c>views&lt;RowScope&gt;</c> (a list of child scopes).
/// </remarks>
internal sealed class ScopeMetadataReader(CSharpTarget target)
{
    public ScopeDefinition ReadScope(string path, string json)
    {
        var source = $"{target.Source}/{path}";
        var file = JsonFields.Root(source, json);
        MetadataFormat.Check(file);

        var name = MetadataNames.TypeName(file, "scope");
        MetadataNames.CheckFileName(file, path, "scope", name);
        var vid = file.Text("vid");
        if (vid.Length != 12 || !vid.All(char.IsAsciiHexDigitLower))
        {
            throw file.Error("vid", $"is \"{vid}\": the id of the client component is 12 hex digits, lowercase.");
        }

        var scope = new ScopeDefinition(name, vid, MetadataNames.Module(file), source);
        foreach (var field in file.Objects("fields"))
        {
            scope.Members.Add(ReadMember(field, viewsAllowed: true));
        }

        foreach (var action in file.Objects("actions"))
        {
            scope.Actions.Add(ReadAction(action));
        }

        if (file.OptionalObject("csharp") is { } csharp)
        {
            scope.Usings.AddRange(csharp.Texts("usings"));
            csharp.Done();
        }

        file.Done(["$schema", .. MetadataFormat.Languages]);
        return scope;
    }

    public ValueDefinition ReadValue(string path, string json)
    {
        var source = $"{target.Source}/{path}";
        var file = JsonFields.Root(source, json);
        MetadataFormat.Check(file);

        var name = MetadataNames.TypeName(file, "value");
        MetadataNames.CheckFileName(file, path, "value", name);
        var value = new ValueDefinition(name, MetadataNames.Module(file), source);
        foreach (var field in file.Objects("fields"))
        {
            value.Fields.Add((WireField)ReadMember(field, viewsAllowed: false));
        }

        if (value.Fields.Count == 0)
        {
            throw file.Error("fields", "is missing or empty: a value has at least one field.");
        }

        file.Done(["$schema", .. MetadataFormat.Languages]);
        return value;
    }

    private WireMember ReadMember(JsonFields field, bool viewsAllowed)
    {
        var name = MetadataNames.MemberName(field, "name");
        var type = field.Text("type");
        WireMember member;
        if (ChildViews(type) is { } views)
        {
            if (!viewsAllowed)
            {
                throw field.Error("type", $"is \"{type}\": a value holds no views.");
            }

            member = views.Many ? new WireViews(name, views.Of!) : new WireView(name, views.Of);
        }
        else
        {
            member = new WireField(name, Type(field, type));
        }

        field.Done();
        return member;
    }

    // "view", "view<RowScope>" or "views<RowScope>"; null for any other type.
    private static (bool Many, string? Of)? ChildViews(string type)
    {
        if (type == "view")
        {
            return (false, null);
        }

        foreach (var (prefix, many) in new[] { ("view<", false), ("views<", true) })
        {
            if (type.StartsWith(prefix, StringComparison.Ordinal) && type.EndsWith('>') && type[prefix.Length..^1] is var of
                && Naming.IsPascal(of))
            {
                return (many, of);
            }
        }

        return null;
    }

    private WireType Type(JsonFields field, string type)
    {
        if (type.StartsWith("list<", StringComparison.Ordinal) && type.EndsWith('>'))
        {
            var element = Type(field, type["list<".Length..^1]);
            if (element.Kind is not (WireKind.Text or WireKind.Message or WireKind.Value) || element.IsOptional && element.Kind == WireKind.Text)
            {
                throw field.Error("type", $"is \"{type}\": a list holds texts, messages or values.");
            }

            return WireType.ListOf(element);
        }

        var optional = type.EndsWith('?');
        var plain = optional ? type[..^1] : type;
        var read = plain switch
        {
            "int32" => WireType.Int32,
            "int64" => WireType.Int64,
            "double" => WireType.Double,
            "decimal" => WireType.Decimal,
            "boolean" => WireType.Boolean,
            "text" => WireType.Text,
            "instant" => WireType.Instant,
            "date" => WireType.Date,
            "message" => WireType.Message,
            _ when plain.StartsWith("enum:", StringComparison.Ordinal) && Naming.IsPascal(plain["enum:".Length..]) =>
                WireType.Enum(plain["enum:".Length..], target.NamespaceOfEnum(plain["enum:".Length..], field, "type")),
            _ when Naming.IsPascal(plain) => WireType.Value(plain),
            _ => throw field.Error("type", $"is \"{type}\": int32, int64, double, decimal, boolean, text, instant, date, "
                                           + "enum:Name, message, a value's name, list<...>, view, view<Scope> or views<Scope>."),
        };
        if (!optional)
        {
            return read;
        }

        return read.Kind is WireKind.Message or WireKind.Value
            ? throw field.Error("type", $"is \"{type}\": a {plain} may always be absent; write it without \"?\".")
            : read.Optional;
    }

    private static WireAction ReadAction(JsonFields action)
    {
        var name = MetadataNames.MemberName(action, "name");
        var code = action.Number("code");
        var parameters = new List<Param>();
        foreach (var parameter in action.Objects("params"))
        {
            var formName = parameter.Text("name");
            var type = parameter.Text("type");
            parameters.Add(type switch
            {
                "int32" => Param.Int32(formName),
                "int64" => Param.Int64(formName),
                "double" => Param.Double(formName),
                "decimal" => Param.Decimal(formName),
                "boolean" => Param.Boolean(formName),
                "text" => Param.Text(formName),
                "secret" => Param.Secret(formName),
                _ => throw parameter.Error("type", $"is \"{type}\": int32, int64, double, decimal, boolean, text or secret."),
            });
            parameter.Done();
        }

        action.Done();
        return new WireAction(name, code, parameters);
    }
}
