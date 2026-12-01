# Contributing

Thanks for your interest. This guide covers building, testing and the conventions the code follows. For anything
that changes the structure (a new package, a change to a contract, to the wire or to navigation), open an issue first
to discuss it.

## Build and test

- .NET 11 SDK (`global.json`). The libraries target `net10.0` and `net11.0`; both are built and tested.
- `dotnet build wdc-cube.slnx` — warnings are errors.
- `dotnet format wdc-cube.slnx` — formatting, import order and names follow `.editorconfig`; CI runs it with
  `--verify-no-changes`.
- `dotnet test --solution wdc-cube.slnx` — the tests run on the Microsoft Testing Platform (xUnit v3). To run one
  project or one class:

  ```bash
  dotnet test --project tests/Wdc.Cube.Tests/Wdc.Cube.Tests.csproj -f net10.0 --filter-class "*Navigation*"
  ```

### The template

`templates/Wdc.Cube.Templates/content/cube-blazor` is the project `dotnet new cube-blazor` makes; it is not built with
`wdc-cube.slnx` (it references the packages, not the projects). Its sources are formatted for the default name,
`MyCubeApp`. To check a change, pack the libraries and the template, then make and test a project from them outside
the repository, as CI does:

```bash
for project in src/*/*.csproj templates/*/*.csproj; do dotnet pack "$project" -c Release -o out; done
scripts/check-packages.sh out 0.1.0    # the packages in a console project, with the generator run from its package
scripts/check-template.sh out 0.1.0    # its tests use TEST_POSTGRES, else WDC_TEST_POSTGRES
```

### Databases

The persistence and WdcStore tests run against real databases, each test run in a throwaway schema. Without a
connection string they are skipped, with the reason.

```bash
source scripts/test-env.sh
```

- **PostgreSQL**: a local server with a dedicated database. The default is `Host=localhost;Database=wdc_cube_test`,
  as your OS user without a password; set `WDC_TEST_POSTGRES` for anything else.
- **SQL Server**: set `WDC_TEST_SQLSERVER`, or `WDC_TEST_SQLSERVER_HOST` (and optionally `_USER`, `_DATABASE`) with
  the password in the macOS Keychain (see the script).
- Values for your machine go in `scripts/test-env.local.sh`, which git ignores and the script reads first.
- CI (`.github/workflows/ci.yml`) runs the whole suite on every pull request, with PostgreSQL and SQL Server in
  throwaway containers. `.github/workflows/mobile.yml` builds the MAUI app for Android and the iOS simulator, in
  Release with full trimming, when something it is built from changes.

### Browser and desktop

The Blazor views are tested with bUnit and the Avalonia views headless; both run in the normal test run.
`WdcStore.Browser.Tests` runs the WdcStore's three web hosts in Chromium (sign-in, a purchase, reload, Back/Forward);
without Chromium installed it is skipped (see [its README](samples/WdcStore/WdcStore.Browser.Tests/README.md)), and CI
runs it in its own job. When you change something those flows do not reach (layout, another screen), also run the
sample and check it by hand.

## Conventions

- **The presentation does not know the view technology**: no Blazor or Avalonia types in presenters and scopes.
- **No runtime reflection in the core and the domain**: the libraries stay trimming- and AOT-compatible.
- **No `ConfigureAwait(false)` in presentation code**: awaits must come back to the application's dispatcher.
- **One public type per file**, named after the type. Exceptions: types with the same name and different generic
  arity (`Criteria` and `Criteria<…>`); small `internal` helpers next to their only user; and the scopes of one screen,
  kept together in the file of the screen's root scope with the value types they expose.
- **Comments explain the code's logic** — why it does what it does — not the history of how it got there.
- **Package versions** live only in `Directory.Packages.props`.
- **The public API is listed.** Each library in `src/` lists its public API in `PublicAPI.Shipped.txt` (released)
  and `PublicAPI.Unshipped.txt` (since the last release). Adding, changing or removing a public member without
  updating `PublicAPI.Unshipped.txt` breaks the build (RS0016/RS0017); the IDE's code fix writes the line. On a
  release, the unshipped lines move to the shipped file.
- **Each change that a user of the packages can notice gets a line in [`CHANGELOG.md`](CHANGELOG.md)**, under
  *Unreleased*, saying whether it breaks anything and what to do.
- **Tests come with the change.** Behavior visible to an application is tested through the presentation (without a
  view) and, when data is involved, both in process and through HTTP, as the WdcStore tests do.

## Documentation

The documentation is in `docs/`. Code blocks preceded by `<!-- snippet: name -->` come from regions of
`samples/GettingStarted` marked `// <snippet:name>` … `// </snippet:name>`, and a test fails when they differ. After
changing the sample, rewrite the blocks with:

```bash
python3 scripts/update-doc-snippets.py
```

To see the documentation as the site publishes it, with the API reference generated from `src/`:

```bash
dotnet tool restore
dotnet tool run docfx docs/docfx.json --serve   # http://localhost:8080
```

## Releasing

1. In `CHANGELOG.md`, turn *Unreleased* into the version's section, `## [x.y.z] — yyyy-mm-dd`, and add its link at the
   bottom.
2. Move the lines of each `PublicAPI.Unshipped.txt` to the `PublicAPI.Shipped.txt` beside it.
3. Set `<Version>` in `Directory.Build.props` to the next version, then merge.
4. Tag the merge commit `vx.y.z` and push the tag. The *Publish* workflow runs the whole CI suite, packs `src/`,
   installs the packages in a project outside the repository (`scripts/check-packages.sh`) and pushes them to
   nuget.org.

Publishing uses nuget.org's trusted publishing: a policy on nuget.org trusts `publish.yml` of this repository, and
the GitHub environment `nuget` holds the nuget.org user name in the variable `NUGET_USER`. No API key is stored.

## Security

Report vulnerabilities privately, as [SECURITY.md](SECURITY.md) describes, not in an issue.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
