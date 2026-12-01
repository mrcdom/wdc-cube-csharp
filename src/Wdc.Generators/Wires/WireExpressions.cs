namespace Wdc.Generators;

/// <summary>
/// How one field is written to the JSON of its view (<c>ScopeWriter</c>) and read back from it (<c>ScopeReader</c>):
/// the same for the fields of a scope and those of a value.
/// </summary>
internal static class WireExpressions
{
    /// <summary>The call that writes the field of <paramref name="owner"/> (<c>scope</c> or <c>value</c>).</summary>
    public static string WriteOf(WireMember member, string owner) => member switch
    {
        WireField { Type.Kind: WireKind.Value } field =>
            $"json.Value(\"{field.WireName}\", {owner}.{field.Name}, {field.Type.TypeName}Wire.Write)",
        WireField { Type: { Kind: WireKind.List, Element.Kind: WireKind.Value } } list =>
            $"json.Values(\"{list.WireName}\", {owner}.{list.Name}, {list.Type.Element!.TypeName}Wire.Write)",
        WireField { Type.Kind: WireKind.List } list =>
            $"json.{ListMethod(list.Type)}(\"{list.WireName}\", {owner}.{list.Name})",
        WireField { Type.Kind: WireKind.Enum } field => $"json.Enum<{field.Type.TypeName}>(\"{field.WireName}\", {owner}.{field.Name})",
        WireField field => $"json.{field.Type.Kind}(\"{field.WireName}\", {owner}.{field.Name})",
        WireView view => $"json.View(\"{view.WireName}\", {owner}.{view.Name})",
        WireViews views => $"json.Views(\"{views.WireName}\", {owner}.{views.Name})",
        _ => throw new InvalidOperationException(member.GetType().Name),
    };

    /// <summary>The expression that reads the field, with the default of a field that did not come.</summary>
    public static string ReadOf(WireMember member) => member switch
    {
        WireField { Type.Kind: WireKind.Value } field => $"json.Value(\"{field.WireName}\", {field.Type.TypeName}Wire.Read)",
        WireField { Type: { Kind: WireKind.List, Element.Kind: WireKind.Value } } list =>
            $"json.Values(\"{list.WireName}\", {list.Type.Element!.TypeName}Wire.Read) ?? []",
        WireField { Type.Kind: WireKind.List } list => $"json.{ListMethod(list.Type)}(\"{list.WireName}\") ?? []",
        WireField { Type.Kind: WireKind.Enum } field => $"json.Enum<{field.Type.TypeName}>(\"{field.WireName}\"){Default(field.Type)}",
        WireField field => $"json.{field.Type.Kind}(\"{field.WireName}\"){Default(field.Type)}",
        WireView view => $"json.View<{view.Of ?? "Scope"}>(\"{view.WireName}\")",
        _ => throw new InvalidOperationException(member.GetType().Name),
    };

    private static string ListMethod(WireType list) => list.Element!.Kind == WireKind.Text ? "Texts" : "Messages";

    // What a field that did not come reads as: nothing for an optional one, else the zero of its kind.
    private static string Default(WireType type) => type.IsOptional
        ? string.Empty
        : type.Kind switch
        {
            WireKind.Int32 or WireKind.Int64 or WireKind.Double or WireKind.Decimal => " ?? 0",
            WireKind.Boolean => " ?? false",
            WireKind.Text => " ?? string.Empty",
            _ => " ?? default",
        };
}
