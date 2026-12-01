namespace Wdc.Generators;

/// <summary>
/// Writes the enum of the entity's orderings, the default first. It has no custom area: an enum takes nothing written
/// by hand.
/// </summary>
internal sealed class OrderByWriter(EntityFiles files)
{
    public string Write(EntityDefinition entity)
    {
        var code = files.Start(entity, GeneratedType.OrderBy, files.DomainNamespaceOf(entity), []);
        code.Block($"public enum {entity.Name}OrderBy", () =>
        {
            foreach (var ordering in entity.Orderings)
            {
                code.Line($"{ordering.Name},");
            }
        });
        return code.ToString();
    }
}
