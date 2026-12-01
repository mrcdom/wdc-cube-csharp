namespace Wdc.Generators;

/// <summary>
/// Reads the names of a metadata file, refusing one in the wrong case, and turns them into their C# forms.
/// </summary>
internal static class MetadataNames
{
    /// <summary>A type: in Pascal case, as it is in C#.</summary>
    public static string TypeName(JsonFields owner, string property)
    {
        var name = owner.Text(property);
        return Naming.IsPascal(name)
            ? name
            : throw owner.Error(property, $"is \"{name}\": a type is named in Pascal case, like PurchaseItem.");
    }

    /// <summary>A field, a filter or an action: in camel case, as it travels; in Pascal case in C#.</summary>
    public static string MemberName(JsonFields owner, string property)
    {
        var name = owner.Text(property);
        return Naming.IsCamel(name)
            ? Naming.Pascal(name)
            : throw owner.Error(property, $"is \"{name}\": a member is named in camel case, as it travels, like buyDate.");
    }

    /// <summary>A module, one Pascal-case name per level; none when the property is absent.</summary>
    public static IReadOnlyList<string> Module(JsonFields file)
    {
        if (file.OptionalText("module") is not { } module)
        {
            return [];
        }

        var levels = module.Split('/');
        if (!levels.All(Naming.IsCamel))
        {
            throw file.Error("module", $"is \"{module}\": names in camel case, separated by \"/\" (\"home/products\").");
        }

        return [.. levels.Select(Naming.Pascal)];
    }

    /// <summary>The file holds the type of its own name: <c>entities/Purchase.json</c> describes Purchase.</summary>
    public static void CheckFileName(JsonFields file, string path, string property, string name)
    {
        if (Path.GetFileNameWithoutExtension(path) != name)
        {
            throw file.Error(property, $"is {name}, but the file is named {Path.GetFileName(path)}: name it {name}.json.");
        }
    }
}
