namespace Wdc.Generators;

/// <summary>
/// Writes the wire of a value a scope holds: how it is written as a JSON object, and read back through its
/// constructor, the fields in order.
/// </summary>
internal sealed class ValueWireWriter(WireFiles files)
{
    public string Write(ValueDefinition value, IReadOnlyList<string> kept)
    {
        var usings = value.Fields.Select(f => f.Type.Namespace).OfType<string>()
            .Prepend(files.NamespaceOf(value.Module)).Prepend("Wdc.Cube.Remote");
        var code = files.Start(value.Source, usings, $"How a {value.Name} travels, inside the scopes that hold it.");
        code.Block($"public static class {value.Name}Wire", () =>
        {
            code.Block($"public static void Write(ScopeWriter json, {value.Name} value)", () =>
            {
                foreach (var field in value.Fields)
                {
                    code.Line($"{WireExpressions.WriteOf(field, "value")};");
                }
            });
            code.Line();
            code.Line($"public static {value.Name} Read(ScopeReader json) => new(");
            code.Indented(() =>
            {
                for (var i = 0; i < value.Fields.Count; i++)
                {
                    var end = i < value.Fields.Count - 1 ? "," : ");";
                    code.Line($"{WireExpressions.ReadOf(value.Fields[i])}{end}");
                }
            });
            code.Line();
            code.CustomArea(kept);
        });
        return code.ToString();
    }
}
