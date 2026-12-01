# Remote views

With remote views, the presenters run on the server, one application per browser tab. The browser only draws their
scopes, with the same Blazor views as any other host, and sends their actions back as events. The browser gets
screens, not presentation logic: no presenter, repository or business rule reaches it.

The two sides talk over the bridge protocol: one WebSocket per page, one JSON object per message. It is the same
protocol as the Kotlin implementation, and the shared conformance fixtures run in this repository's tests.

| Package | Where | What |
|---|---|---|
| `Wdc.Cube.Remote` | Both sides | Scopes and forms on the wire, the session's cipher, `WireCheck`. |
| `Wdc.Cube.Remote.Server` | The host (ASP.NET Core) | One application per session, the views the page draws, the socket. |
| `Wdc.Cube.Remote.Blazor` | The page (Blazor WebAssembly) | The scopes rebuilt from the host's JSON, drawn by the application's views. |
| `Wdc.Generators` | The program that generates | `CodeGenerator`, which writes how each scope travels from its metadata. |

The WdcStore sample runs this way: `WdcStore.Remote` is the host, and `WdcStore.Remote.Wasm` the page.

## 1. The scopes, apart

Both sides need the scope classes: the host fills them, and the page rebuilds and draws them. Put them in a project
of their own, with no presenter in it. In WdcStore this is `WdcStore.Scopes`:

| Project | References | Used by |
|---|---|---|
| `WdcStore.Scopes` | `Wdc.Cube`, `Wdc.Cube.Remote` | the presentation, the views |
| `WdcStore.Presentation` | `WdcStore.Scopes`, the domain | the hosts that run the presentation |
| `WdcStore.Blazor.Views` | `WdcStore.Scopes`, the texts, `Wdc.Cube.Blazor` | every Blazor host, the remote page included |

## 2. How each scope travels

Each kind of scope has a wire: a class that writes the scope as JSON on the host, reads it back into the same class
on the page, and binds its actions to events. The generator writes the wires from a JSON file per scope, as
[code generation](code-generation.md#the-wires-of-the-scopes) explains. The cart's line, in
`samples/WdcStore/WdcStore.Generators/Metadata/scopes/CartLineScope.json`:

```json
{
  "format": 1,
  "scope": "CartLineScope",
  "vid": "5d9e3c7a1f42",
  "module": "home/cart",
  "fields": [
    { "name": "productId", "type": "int64" },
    { "name": "name", "type": "text" },
    { "name": "priceLabel", "type": "text" },
    { "name": "quantity", "type": "int32" },
    { "name": "imageUrl", "type": "text" }
  ],
  "actions": [
    { "name": "onRemove", "code": 1 },
    { "name": "onChangeQuantity", "code": 2, "params": [ { "name": "p.quantity", "type": "int32" } ] }
  ]
}
```

- The **vid** is the id of the kind of view, 12 hex digits. A client in another language draws a scope by its vid, so
  keep a vid once it is published.
- A field the description leaves out stays on the host.
- No field may be named `id`: on the wire it would clash with the view's own id.

## 3. Event codes in the presenters

The presenter binds each action with the code of its event and the values of its form. A view in the same process
calls the action directly and ignores the code:

```csharp
// samples/WdcStore/WdcStore.Presentation/Modules/Home/Cart/CartPresenter.cs
var row = new CartLineScope { ProductId = productId };
row.OnRemove = Action(1, () => OnRemove(productId), target: row);
row.OnChangeQuantity = Action(2, FormParam.Int32("p.quantity"),
    quantity => OnChangeQuantity(productId, quantity), target: row);
```

A password goes as `FormParam.Secret`. The page ciphers it with the session's key, and the presenter gets it already
deciphered.

The code is written in two places, the presenter and the description. A test compares them on the screens the
application shows:

```csharp
// samples/WdcStore/WdcStore.Presentation.Tests/WireTests.cs
var differences = WireCheck.Events(shop.App.Scope, StoreWires.Catalog);
Assert.True(differences.Count == 0, string.Join(Environment.NewLine, differences));
```

## 4. The host

```csharp
// samples/WdcStore/WdcStore.Remote/Program.cs (abridged)
builder.Services.AddCubeRemote(StoreWires.Catalog, session =>
{
    var actors = new ActorSource();
    var app = new RootPresenter(session.History, StoreProtection.Protect(store.Repositories, actors), new SessionMemory(),
        session.Dispatcher, session.Time, logger, authentication);
    var remote = RemoteApplication.Of(app, app.Start);
    remote.KeepsSessionWithoutConnection = () => app.Subject is not null;
    return remote;
}, options => options.Key = Convert.FromBase64String(builder.Configuration["Store:Remote:Key"]!));

app.UseWebSockets();
app.UseCubeRemoteSession();     // the page gets its session id (cookie app_id)
app.UseBlazorFrameworkFiles();  // the page's files
app.UseStaticFiles();
app.MapCubeRemote();            // the sessions' socket, /dispatcher/{id}
app.MapFallbackToFile("index.html");
```

- **The factory** runs once per session, on the session's own dispatcher. Give the application `session.History` and
  `session.Dispatcher`. Services that belong to a user, such as the actor and the repositories protected for them,
  are made here, as a Blazor Server host makes them per circuit.
- **`KeepsSessionWithoutConnection`** is asked when the socket closes. If it is false, the session ends at once. If it
  is true, the session waits for the page to come back (a reload, a network change) until it expires, three minutes
  without a message by default. WdcStore keeps a signed-in user's session, so a reload continues where the user was.
- **`RemoteOptions.Key`** signs the session ids and the addresses. Development uses a random key, and any other
  environment refuses to start without one. Every instance behind one address needs the same key.
- The page and its files are served by the host itself, at the paths in `RemoteOptions.PagePaths` (`/` and
  `/index.html`). Those paths get the cookie.

## 5. The page

```csharp
// samples/WdcStore/WdcStore.Remote.Wasm/Program.cs
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<CubeRemote>("#app");
builder.Services.AddCubeViews(ViewCatalog.Register);   // the same views as anywhere else
builder.Services.AddCubeRemoteClient(StoreWires.Catalog);
```

`CubeRemote` connects with the session id the host planted, draws the application's root scope with the registered
views, and shows the host's alert. It also shows a notice while it connects again. Its texts are in English unless
`AddCubeRemoteClient` gets the application's own (`OutdatedMessage`, `InsecureMessage`, `NoSessionMessage`,
`ReconnectingText`, `AlertOkText`).

## What the protocol takes care of

- **The address.** It is the host's, signed, and it lives in the page's hash (`#home/cart?sign=…`). Back and Forward
  walk the host's states. A reload starts where the page was, with the session still alive if it outlives its socket.
  The host does not follow an address it did not sign: it sends the page back its current address instead.
- **Reconnection.** A lost socket is opened again, waiting 2 s more each time, up to two minutes. A request the host
  ran but whose answer was lost is answered, not run again. A reconnection gets every view again.
- **Secrets.** Each socket agrees on a new key: ECDH P-256, then HKDF-SHA256 with the session id as salt. A secret
  goes with AES-256-GCM, on top of TLS. The browser does this with Web Crypto, which exists only on HTTPS and on
  localhost. Elsewhere the page says it needs a secure connection and sends nothing.
- **Versions.** A host that does not speak the page's version refuses it. The page then says it is out of date, and
  its OK reloads it.
- **A session the host does not know.** This happens when the key changed or another instance has a different key.
  The page forgets the id it kept and loads again with a new one.

## Several instances

A session's application lives on the instance that took its first handshake. Route the socket by the session id in
its path. The page and its files can go to any instance, since they share the key. With nginx:

```nginx
# samples/WdcStore/docker/nginx.conf (abridged)
map $uri $remote_affinity {
    ~^/dispatcher/(?<session>[^/]+)$  $session;
    default                           $request_id;
}

upstream store_remote {
    hash $remote_affinity consistent;
    server remote-a:8080;
    server remote-b:8080;
}

location /dispatcher/ {
    proxy_pass http://store_remote;
    proxy_http_version 1.1;
    proxy_set_header Upgrade $http_upgrade;
    proxy_set_header Connection $connection_upgrade;
    proxy_read_timeout 300s;
}
```

The [compose setup](../../samples/WdcStore/docker/README.md) runs two instances this way, and its check confirms that
each session stays on one instance and that the sessions spread over both.

The session id opens the session, so treat it as a credential. The host writes only its first characters to the
log. Keep the proxy from logging the path of `/dispatcher/`.

## See also

- [Code generation](code-generation.md): the description of the wires.
- [Blazor](blazor.md): the views, and the hosts that run the presentation themselves.
- [Several instances](several-instances.md): what the instances share.
