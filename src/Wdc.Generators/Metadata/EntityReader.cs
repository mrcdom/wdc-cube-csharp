namespace Wdc.Generators;

/// <summary>
/// Reads one file of <c>entities/</c> into an <see cref="EntityDefinition"/>: the names turned into their C# forms,
/// the documentation into C# documentation, and the C# block (<c>"csharp"</c>) applied.
/// </summary>
internal sealed class EntityReader(CSharpTarget target)
{
    // The documented types, by the name the metadata gives them in "docs" and in the C# block's "usings".
    private static readonly Dictionary<string, GeneratedType> s_types = new(StringComparer.Ordinal)
    {
        ["entity"] = GeneratedType.Entity,
        ["criteria"] = GeneratedType.Criteria,
        ["orderBy"] = GeneratedType.OrderBy,
        ["contract"] = GeneratedType.Contract,
        ["repository"] = GeneratedType.Repository,
    };

    public EntityDefinition Read(string path, string json)
    {
        var source = $"{target.Source}/{path}";
        var file = JsonFields.Root(source, json);
        MetadataFormat.Check(file);

        var name = TypeName(file, "entity");
        if (Path.GetFileNameWithoutExtension(path) != name)
        {
            throw file.Error("entity", $"is {name}, but the file is named {Path.GetFileName(path)}: name it {name}.json.");
        }

        var entity = new EntityDefinition(name, Module(file), file.Text("table"), file.Text("alias"), source);
        ReadDocs(file.OptionalObject("docs"), entity);
        ReadKey(file.Object("key"), entity);
        foreach (var field in file.Objects("fields"))
        {
            ReadField(field, entity);
        }

        foreach (var reference in file.Objects("references"))
        {
            ReadReference(reference, entity);
        }

        foreach (var collection in file.Objects("collections"))
        {
            ReadCollection(collection, entity);
        }

        foreach (var filter in file.Objects("filters"))
        {
            ReadFilter(filter, entity);
        }

        foreach (var ordering in file.Objects("orderings"))
        {
            ReadOrdering(ordering, entity);
        }

        if (file.OptionalObject("csharp") is { } csharp)
        {
            ReadCSharp(csharp, entity);
        }

        file.Done(["$schema", .. MetadataFormat.Languages]);
        return entity;
    }

    private static void ReadDocs(JsonFields? docs, EntityDefinition entity)
    {
        if (docs is null)
        {
            return;
        }

        foreach (var (key, type) in s_types)
        {
            if (Doc(docs, key) is { } text)
            {
                entity.Docs[type] = text;
            }
        }

        entity.MappingDoc = Doc(docs, "mapping");
        docs.Done();
    }

    private void ReadKey(JsonFields key, EntityDefinition entity)
    {
        var name = MemberName(key, "name");
        entity.SetKey(new KeyMember(name, Type(key), key.OptionalText("column") ?? Naming.Snake(name),
            key.Flag("generated", absent: false), Doc(key, "doc")));
        key.Done();
    }

    private void ReadField(JsonFields field, EntityDefinition entity)
    {
        var name = MemberName(field, "name");
        entity.Members.Add(new ScalarMember(name, Type(field), field.OptionalText("column") ?? Naming.Snake(name),
            field.Flag("defaultProjection", absent: true), Doc(field, "doc")));
        field.Done();
    }

    private static void ReadReference(JsonFields reference, EntityDefinition entity)
    {
        entity.Members.Add(new ReferenceMember(MemberName(reference, "name"), TypeName(reference, "to"),
            reference.Text("column"), Doc(reference, "doc")));
        reference.Done();
    }

    private static void ReadCollection(JsonFields collection, EntityDefinition entity)
    {
        entity.Members.Add(new CollectionMember(MemberName(collection, "name"), TypeName(collection, "of"),
            collection.Text("column"), collection.Flag("cascadeDelete", absent: false), Doc(collection, "doc")));
        collection.Done();
    }

    // A filter over a field ("on", or the field of its own name), or a custom one, whose condition is written by hand.
    private void ReadFilter(JsonFields filter, EntityDefinition entity)
    {
        var name = MemberName(filter, "name");
        var match = filter.Text("match") switch
        {
            "equality" => Match.Equality,
            "comparable" => Match.Comparable,
            "text" => Match.Text,
            var other => throw filter.Error("match", $"is \"{other}\": it is \"equality\", \"comparable\" or \"text\"."),
        };
        var doc = Doc(filter, "doc");
        if (filter.Flag("custom", absent: false))
        {
            if (filter.OptionalText("on") is not null)
            {
                throw filter.Error("on", "cannot go with \"custom\": a custom filter is over no field.");
            }

            entity.Filters.Add(new FilterMember(name, match, On: null, Type(filter), doc));
        }
        else
        {
            if (filter.OptionalText("type") is not null)
            {
                throw filter.Error("type", "is only for a custom filter: a filter over a field has the field's type.");
            }

            var on = filter.OptionalText("on") is not null ? MemberName(filter, "on") : name;
            entity.Filters.Add(new FilterMember(name, match, on, CustomType: null, doc));
        }

        filter.Done();
    }

    // "by" lists the fields in order, each one prefixed with "-" when it sorts from the largest down.
    private static void ReadOrdering(JsonFields ordering, EntityDefinition entity)
    {
        var wire = ordering.Text("name");
        if (!Naming.IsWire(wire))
        {
            throw ordering.Error("name", $"is \"{wire}\": an ordering is named as on the wire, like MOST_RECENT_FIRST.");
        }

        var columns = new List<SortColumn>();
        foreach (var by in ordering.Texts("by"))
        {
            var descending = by.StartsWith('-');
            var field = descending ? by[1..] : by;
            if (!Naming.IsCamel(field))
            {
                throw ordering.Error("by", $"has \"{by}\": a field in camel case, with a \"-\" before it to sort descending.");
            }

            columns.Add(descending ? SortColumn.Desc(Naming.Pascal(field)) : SortColumn.Asc(Naming.Pascal(field)));
        }

        if (columns.Count == 0)
        {
            throw ordering.Error("by", "is missing or empty: an ordering sorts by at least one field.");
        }

        entity.Orderings.Add(new OrderingMember(Naming.PascalFromWire(wire), columns));
        ordering.Done();
    }

    private static void ReadCSharp(JsonFields csharp, EntityDefinition entity)
    {
        if (csharp.OptionalObject("usings") is { } usings)
        {
            foreach (var key in usings.Names())
            {
                if (!s_types.TryGetValue(key, out var type))
                {
                    throw usings.Error(key, $"is not a generated type: {string.Join(", ", s_types.Keys)}.");
                }

                foreach (var @namespace in usings.Texts(key))
                {
                    entity.AddUsing(type, @namespace);
                }
            }
        }

        csharp.Done();
    }

    private FieldType Type(JsonFields owner)
    {
        var type = owner.Text("type");
        if (type.StartsWith("enum:", StringComparison.Ordinal) && type["enum:".Length..] is var name && Naming.IsPascal(name))
        {
            return FieldType.Enum(name, target.NamespaceOfEnum(name, owner, "type"));
        }

        return type switch
        {
            "int32" => FieldType.Int32,
            "int64" => FieldType.Int64,
            "double" => FieldType.Double,
            "decimal" => FieldType.Decimal,
            "text" => FieldType.Text,
            "boolean" => FieldType.Boolean,
            "instant" => FieldType.Instant,
            "date" => FieldType.Date,
            "uuid" => FieldType.Uuid,
            "bytes" => FieldType.Bytes,
            _ => throw owner.Error("type", $"is \"{type}\": int32, int64, double, decimal, text, boolean, instant, date, "
                                            + "uuid, bytes, or enum:Name."),
        };
    }

    private static IReadOnlyList<string> Module(JsonFields file)
    {
        var module = file.Text("module");
        var levels = module.Split('/');
        if (!levels.All(Naming.IsCamel))
        {
            throw file.Error("module", $"is \"{module}\": names in camel case, separated by \"/\" (\"home/products\").");
        }

        return [.. levels.Select(Naming.Pascal)];
    }

    private static string TypeName(JsonFields owner, string property)
    {
        var name = owner.Text(property);
        return Naming.IsPascal(name)
            ? name
            : throw owner.Error(property, $"is \"{name}\": a type is named in Pascal case, like PurchaseItem.");
    }

    private static string MemberName(JsonFields owner, string property)
    {
        var name = owner.Text(property);
        return Naming.IsCamel(name)
            ? Naming.Pascal(name)
            : throw owner.Error(property, $"is \"{name}\": a field is named in camel case, as it travels, like buyDate.");
    }

    private static string? Doc(JsonFields owner, string property)
    {
        if (owner.OptionalText(property) is not { } markdown)
        {
            return null;
        }

        try
        {
            return DocText.ToCSharp(markdown);
        }
        catch (FormatException e)
        {
            throw owner.Error(property, e.Message);
        }
    }
}
