namespace Wdc.Generators;

/// <summary>Writes the class that lists the wire of every scope (<c>StoreWires.Catalog</c>).</summary>
internal sealed class CatalogWriter(WireFiles files)
{
    public string Write(IReadOnlyList<string> kept)
    {
        var code = files.Start(files.ScopesSource, ["Wdc.Cube.Remote"], $"The wires of every scope described in {files.ScopesSource}.");
        code.Block($"public static class {files.Wires.Catalog}", () =>
        {
            code.Line("public static WireCatalog Catalog { get; } = new(");
            code.Line("[");
            code.Indented(() =>
            {
                foreach (var scope in files.Model.Scopes)
                {
                    code.Line($"new {scope.Name}Wire(),");
                }
            });
            code.Line("]);");
            code.Line();
            code.CustomArea(kept);
        });
        return code.ToString();
    }
}
