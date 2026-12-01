# Changelog

The versions of the `Wdc.*` packages. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and versions follow [Semantic Versioning](https://semver.org/): before 1.0, a minor version may break the API, and
says so. The samples follow `main` and have no versions of their own.

Released versions are immutable: a fix goes out in a new version.

## [Unreleased]

## [0.1.0] — 2026-12-01

The first version.

- **`Wdc.Cube`:** places in a tree declared by keys classes, flip intents and addresses, presenters and scopes,
  batched updates with a render handshake, a serial dispatcher per application, guarded actions that run one at a
  time (a failure goes to the presenter's `OnActionFailure`, then to the application), history with Back/Forward and
  deep links, `Message` (a text by its key and arguments, translated by each view). Actions bound with an event code
  (`Action(2, FormParam.Int32("p.quantity"), handler)`): the same guarded actions, and events of their scope that a
  remote view fires, with the arguments read from its form (`Scope.BoundEvents`, `Scope.DispatchEvent`).
- **`Wdc.Cube.Blazor`, `Wdc.Cube.Avalonia`:** views for Blazor (Server and WebAssembly) and Avalonia.
- **`Wdc.Cube.Maui`:** views for .NET MAUI with MauiReactor (Android, iOS): a component per scope type, bound to the
  scope it draws now (a slot that receives another scope, a recycled cell), with state of its own for what only the
  view knows (`ScopeComponent<TScope, TLocal>`), and the presentation dispatcher on MAUI's UI thread.
- **`Wdc.Cube.Codec`:** sealed addresses (AES-SIV), compatible with the TypeScript implementation.
- **`Wdc.Cube.Remote`:** the pieces of remote views both sides share: scopes written and read on the wire of the
  bridge protocol (by the rules of the Kotlin host), forms of events, wires and their catalog, `WireCheck` (the codes
  of the presenters against the wires), and the session's cipher (ECDH P-256, HKDF-SHA256, AES-256-GCM, the same as
  the browser's Web Crypto client). The browser tab's scope and wire (`BrowserScope`), the same on every host and
  client. A secret of a form goes as a `FormSecret`, which the client ciphers when it sends the form.
- **`Wdc.Cube.Remote.Server`:** the host of remote views on ASP.NET Core (`AddCubeRemote`, `MapCubeRemote`,
  `UseCubeRemoteSession`): one application per session on its own dispatcher, the views of the scopes the client
  draws (released when nothing refers to them), session ids and addresses signed by the host (`RemoteOptions.Key`,
  required outside Development), a request sent again after a reconnection answered but not run again, the page's
  address followed when the session starts, a queue of answers per socket, limits of sessions and message size, and
  metrics (`Wdc.Cube.Remote.Server`). It passes the host fixtures of the Kotlin implementation.
- **`Wdc.Cube.Remote.Blazor`:** the client of remote views in Blazor WebAssembly (`AddCubeRemoteClient`, the root
  component `CubeRemote`): the host's scopes rebuilt in the same scope classes and drawn by the application's views,
  their actions sent as events; a queue of requests that waits for each socket's handshake and goes out together;
  reconnection with a growing wait; the address in the page's hash (Back, Forward, reload); the session's cipher
  through Web Crypto; the page starts over with a new session id when the host does not know its own. It passes the
  client fixtures of the Kotlin implementation.
- **`Wdc.Cube.Testing`:** driving an application in tests, without a view.
- **`Wdc.Domain`:** entity models, criteria, projections, repository and transaction contracts, protected
  repositories (rules per role), resource calls (a write opens its own transaction), alternative groups in criteria (`anyOf`, server-side
  only: refused on the wire), declarative data policies per role (`DataPolicy`: rows per grant, readable and masked
  fields, writable fields, deletes), applied by `ProtectedRepository` in every host and to every child written in
  cascade.
- **`Wdc.Persistence`, `.PostgreSql`, `.SqlServer`:** SQL repositories built from mappings, one statement per fetch,
  writes in cascade; PostgreSQL and SQL Server 2025. `FilterContext.AnyOf` and `TranslateAny` (a term over several
  columns).
- **`Wdc.Generators`:** writes entities, criteria, contracts and SQL repositories from JSON metadata that does not
  depend on C# (one file per entity, with a JSON Schema for the editor), as plain C# files with a custom area in each
  type that is kept between generations. The `cube-blazor` template describes its task this way (`metadata/`). The
  wires of the scopes are written the same way, from a file per scope and value.
- **`Wdc.Rest`, `.Server`, `.Client`:** repositories and remote transactions over HTTP, with the wire of the Kotlin
  implementation. Security and cache headers on every answer, `Server-Timing`, a pluggable error map, 429 with
  `Retry-After` (`TooManyRequestsException`, also for ASP.NET's rate limiter), and metrics of the remote transactions.
  The OpenAPI description of the routes (`AddOpenApi(o => o.AddCubeRest())`), with the schemas of the entities,
  projections, criteria and answers read from the models; `IFieldModel` and `IValueKind.Choices` in `Wdc.Domain`.
- **`Wdc.Rest.Testing`:** a REST server in memory for tests, its client and raw requests.
- **`Wdc.Cube.Templates`:** `dotnet new cube-blazor`, a list of tasks with its detail on Blazor Server and
  PostgreSQL, with tests of the presenters and of the page; `--Framework net10.0|net11.0`.
- **Metrics:** `Wdc.Rest.Server` and `Wdc.Cube.Blazor` publish their instruments on `System.Diagnostics.Metrics`.

[Unreleased]: https://github.com/mrcdom/wdc-cube-csharp/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/mrcdom/wdc-cube-csharp/releases/tag/v0.1.0
