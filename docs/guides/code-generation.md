# Generating entities, criteria and repositories

`Wdc.Generators` writes the code that [SQL repositories](sql-repositories.md) otherwise write by hand. You describe the
entities in JSON metadata files; it writes ordinary C# files that live in your repository, made to be read. What runs
is what you read: there are no attributes to interpret and nothing is generated during the build.

The metadata does not depend on C#: the same files can drive the generator of another language. Its format is in
the [metadata format reference](../reference/metadata-format.md).

## Describe the entities

A metadata folder holds one file per entity in `entities/`, and in `targets/csharp.json` where the C# files go:

```json
{
  "$schema": "https://raw.githubusercontent.com/mrcdom/wdc-cube-csharp/main/src/Wdc.Generators/Schema/entity.schema.json",
  "format": 1,
  "entity": "PurchaseAmendment",
  "module": "purchases",
  "table": "purchase_amendment",
  "alias": "pa",
  "key": { "name": "id", "type": "int64", "generated": true },
  "fields": [
    { "name": "date", "type": "instant", "column": "amend_date" },
    { "name": "reason", "type": "text", "doc": "Why: required." }
  ],
  "references": [
    { "name": "purchase", "to": "Purchase", "column": "purchase_id" },
    { "name": "author", "to": "User", "column": "author_id" }
  ],
  "collections": [
    { "name": "lines", "of": "PurchaseAmendmentLine", "column": "amendment_id", "cascadeDelete": true }
  ],
  "filters": [
    { "name": "purchaseId", "match": "equality", "on": "purchase" },
    { "name": "date", "match": "comparable" },
    { "name": "userId", "match": "equality", "custom": true, "type": "int64" }
  ],
  "orderings": [
    { "name": "OLDEST_FIRST", "by": ["id"] },
    { "name": "NEWEST_FIRST", "by": ["-id"] }
  ]
}
```

```json
{
  "$schema": "https://raw.githubusercontent.com/mrcdom/wdc-cube-csharp/main/src/Wdc.Generators/Schema/csharp-target.schema.json",
  "format": 1,
  "source": "metadata",
  "domain": { "directory": "../Shop.Domain", "namespace": "Shop.Domain" },
  "persistence": { "directory": "../Shop.Persistence", "namespace": "Shop.Persistence" }
}
```

With `"$schema"`, the editor checks each file as you write it and completes its properties.

## Generate

Reference `Wdc.Generators` from the program that generates (a console project or a
[script](https://learn.microsoft.com/dotnet/core/sdk/file-based-apps)), not from the application. Nothing of it is
needed at run time.

```csharp
#:package Wdc.Generators

using Wdc.Generators;

foreach (var path in CodeGenerator.Write("metadata"))
{
    Console.WriteLine($"wrote {path}");
}
```

`Write` changes only the files that differ and returns their paths. `Render` returns the same content without writing:
a test that compares it with the files on disk fails when someone forgets to generate.

```csharp
foreach (var file in CodeGenerator.Render("metadata", File.ReadAllText))
{
    Assert.Equal(file.Content, File.ReadAllText(file.Path).ReplaceLineEndings("\n"));
}
```

A mistake in the metadata throws `ModelException` before anything is written, naming the file and the property:
`metadata/entities/PurchaseAmendment.json: there is no field named dates.`

## What is written

For each entity:

| File | Where | What |
|---|---|---|
| `<Name>.cs` | domain, in the module's folder | The entity: its `Model` and properties. |
| `<Name>Criteria.cs` | domain | The criteria: one property per filter. |
| `<Name>OrderBy.cs` | domain | The orderings, as an enum. |
| `I<Name>Repository.cs` | domain | The repository's contract. |
| `<Name>Repository.cs` | persistence | The SQL repository: `Mapping` (table, columns, relations, orderings) and the conditions of the criteria. |

[The store sample](../../samples/WdcStore) is generated this way: read its
[metadata](../../samples/WdcStore/WdcStore.Generators/Metadata) beside a
[generated repository](../../samples/WdcStore/WdcStore.Persistence/PurchaseRepository.cs). A project made by
`dotnet new cube-blazor` too, from its `metadata/` folder and a script (`generate.cs`, run with
`dotnet run generate.cs`).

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

- **Outside the area, changes are lost** at the next generation. Change the metadata instead.
- **The marks stay.** A file without exactly one pair of them, or a file that was not generated, is never written over:
  generating fails, and nothing is written.
- **Imports** are written above the type, so a namespace your code needs goes in the entity's C# block:
  `"csharp": { "usings": { "repository": ["Wdc.Domain"] } }`.
- **A custom filter** (`"custom": true`) is not a column. The repository calls `<Name>Condition(criteria, context)`,
  which you write in its custom area; until you do, the project does not compile.

  ```csharp
  private static ISqlFragment? UserIdCondition(PurchaseAmendmentCriteria criteria, FilterContext context)
  {
      // A subquery on the purchase's table; see "Translate the criteria" in the SQL repositories guide.
  }
  ```

Removing an entity's file leaves its generated files: delete them.

## The wires of the scopes

A remote view draws on the client a scope that lives on the host: the host writes the scope as JSON, and the client
reads it back into the same scope class and turns its actions into events. `ScopeModel` writes that code, one wire per
scope, from a description in the same program. The scopes themselves stay written by hand.

```csharp
var scopes = new ScopeModel();

scopes.Scope("CartLineScope", vid: "5d9e3c7a1f42", "Shop.Presentation.Cart")
    .Field("ProductId", WireType.Int64)
    .Field("Name", WireType.Text)
    .Field("Quantity", WireType.Int32)
    .Action("OnChangeQuantity", code: 2, Param.Int32("p.quantity"))
    .Action("OnRemove", code: 1);

scopes.Scope("CartScope", vid: "7eb485e5f843", "Shop.Presentation.Cart")
    .Views("Lines", of: "CartLineScope")
    .Field("TotalLabel", WireType.Text)
    .Field("ErrorMessage", WireType.Message)
    .Action("OnBuy", code: 1);

scopes.Write(new WireLayout("Model.cs", "Shop.Presentation/Wire", "Shop.Presentation.Wire", "ShopWires"));
```

- **`vid`:** the id of the client component that draws the scope, 12 hex digits.
- **`Field`:** a property with `Set`, by its name; on the wire, in camel case. Numbers, flags and text read as their
  default when they do not come, unless `.Optional` (`WireType.Text.Optional` is a `string?`). A record the scope holds
  is described with `scopes.Value(name, namespace)` and used as `WireType.Value(name)`; lists hold texts, messages or
  values (`WireType.ListOf(...)`). A property left out stays on the host (a password).
  No field may be named `Id`: on the wire it would clash with `id`, the view's own id.
- **`View`, `Views`:** a child scope, or a `ScopeList<T>`, each drawn by a view of its own.
- **`Action`:** the event the client sends, and the values of its form, in the order of the action's arguments.

Each wire (`CartScopeWire`) writes the scope, reads it, binds its actions, and lists its events; `ShopWires.Catalog`
holds them all. A field or an action the scope does not have, or of another type, does not compile.

The presenter binds the same codes, which is how the host knows what an event runs:

```csharp
line.OnChangeQuantity = Action(2, FormParam.Int32("p.quantity"), q => ChangeQuantity(id, q), target: line);
```

Since the code is written in both places, a test compares them on the screens the application shows:

```csharp
Assert.Empty(WireCheck.Events(app.Scope, ShopWires.Catalog));
```

## See also

- [Metadata format](../reference/metadata-format.md): every property of the entity files and of the C# target.
- [SQL repositories](sql-repositories.md): what the generated code does, and how conditions are built.
- [Domain](../concepts/domain.md): models, projections, criteria.
