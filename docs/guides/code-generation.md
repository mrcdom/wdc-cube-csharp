# Generating models, criteria and mappings

`Wdc.Generators` writes, at compile time, the code that [SQL repositories](sql-repositories.md) otherwise write by
hand: the entity model, the criteria, the table mapping and the translation of the criteria. What it generates is
ordinary C#, with no reflection, and the hand-written form keeps working beside it.

The domain says nothing about storage. Tables, columns and relations are declared on the repositories.

## Packages

Add `Wdc.Generators` to the projects that hold the entities, the criteria and the repositories. It brings the
attributes and the generator; it adds no other dependency.

## Entities

Mark the class with `[Entity]` and make it `partial`. Its properties are its fields:

```csharp
[Entity]
public sealed partial class Purchase
{
    public long? Id { get; set; }

    public DateTimeOffset? BuyDate { get; set; }

    public User? User { get; set; }

    public List<PurchaseItem>? Items { get; set; }

    // A shortcut to the referenced key: computed from another property, so not a field.
    public long? UserId => User?.Id;
}
```

The generator adds `public static readonly EntityModel<Purchase> Model` and implements `IKeyedEntity`.

- **A field** is a public property with a getter and a setter that holds its own value: automatic, or using the `field`
  keyword. Fields are named in camel case (`buyDate`) and kept in declaration order.
- **Not a field:** a property computed from others, with or without a setter. One that stores its value in a private
  field written by hand gets the warning `WDCG006`: use `field` instead.
- **Types:** the nullable scalars (`int?`, `long?`, `double?`, `decimal?`, `bool?`, `string?`, `DateTimeOffset?`,
  `DateOnly?`, `Guid?`, an `enum?`, `byte[]?`), another entity (a reference) and `List<>` of an entity (a collection).
  A field must be nullable: one left out of a projection is null.
- **The key** is `Id`. A `byte[]` field is fetched only when a projection asks for it.

Exceptions are said on the class:

```csharp
[Entity(Key = nameof(Code), OutOfDefaultProjection = [nameof(Password)], Ignore = [nameof(Selected)])]
public sealed partial class User { /* ... */ }
```

## Criteria

What can be filtered is what the criteria class declares, as `partial` properties:

```csharp
public sealed partial class PurchaseCriteria : Criteria<PurchaseCriteria, Purchase, PurchaseOrderBy>
{
    public partial ComparableCriterion<PurchaseCriteria, long?> PurchaseId { get; }

    public partial ComparableCriterion<PurchaseCriteria, DateTimeOffset?> BuyDate { get; }

    public partial Criterion<PurchaseCriteria, long?> UserId { get; }

    public partial TextCriterion<PurchaseCriteria> CustomerName { get; }
}
```

The generator writes the constructor and each property's body; the class declares no constructor of its own. The kind
of value comes from the criterion's type, and the name on the wire is the property's in camel case (`purchaseId`).

When a collection of an entity is projected, the projection can carry that entity's criteria. The generator finds the
class that filters it; when there is more than one, name it in `[Entity(Criteria = typeof(...))]`.

## Repositories

`[SqlTable]` gives the entity, its table and the prefix of the table's aliases. The relations are declared beside it:

```csharp
[SqlTable(typeof(Purchase), "purchase", "pu", GeneratedKey = true)]
[Reference(nameof(Purchase.User), "user_id")]
[Collection(nameof(Purchase.Items), "purchase_id", CascadeDelete = true)]
public sealed partial class PurchaseRepository(Database database)
    : SqlRepository<Purchase, PurchaseCriteria, long>(database, Mapping), IPurchaseRepository
{
    private static partial IReadOnlyList<SortSpec> Sorting(PurchaseOrderBy order) => order switch
    {
        PurchaseOrderBy.NewestFirst => [SortSpec.Desc("id")],
        _ => [SortSpec.Asc("id")],
    };

    private static partial ISqlFragment? CustomerNameCondition(PurchaseCriteria criteria, FilterContext t)
    {
        // A subquery on the user's table; see "Translate the criteria" in the SQL repositories guide.
    }
}
```

The generator adds `public static readonly EntityMapping<Purchase> Mapping`.

- **Columns:** each scalar field in snake case (`buyDate` → `buy_date`). Another name:
  `[Column(nameof(User.UserName), "login")]`. `GeneratedKey` says the database assigns the key.
- **Relations:** `[Reference]` names the column of this table that holds the referenced key; `[Collection]`, the column
  of the children's table that holds this key. The child's repository is the one with `[SqlTable]` for that entity;
  name it in `Repository` when there are several, or when it is written by hand or in another project.
- **Criteria translated for you:** one named like a scalar field, like a reference plus `Id` (`UserId` filters the
  reference's column), or `Id` or the entity's name plus `Id` (the key). Under another name:
  `[Criterion(nameof(TaskCriteria.TaskId), "id")]`.
- **The rest is written by hand.** A criterion that is no column requires `<Name>Condition`, and a criteria with an
  ordering requires `Sorting`. Both are `partial` methods that the compiler demands, so a criterion is never left
  untranslated by forgetting. Return `null` when the criterion asks nothing (`FilterContext.Asks`).
- `anyOf` groups are handled by the generated conditions.

## Projects

The entities may be in another project than the repositories. The domain project then needs the generator too: what it
writes on each entity is how the repositories' project knows the entity's fields.

## Diagnostics

| Id | Meaning |
|---|---|
| `WDCG001` | The class must be `partial`, not nested and not generic. |
| `WDCG002` | A property's type is not a field type. Ignore it, or change it. |
| `WDCG003` | The entity has no key. |
| `WDCG004` | An attribute names something that does not exist. |
| `WDCG005` | A field is not nullable. |
| `WDCG006` | Warning: a property with hand-written storage is not taken as a field. |
| `WDCG007` | An entity cannot derive from a class. |
| `WDCG008` | A criteria with partial criteria declares a constructor. |
| `WDCG009` | A partial criterion has an unsupported type or a setter. |
| `WDCG010` | `[SqlTable]` on a class that is not a repository of that entity. |
| `WDCG011` | The repository's entity has no `[Entity]`. |
| `WDCG012` | A reference or collection of the entity is not declared on the repository. |
| `WDCG013` | No repository, or more than one, maps the child of a relation. |
| `WDCG014` | More than one class filters the child of a collection. |

## See also

- [SQL repositories](sql-repositories.md): the same declarations written by hand, and how conditions are built.
- [Domain](../concepts/domain.md): models, projections, criteria.
