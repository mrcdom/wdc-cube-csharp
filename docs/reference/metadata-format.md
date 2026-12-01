# Metadata format

This is the reference for the metadata a Cube application describes its entities and the scopes of its remote views in: JSON files that say nothing
about a programming language, from which the generator of each language writes that language's code. It is written so
that a generator can be built in another language from the same files. The C# generator is `Wdc.Generators`; the
[code generation guide](../guides/code-generation.md) shows how to use it.

Format version: **1**. The JSON Schemas are in
[`src/Wdc.Generators/Schema`](https://github.com/mrcdom/wdc-cube-csharp/tree/main/src/Wdc.Generators/Schema):
`entity.schema.json`, `scope.schema.json`, `value.schema.json` and `csharp-target.schema.json`. A file that names one in `"$schema"` is checked by the editor
as it is written.

Contents:

1. [The folder](#the-folder)
2. [Names](#names)
3. [Value types](#value-types)
4. [Documentation texts](#documentation-texts)
5. [An entity](#an-entity)
6. [A scope](#a-scope)
7. [A value](#a-value)
8. [Language blocks](#language-blocks)
9. [The C# target](#the-c-target)
10. [What a generator checks](#what-a-generator-checks)

## The folder

```text
metadata/
  entities/
    Purchase.json        one file per entity, named after it
    PurchaseItem.json
  scopes/
    CartScope.json       one file per scope that travels to a remote view
  values/
    ReceiptLine.json     one file per record a scope holds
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
| A field, a filter, an action | camel case, as it travels | `buyDate`, `onBuy` | `BuyDate`, `OnBuy` |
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

## A scope

A scope is written by hand; its file says how it travels between a remote host and its client, which the generator
turns into the scope's wire. See [Remote views](../guides/remote-views.md).

```json
{
  "format": 1,
  "scope": "CartScope",
  "vid": "7eb485e5f843",
  "module": "home/cart",
  "fields": [
    { "name": "lines", "type": "views<CartLineScope>" },
    { "name": "totalLabel", "type": "text" },
    { "name": "errorMessage", "type": "message" },
    { "name": "buying", "type": "boolean" }
  ],
  "actions": [
    { "name": "onBuy", "code": 1 },
    { "name": "onChangeQuantity", "code": 2, "params": [ { "name": "p.quantity", "type": "int32" } ] }
  ]
}
```

| Property | Required | Meaning |
|---|---|---|
| `scope` | yes | The scope's name; the file is `scopes/<scope>.json`. |
| `vid` | yes | The id of the client component that draws it: 12 hex digits, lowercase, one per scope. |
| `module` | no | Where it belongs; the scopes' own namespace or package when absent. |
| `fields` | no | `name` and `type` of each field and child view, in the order they travel. |
| `actions` | no | `name`, `code` (the event's code, one per action of the scope, the same the presenter binds) and `params`, the values of the form in the order of the action's arguments: `name` (as in the form, `p.quantity`) and `type` (`int32`, `int64`, `double`, `decimal`, `boolean`, `text`, or `secret`: text ciphered with the session's key on its way). |

The types of a field, as text:

| Type | Value | When it does not come |
|---|---|---|
| `int32`, `int64`, `double`, `decimal` | a number | 0 |
| `boolean` | true or false | false |
| `text` | text | empty |
| `instant`, `date` | a moment, a calendar day | the type's default |
| `enum:Name` | an enum written by hand, by name | the type's default (the member valued 0) |
| any of the above with `?` | the same, optional | absent (`text?`, `int32?`) |
| `message` | a message to translate | absent |
| `ReceiptLine` | a value (below), by its name | absent |
| `list<text>`, `list<message>`, `list<ReceiptLine>` | a list | empty |
| `view` | a child scope of any kind, drawn by a view of its own | absent |
| `view<RowScope>` | a child scope of that kind | absent |
| `views<RowScope>` | a list of child scopes of that kind | empty |

No field is named `id`: on the wire it would clash with the id of the view.

## A value

A record a scope holds (a line of a receipt, a card of a list): its fields, in the order of its constructor.

```json
{
  "format": 1,
  "value": "ReceiptLine",
  "module": "home/receipt",
  "fields": [
    { "name": "description", "type": "text" },
    { "name": "quantity", "type": "int32" },
    { "name": "valueLabel", "type": "text" }
  ]
}
```

`value` (the file is `values/<value>.json`) and at least one field are required; the types are those of a scope's
fields, without views.

## Language blocks

What only one language needs goes in a block named after it: `csharp`, `java`, `kotlin`, `php`, `rust`,
`typescript`. A generator reads its own block and leaves the others alone. The C# block of an entity:

```json
"csharp": { "usings": { "repository": ["Wdc.Domain"] } }
```

`usings` lists, for each generated type (`entity`, `criteria`, `orderBy`, `contract`, `repository`), the namespaces
that the code written by hand in it needs. In a scope, `"csharp": { "usings": [...] }` does the same for its wire.

## The C# target

`targets/csharp.json` says where the C# files go. Its folders are relative to the metadata folder. A part is needed
only when the folder describes what it is for: `domain` and `persistence` for entities, `scopes` and `wires` for
scopes and values.

```json
{
  "format": 1,
  "source": "WdcStore.Generators/Metadata",
  "domain": { "directory": "../../WdcStore.Domain", "namespace": "WdcStore.Domain" },
  "persistence": { "directory": "../../WdcStore.Persistence", "namespace": "WdcStore.Persistence" },
  "scopes": { "namespace": "WdcStore.Scopes" },
  "wires": { "directory": "../../WdcStore.Scopes/Wire", "namespace": "WdcStore.Scopes.Wire", "catalog": "StoreWires" }
}
```

| Property | Meaning |
|---|---|
| `source` | How the header of each generated file names the metadata folder; the header adds the file's path in it. |
| `domain` | The folder and namespace of the entities, criteria, orderings and contracts; a module adds its levels to both. |
| `persistence` | The folder and namespace of the SQL repositories. |
| `scopes` | The namespace of the scopes and values (written by hand); a module adds its levels to it. |
| `wires` | The folder and namespace of the wires, and the class that lists them all (`catalog`). |
| `enums` | The namespace of each enum an entity uses, by name: `{ "Color": "Shop.Domain" }` for `enum:Color`. |

## What a generator checks

Before writing anything, a generator refuses metadata whose code would not compile or not run, and says which file and
which property:

- a property the format does not define, a value of the wrong kind, a name in the wrong case, another format version;
- a file whose name is not its entity's, scope's or value's;
- two entities, fields, filters or orderings with the same name; two scopes or values with the same name; two
  scopes with the same vid; two actions of a scope with the same name or code;
- a reference or collection to an entity not described; a child view of a scope, or a value, not described;
- a field of a scope named `id`; a value with no fields;
- a filter or ordering over a field that does not exist (an ordering by a collection, which has no column);
- a `text` filter over a value that is not text;
- an enum the target does not place.
