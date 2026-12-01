namespace Wdc.Generators;

/// <summary>
/// Writes the entity class: its <c>EntityModel</c>, one property per field, and its key for <c>IKeyedEntity</c>.
/// </summary>
/// <remarks>
/// <code>
/// public sealed class Purchase : IKeyedEntity
/// {
///     public static readonly EntityModel&lt;Purchase&gt; Model = EntityModel.For(() => new Purchase())
///         .Key(ValueKinds.Int64, "id", p => p.Id, (p, value) => p.Id = value)
///         .Reference("user", p => p.User, (p, value) => p.User = value, () => User.Model)
///         .Build();
///
///     public long? Id { get; set; }
///     public User? User { get; set; }
///
///     object? IKeyedEntity.Key => Id;
/// }
/// </code>
/// </remarks>
internal sealed class EntityWriter(EntityFiles files)
{
    public string Write(EntityDefinition entity, IReadOnlyList<string> kept)
    {
        var @namespace = files.DomainNamespaceOf(entity);
        var code = files.Start(entity, GeneratedType.Entity, @namespace, Usings(entity));
        code.Block($"public sealed class {entity.Name} : IKeyedEntity", () =>
        {
            WriteModel(code, entity);
            foreach (var member in entity.Members)
            {
                code.Line();
                code.Doc(member.Doc);
                code.Line($"public {PropertyType(member)}? {member.Name} {{ get; set; }}");
            }

            code.Line();
            code.Line($"object? IKeyedEntity.Key => {entity.KeyField!.Name};");
            code.Line();
            code.CustomArea(kept);
        });
        return code.ToString();
    }

    // The model: one line per field, each with the field's name on the wire, its getter and its setter.
    private static void WriteModel(CodeText code, EntityDefinition entity)
    {
        var name = entity.Name;
        var e = LambdaParameter(name);
        code.Line($"public static readonly EntityModel<{name}> Model = EntityModel.For(() => new {name}())");
        code.Indented(() =>
        {
            foreach (var member in entity.Members)
            {
                var access = $"\"{Naming.Camel(member.Name)}\", {e} => {e}.{member.Name}, ({e}, value) => {e}.{member.Name} = value";
                switch (member)
                {
                    case KeyMember key:
                        code.Line($".Key({key.Type.ValueKind}, {access})");
                        break;
                    case ScalarMember scalar:
                        var projection = scalar.InDefaultProjection ? string.Empty : ", inDefaultProjection: false";
                        code.Line($".Field({scalar.Type.ValueKind}, {access}{projection})");
                        break;
                    case ReferenceMember reference:
                        CallWithModel(code, $".Reference({access}", $"() => {reference.Target}.Model)");
                        break;
                    case CollectionMember collection:
                        CallWithModel(code, $".Collection({access}",
                            $"() => {collection.Target}.Model, () => new {collection.Target}Criteria())");
                        break;
                }
            }

            code.Line(".Build();");
        });
    }

    // A relation's call, with the models it points at on the next line when the whole call does not fit in one.
    private static void CallWithModel(CodeText code, string call, string models)
    {
        if (code.Fits($"{call}, {models}"))
        {
            code.Line($"{call}, {models}");
            return;
        }

        code.Line($"{call},");
        code.Indented(() => code.Line(models));
    }

    private static string PropertyType(Member member) => member switch
    {
        ScalarMember scalar => scalar.Type.TypeName,
        ReferenceMember reference => reference.Target,
        CollectionMember collection => $"List<{collection.Target}>",
        _ => throw new ModelException($"Unknown member {member.Name}."),
    };

    // The lambdas of the model name the entity by the initial of the last word of its name: "a" for PurchaseAmendment.
    private static string LambdaParameter(string entityName)
    {
        var lastWord = entityName.AsSpan().LastIndexOfAnyInRange('A', 'Z');
        return char.ToLowerInvariant(entityName[Math.Max(lastWord, 0)]).ToString();
    }

    // Wdc.Domain, and the namespaces of the entities it points at and of the enums its fields hold.
    private IEnumerable<string> Usings(EntityDefinition entity)
    {
        yield return "Wdc.Domain";
        foreach (var member in entity.Members)
        {
            switch (member)
            {
                case ScalarMember { Type.Namespace: { } enumNamespace }:
                    yield return enumNamespace;
                    break;
                case ReferenceMember reference:
                    yield return files.DomainNamespaceOf(files.Model.Find(reference.Target));
                    break;
                case CollectionMember collection:
                    yield return files.DomainNamespaceOf(files.Model.Find(collection.Target));
                    break;
            }
        }
    }
}
