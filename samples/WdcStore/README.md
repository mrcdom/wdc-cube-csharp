# WdcStore (C#)

The WdcStore demo, as in the Kotlin version (`wdc-cube-kotlin`): login, a restricted home with the catalogue and the purchase
history, product, cart, purchase and receipt; plus an administration area where Admin and Manager correct a purchase
already made (an errata, kept with who, when and why).

| Project | What it is |
|---|---|
| `WdcStore.Domain` | Entities, models, criteria, repository contracts, password hashing. |
| `WdcStore.Persistence` | Mappings, SQL repositories, DDL for PostgreSQL and SQL Server, demo data (with product images). |
| `WdcStore.Scopes` | The scopes of every screen, and how each travels to a remote client (`Wire/`, generated). |
| `WdcStore.Presentation` | Places, keys, presenters. No view, no database. |
| `WdcStore.Presentation.Tests` | The presentation without UI, against a real database in a throwaway schema. |
| `WdcStore.Blazor.Views` | The Blazor views and CSS: they know the scopes and the texts, nothing else. |
| `WdcStore.Blazor.Local` | The page of the Blazor hosts that run the presentation themselves. |
| `WdcStore.Generators` | What `generate.cs` writes: the design tokens, the message keys, the description of the entities (`Metadata/`, JSON) and of how the scopes travel (`StoreScopes.cs`). |
| `WdcStore.I18n` | The texts in every language (`Catalog/messages.<tag>.json`), the keys and typed messages generated from them, and the translation the views use. |
| `WdcStore.Hosting` | Health checks (`/health/live`, `/health/ready`) and metrics over OTLP, for both web hosts. |
| `WdcStore.Blazor` | The interactive-server host (one application per circuit), image endpoint, sealed addresses. |
| `WdcStore.Wasm` | The WebAssembly host: the presentation in the browser, data and login through `WdcStore.Server`. |
| `WdcStore.Blazor.Tests` | The whole page on Blazor's renderer (bUnit) and the host in memory. |
| `WdcStore.Browser.Tests` | The three web hosts in Chromium (Playwright): a purchase, F5, Back and Forward ([README](WdcStore.Browser.Tests/README.md)). |
| `WdcStore.Server` | The backend over HTTP: repositories as REST routes, remote transactions, JWT login, images. |
| `WdcStore.Client` | The repositories and the login through HTTP, for clients that run the presentation themselves. |
| `WdcStore.Remote` | The host of remote views: the presenters here, one application per browser tab, and the page below. |
| `WdcStore.Remote.Wasm` | The screens only, in WebAssembly: the scopes of `WdcStore.Remote` drawn by the same Blazor views. |
| `WdcStore.Avalonia` | The desktop app: the same presentation drawn by Avalonia, talking to `WdcStore.Server`. |
| `WdcStore.Avalonia.Tests` | The desktop app headless (clicks, typing, frame captures) against the server in memory. |
| `WdcStore.Maui` | The app for Android and iOS: the same presentation drawn by .NET MAUI with MauiReactor, talking to `WdcStore.Server` (in `wdc-cube.mobile.slnx`). |

## Run

```bash
cd samples/WdcStore/WdcStore.Blazor
dotnet run        # Development, http://localhost:5190
```

The database comes from `appsettings.json` (`Store:Database`: `Provider` = `PostgreSql` or `SqlServer`,
`ConnectionString`, `Schema`). On the first start the schema and the demo data are created. Users (password = login):

| User | Role |
|---|---|
| `fulano`, `beotrano` | Customer: buys, sees their own purchases. |
| `gerente` | Manager: maintains products, corrects purchases. |
| `admin` | Admin: everything a role of the application may do. |
| `suporte` | Super: maintenance; some business rules are relaxed for it. |

The product images are illustrations made for this sample.

### WebAssembly

```bash
cd samples/WdcStore/WdcStore.Server
dotnet run -f net11.0          # serves the WebAssembly app at http://localhost:5200 and the API under /api
```

Addresses stay plain there: WebAssembly has no AES, so the sealed-address codec is off.

In Development, the server also describes its API: the OpenAPI document at `/openapi/v1.json` and a page to read and
try it at `/scalar` (sign in through `/api/auth/login` first, and paste the access token as the bearer token).

### Remote views

```bash
cd samples/WdcStore/WdcStore.Remote
dotnet run                     # Development, http://localhost:5210 (same database settings as above)
```

The presenters run on the server, and the browser only draws their scopes ([guide](../../docs/guides/remote-views.md)).
The address is in the page's hash, signed by the host. Outside Development the host needs `Store:Remote:Key` (Base64, 32
bytes), the same on every instance.

### Sealed addresses

After login, the Blazor Server app seals the addresses with a key per user (`home/product?_e=…`), derived from
`Store:History:Key` (Base64, 32 bytes; random in Development, so links die with the process). The same setting
exists on `WdcStore.Server`, which hands each user's key out at login.

### Desktop (Avalonia) over the server

```bash
cd samples/WdcStore/WdcStore.Server
dotnet run -f net11.0          # Development, http://localhost:5200 (same database settings as above)

cd samples/WdcStore/WdcStore.Avalonia
dotnet run                     # or: dotnet run -- --server http://host:port   (or WDC_STORE_SERVER=...)
```

No navigation bar on the desktop; Alt+←/→ walk back and forward.

### Android and iOS over the server

Needs the workloads (`sudo dotnet workload install maui-android maui-ios`); for Android, the Android SDK and a JDK 21
(`JAVA_HOME`); for iOS, a Mac with Xcode. The app talks to `http://localhost:5200`. The iOS simulator shares the
machine's network. Recent Android versions keep apps off the local network (the emulator's `10.0.2.2` included), so
the device's port is forwarded to the machine with `adb reverse`.

```bash
cd samples/WdcStore/WdcStore.Server
dotnet run -f net11.0          # Development, http://localhost:5200

adb reverse tcp:5200 tcp:5200  # with the emulator (or a device over USB) connected
cd samples/WdcStore/WdcStore.Maui
dotnet build -f net11.0-android -t:Run     # another server: -p:StoreServer=http://host:port
dotnet build -f net11.0-ios -t:Run         # on the iOS simulator
```

The system's Back on Android walks the application's history; with nothing behind, Android closes the app. iOS has no
system Back: each screen has its own way back, as on the web. The login is kept in the device's secure storage
(Keystore, Keychain), so the app reopens signed in. On a narrow screen the products and the purchases are two
tabs; on a tablet, side by side. The texts follow the language of the device (or the app's, in Android's settings).

### Keys outside Development

Outside Development the server does not start without `Store:Jwt:Key` (Base64, 32 bytes or more), which signs the
tokens, and `Store:History:Key` (Base64, 32 bytes), from which the address keys derive. Generate each with
`openssl rand -base64 32` and pass them as environment variables (`Store__Jwt__Key`, `Store__History__Key`) or from
a secret store, never in a tracked file. In Development random keys are used, and tokens and sealed addresses die
with the process.

### Several instances

[`docker/`](docker/README.md) runs two instances of each web host behind nginx, with PostgreSQL and Prometheus, and
a check of the whole setup from outside.

The WdcStore presentation tests run twice: on the database and through the server (`*HttpTests`), unchanged.

## Entities

The entities, criteria, orderings, repository contracts and SQL repositories are written by `generate.cs` from
the JSON files of `WdcStore.Generators/Metadata` ([guide](../../docs/guides/code-generation.md)). Change a file and run it;
code written by hand goes between `// <custom-code>` and `// </custom-code>`, and survives.

## Design tokens

The palette, spacing, radii and type of every renderer come from one file, `Design/tokens.json` (W3C format). After
editing it, regenerate what the views use:

```bash
cd samples/WdcStore
dotnet build generate.cs && dotnet run --no-build generate.cs
```

It writes `WdcStore.Blazor.Views/wwwroot/tokens.css` (CSS custom properties, imported by `app.css`) and
`WdcStore.Avalonia/Tokens.axaml` (brushes, colors, sizes and radii, merged by `App.axaml`). Both are in the
repository, and a test fails while either is out of date.

## Texts

The presenters put messages in their scopes (`Texts.CartEmpty()`), never texts; each view translates them. The texts
are in `WdcStore.I18n/Catalog/messages.en-US.json` and `messages.pt-BR.json`: the same keys, the same `{placeholders}`.
After adding or changing a key, run `generate.cs` (above): it checks the catalogs against each other and writes
`MessageKeys`, `Texts` (one factory per key, an argument per placeholder) and `Languages`. A count picks between a
`…One` and a `…Other` key; a date is the catalog's `format.date`.

The fixed texts of the views are in the same catalogs, with a key per screen (`cart.title`, `login.username`). The web
views write `@T(Scope.ErrorMessage)` for a message and `@T(MessageKeys.CartTitle)` for a fixed text; the desktop views
bind a message through the `T` converter (`{Binding ErrorMessage, Converter={StaticResource T}}`) and write a fixed
text with `{v:T cart.title}` (a test checks that every key named in the markup is in the catalog).

The language is the UI culture, which each host sets: Blazor Server from the browser's `Accept-Language`, once per
circuit (`UseRequestLocalization`); WebAssembly from the browser; the desktop from the system. The closest catalog
wins: the same tag, else the same language in another region (`pt-PT` gets `pt-BR`), else en-US. Prices are always
in dollars, and a date follows the language.

## Tests

```bash
source scripts/test-env.sh   # database connection strings
dotnet test --solution wdc-cube.slnx
```
