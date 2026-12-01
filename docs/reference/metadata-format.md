# Metadata format

This is the reference for the metadata a Cube application describes its entities in: JSON files that say nothing
about a programming language, from which the generator of each language writes that language's code. It is written so
that a generator can be built in another language from the same files. The C# generator is `Wdc.Generators`; the
[code generation guide](../guides/code-generation.md) shows how to use it.

Format version: **1**. The JSON Schemas are in
[`src/Wdc.Generators/Schema`](https://github.com/mrcdom/wdc-cube-csharp/tree/main/src/Wdc.Generators/Schema):
`entity.schema.json` and `csharp-target.schema.json`. A file that names one in `"$schema"` is checked by the editor
as it is written.

Contents:

1. [The folder](#the-folder)
2. [Names](#names)
3. [Value types](#value-types)
4. [Documentation texts](#documentation-texts)
5. [An entity](#an-entity)
6. [Language blocks](#language-blocks)
7. [The C# target](#the-c-target)
8. [What a generator checks](#what-a-generator-checks)

## The folder

```text
metadata/
  entities/
    Purchase.json        one file per entity, named after it
    PurchaseItem.json
  targets/
    csharp.json          where the C# code goes (one file per language)
```

Every file is a JSON object (no comments, no trailing commas) with `"format": 1`. A property the format does not
define is an error, so that a misspelled name is reported instead of ignored. `"$schema"` is allowed everywhere.

## Names

The files name things the way they travel on the wire, so that every language reads the same names:

| What | Form | Example | C# |
|---|---|---|---|
| An entity, a type | Pascal case | `PurchaseItem` | `PurchaseItem` |
| A field, a filter | camel case, as it travels | `buyDate` | `BuyDate` |
| An ordering | upper case with `_`, as it travels | `MOST_RECENT_FIRST` | `MostRecentFirst` |
| A module | camel case, levels split by `/` | `home/products` | namespace `….Home.Products` |
| A table, a column | as in the database | `purchase_item` | `purchase_item` |

A column left out is the field's name in snake case (`buyDate` is `buy_date`).

## Value types

| Type | Value | C# |
|---|---|---|
| `int32` | 32-bit integer | `int?` |
| `int64` | 64-bit integer | `long?` |
| `double` | double-precision number | `double?` |
| `decimal` | exact decimal (money) | `decimal?` |
| `text` | text | `string?` |
| `boolean` | true or false | `bool?` |
| `instant` | a moment, with its offset | `DateTimeOffset?` |
| `date` | a calendar day | `DateOnly?` |
| `uuid` | a UUID | `Guid?` |
| `bytes` | binary content | `byte[]?` |
| `enum:Name` | an enum written by hand, stored by name | `Name?` |

Every value is optional in the entity: a missing value means "absent" in a result and "not wanted" in a projection
(see [Projections](wire-protocol.md#projections)).

## Documentation texts

Texts (`doc`, and the entries of `docs`) are plain text with two marks that every language can render:

- `` `code` ``: code, rendered as code (`<c>` in C#).
- `[Name]`: a link to a type or a member, a name made of letters, digits, `_` and `.` (`<see cref="Name"/>` in C#,
  `[Name]` in KDoc, `{@link Name}` in TSDoc). Any other bracket is text.

A generator escapes whatever its documentation format treats as markup.

## An entity

```json
{
  "format": 1,
  "entity": "Purchase",
  "module": "purchases",
  "table": "purchase",
  "alias": "pu",
  "docs": { "contract": "Purchases. An insert writes the purchase and its items together." },
  "key": { "name": "id", "type": "int64", "generated": true },
  "fields": [ { "name": "buyDate", "type": "instant" } ],
  "references": [ { "name": "user", "to": "User", "column": "user_id" } ],
  "collections": [ { "name": "items", "of": "PurchaseItem", "column": "purchase_id", "cascadeDelete": true } ],
  "filters": [
    { "name": "userId", "match": "equality", "on": "user" },
    { "name": "buyDate", "match": "comparable" },
    { "name": "productId", "match": "equality", "custom": true, "type": "int64" }
  ],
  "orderings": [
    { "name": "OLDEST_FIRST", "by": ["id"] },
    { "name": "MOST_RECENT_PURCHASE_FIRST", "by": ["-buyDate", "-id"] }
  ]
}
```

| Property | Required | Meaning |
|---|---|---|
| `entity` | yes | The entity's name; the file is `entities/<entity>.json`. |
| `module` | yes | Where it belongs; each language turns it into a namespace or package. |
| `table`, `alias` | yes | The table, and how it is aliased in queries. |
| `docs` | no | The documentation of each generated type: `entity`, `criteria`, `orderBy`, `contract`, `repository`, and `mapping` (the repository's mapping of the entity to its table). |
| `key` | yes | `name`, `type`; `generated` (the database assigns it, default false); `column`; `doc`. |
| `fields` | no | Values in columns: `name`, `type`; `column`; `defaultProjection` (whether a fetch without a projection brings it, default true); `doc`. |
| `references` | no | Another entity whose key is in a column of this table (N:1, 1:1): `name`, `to`, `column`; `doc`. |
| `collections` | no | Entities whose column holds this one's key (1:N): `name`, `of`, `column`; `cascadeDelete` (deleted with this one, default false); `doc`. |
| `filters` | no | The criteria: see below. |
| `orderings` | yes, one at least | `name` and `by`, the fields in order, each with a `-` before it to sort from the largest down. The first ordering is the default. |

The entity's fields are, in this order: the key, the fields, the references, the collections. The order is that of
the entity's model, and so of its JSON.

A **filter** has a `name` and a `match`:

- `equality`: equal, different, in a list, null;
- `comparable`: also greater and less than, and between;
- `text`: also like, starting with, containing (only for a text value).

A filter is over a field (`on`: the key, a field or a reference; the field of its own name when absent). For a
reference, it compares the key of the entity pointed at. A filter with `"custom": true` is over no column: it has a
`type` and no `on`, and its condition is written by hand in the repository.

## Language blocks

What only one language needs goes in a block named after it: `csharp`, `java`, `kotlin`, `php`, `rust`,
`typescript`. A generator reads its own block and leaves the others alone. The C# block of an entity:

```json
"csharp": { "usings": { "repository": ["Wdc.Domain"] } }
```

`usings` lists, for each generated type (`entity`, `criteria`, `orderBy`, `contract`, `repository`), the namespaces
that the code written by hand in it needs.

## The C# target

`targets/csharp.json` says where the C# files go. Its folders are relative to the metadata folder.

```json
{
  "format": 1,
  "source": "WdcStore.Generators/Metadata",
  "domain": { "directory": "../../WdcStore.Domain", "namespace": "WdcStore.Domain" },
  "persistence": { "directory": "../../WdcStore.Persistence", "namespace": "WdcStore.Persistence" }
}
```

| Property | Meaning |
|---|---|
| `source` | How the header of each generated file names the metadata folder; the header adds the file's path in it. |
| `domain` | The folder and namespace of the entities, criteria, orderings and contracts; a module adds its levels to both. |
| `persistence` | The folder and namespace of the SQL repositories. |
| `enums` | The namespace of each enum an entity uses, by name: `{ "Color": "Shop.Domain" }` for `enum:Color`. |

## What a generator checks

Before writing anything, a generator refuses metadata whose code would not compile or not run, and says which file and
which property:

- a property the format does not define, a value of the wrong kind, a name in the wrong case, another format version;
- a file whose name is not its entity's;
- two entities, fields, filters or orderings with the same name;
- a reference or collection to an entity not described;
- a filter or ordering over a field that does not exist (an ordering by a collection, which has no column);
- a `text` filter over a value that is not text;
- an enum the target does not place.
