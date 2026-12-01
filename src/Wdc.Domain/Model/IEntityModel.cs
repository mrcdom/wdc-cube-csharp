namespace Wdc.Domain;

/// <summary>The untyped view of an entity model.</summary>
public interface IEntityModel
{
    /// <summary>The CLR type of the entity.</summary>
    Type EntityType { get; }

    /// <summary>The entity's name (the CLR type's name unless declared otherwise), used in messages and schemas.</summary>
    string Name { get; }

    /// <summary>Every field, in declaration order.</summary>
    IReadOnlyList<IFieldModel> Fields { get; }

    /// <summary>The key field, when declared.</summary>
    IFieldModel? Key { get; }
}
