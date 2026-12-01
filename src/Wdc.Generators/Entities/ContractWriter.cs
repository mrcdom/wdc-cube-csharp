namespace Wdc.Generators;

/// <summary>
/// Writes the repository's contract: <c>IRepository</c> of the entity, its criteria and its key, which the presenters
/// depend on, with room for operations written by hand.
/// </summary>
internal sealed class ContractWriter(EntityFiles files)
{
    public string Write(EntityDefinition entity, IReadOnlyList<string> kept)
    {
        var name = entity.Name;
        var code = files.Start(entity, GeneratedType.Contract, files.DomainNamespaceOf(entity), ["Wdc.Domain"]);
        var key = entity.KeyField!.Type.TypeName;
        code.Declaration($"public interface I{name}Repository", $"IRepository<{name}, {name}Criteria, {key}>");
        code.Line("{");
        code.Indented(() => code.CustomArea(kept));
        code.Line("}");
        return code.ToString();
    }
}
