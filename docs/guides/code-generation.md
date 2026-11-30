# Generating entities, criteria and repositories

`Wdc.Generators` writes the code that [SQL repositories](sql-repositories.md) otherwise write by hand. You describe the
entities in a small program; it writes ordinary C# files that live in your repository, made to be read. What runs is
what you read: there are no attributes to interpret and nothing is generated during the build.

## Describe the model

Reference `Wdc.Generators` from the program that generates (a console project or a
[script](https://learn.microsoft.com/dotnet/core/sdk/file-based-apps)), not from the application. Nothing of it is
needed at run time.

```csharp
using Wdc.Generators;

var model = new DomainModel();

model.Entity("PurchaseAmendment", group: "Purchases", table: "purchase_amendment", alias: "pa")
    .Key("Id", FieldType.Int64, generated: true)
    .Field("Date", FieldType.Instant, column: "amend_date")
    .Field("Reason", FieldType.Text, doc: "Why: required.")
    .Reference("Purchase", to: "Purchase", column: "purchase_id")
    .Reference("Author", to: "User", column: "author_id")
    .Collection("Lines", of: "PurchaseAmendmentLine", column: "amendment_id", cascadeDelete: true)
    .Filter("PurchaseId", Match.Equality, on: "Purchase")
    .Filter("Date", Match.Comparable)
    .CustomFilter("UserId", Match.Equality, FieldType.Int64)
    .Ordering("OldestFirst", SortColumn.Asc("Id"))
    .Ordering("NewestFirst", SortColumn.Desc("Id"));

// Purchase, User and PurchaseAmendmentLine are described the same way.

model.Write(new CodeLayout(
    "Model.cs",                                   // named in the header of each file
    "Shop.Domain", "Shop.Domain",                 // folder and namespace of the domain
    "Shop.Persistence", "Shop.Persistence"));     // folder and namespace of the persistence
```

`Write` changes only the files that differ and returns their paths. `Render` returns the same content without writing:
a test that compares it with the files on disk fails when someone forgets to generate.

```csharp
foreach (var file in model.Render(layout, File.ReadAllText))
{
    Assert.Equal(file.Content, File.ReadAllText(file.Path).ReplaceLineEndings("\n"));
}
```

## What is written

For each entity:

| File | Where | What |
|---|---|---|
| `<Name>.cs` | domain, in the group's folder | The entity: its `Model` and properties. |
| `<Name>Criteria.cs` | domain | The criteria: one property per filter. |
| `<Name>OrderBy.cs` | domain | The orderings, as an enum. |
| `I<Name>Repository.cs` | domain | The repository's contract. |
| `<Name>Repository.cs` | persistence | The SQL repository: `Mapping` (table, columns, relations, orderings) and the conditions of the criteria. |

[The store sample](../../samples/WdcStore) is generated this way: read its
[description](../../samples/WdcStore/WdcStore.Generators/StoreModel.cs) beside a
[generated repository](../../samples/WdcStore/WdcStore.Persistence/PurchaseRepository.cs). A project made by
`dotnet new cube-blazor` too, from a script with one entity (`generate.cs`, run with `dotnet run generate.cs`).

## Code written by hand

Every generated class and interface has a custom area. What is between the two marks is kept, as it is, each time the
file is generated:

```csharp
public sealed class PurchaseAmendment : IKeyedEntity
{
    // ... generated: the model and the properties

    // <custom-code>
    public long? PurchaseId => Purchase?.Id;
    // </custom-code>
}
```

There go computed properties, methods of a repository's contract and their implementation, overrides such as `Insert`,
and the conditions of custom filters.

- **Outside the area, changes are lost** at the next generation. Change the description instead.
- **The marks stay.** A file without exactly one pair of them, or a file that was not generated, is never written over:
  generating fails, and nothing is written.
- **Imports** are written above the type, so a namespace your code needs is part of the description:
  `.Using(GeneratedType.Repository, "Wdc.Domain")`.

## The description

- **`Key`, `Field`:** the property's name and type. The column is the name in snake case unless `column` says another.
  A field left out of the default projection says `inDefaultProjection: false`. The types are those of `FieldType`, and
  `FieldType.Enum(name, namespace)` for an enum you wrote.
- **`Reference`, `Collection`:** the other entity, by name, and the column that holds the key: of this table in a
  reference, of the other in a collection.
- **`Filter`:** a criterion over the key, a value or a reference (`on`, the field of the same name when omitted).
  `Match` says what it can ask. Only what is declared can be filtered.
- **`CustomFilter`:** a criterion that is not a column. The repository calls `<Name>Condition(criteria, context)`, which
  you write in its custom area; until you do, the project does not compile.

  ```csharp
  private static ISqlFragment? UserIdCondition(PurchaseAmendmentCriteria criteria, FilterContext context)
  {
      // A subquery on the purchase's table; see "Translate the criteria" in the SQL repositories guide.
  }
  ```

- **`Ordering`:** a name and the fields it sorts by. The first is the default.
- **`Summary`, `MappingSummary`, `doc`:** the documentation comments of what is written.

Removing an entity from the description leaves its files: delete them.

## See also

- [SQL repositories](sql-repositories.md): what the generated code does, and how conditions are built.
- [Domain](../concepts/domain.md): models, projections, criteria.
