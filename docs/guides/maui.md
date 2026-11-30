# Hosting in .NET MAUI

`Wdc.Cube.Maui` draws a Cube application on Android and iOS with .NET MAUI and
[MauiReactor](https://github.com/adospace/reactorui-maui), which writes the UI as C# components instead of XAML. The
presentation is the same project a Blazor or Avalonia host draws; only the host changes. It brings three pieces:

- `MauiPresentation.CreateDispatcher(IDispatcher)`, which runs the presentation on MAUI's UI thread;
- `ScopeComponent<TScope>`, the base of the components that draw scopes, which confirms each render;
- `ScopeViewCatalog`, which says which component draws each scope type.

With no address bar, the history is a `MemoryHistoryManager`, which still gives the application Back, Forward and deep
links. This guide follows `samples/WdcStore/WdcStore.Maui`, the WdcStore app on Android and iOS, talking to
`WdcStore.Server` over HTTP. For the reasons behind the pieces, see [Update cycle](../concepts/update-cycle.md),
[Dispatcher](../concepts/dispatcher.md) and [History](../concepts/history.md).

## 1. The project

The package targets plain `net10.0` and `net11.0`: it builds and tests without the mobile workloads, and an Android or
iOS app uses it as is. The app itself needs the workloads (`dotnet workload install maui-android maui-ios`) and, for
Android, a JDK 17 or 21 (`JAVA_HOME`).

```xml
<PropertyGroup>
  <TargetFrameworks>net11.0-android</TargetFrameworks>
  <!-- The iOS workload is not available on Linux: a Linux machine (a CI runner) builds for Android only. -->
  <TargetFrameworks Condition="!$([MSBuild]::IsOSPlatform('linux'))">$(TargetFrameworks);net11.0-ios</TargetFrameworks>
  <OutputType>Exe</OutputType>
  <UseMaui>true</UseMaui>
  <SingleProject>true</SingleProject>
</PropertyGroup>
<ItemGroup>
  <ProjectReference Include="../MyApp.Presentation/MyApp.Presentation.csproj" />
  <PackageReference Include="Wdc.Cube.Maui" />
  <PackageReference Include="Microsoft.Maui.Controls" />
</ItemGroup>
<ItemGroup>
  <!-- MAUI's implicit using of its controls would clash with MauiReactor's components of the same names. -->
  <Using Remove="Microsoft.Maui.Controls" />
</ItemGroup>
```

MauiReactor 4 is built for MAUI 10 and runs on MAUI 11 unchanged; an app on .NET 11 references it through the package.

## 2. Compose the application

The application presenter is built with two host-specific arguments: MAUI's dispatcher and an in-memory history. It is
built on first use, when MAUI's application and its dispatcher exist:

```csharp
// samples/WdcStore/WdcStore.Maui/StoreApp.cs
public static MemoryHistoryManager History { get; } = new();

public static RootPresenter Presenter
{
    get
    {
        if (s_presenter is null)
        {
            var http = new HttpClient { BaseAddress = ServerAddress, Timeout = TimeSpan.FromSeconds(30) };
            var client = new StoreClient(http);
            var dispatcher = MauiPresentation.CreateDispatcher(Microsoft.Maui.Controls.Application.Current!.Dispatcher);
            s_presenter = new RootPresenter(History, client.Repositories, new SecureSessionStore(),
                dispatcher: dispatcher, logger: new DeviceLog("WdcStore"), authentication: client.Authentication);
            _ = s_presenter.Start();
        }

        return s_presenter;
    }
}
```

- `MauiPresentation.CreateDispatcher` posts to MAUI's dispatcher. Presenters, flushes and views share the UI thread,
  and an `await` in a presenter comes back to it through MAUI's synchronization context. Do not use
  `ConfigureAwait(false)` in presentation code.
- The session store is the device's secure storage (`SecureStorage`: Keychain on iOS, Keystore on Android), so the app
  reopens signed in.
- The logger writes to the device's log (logcat, the system log): a failed action is reported there.

The only page draws the application's scope; the navigation is the application's, not MAUI's:

```csharp
// samples/WdcStore/WdcStore.Maui/MainPage.cs
public sealed class MainPage : Component
{
    private static readonly ScopeViewCatalog s_views = ViewCatalog.Create();

    public override VisualNode Render() => new ContentPage
    {
        s_views.Render(StoreApp.Presenter.Scope),
    }
    .BackgroundColor(StoreTokens.Bg);
}
```

```csharp
// samples/WdcStore/WdcStore.Maui/MauiProgram.cs
builder.UseMauiReactorApp<MainPage>(unhandledExceptionAction: e => Console.Error.WriteLine($"WdcStore: a view failed to draw: {e.ExceptionObject}"));
builder.ConfigureLifecycleEvents(events =>
{
#if ANDROID
    events.AddAndroid(android => android.OnBackPressed(_ => StoreApp.History.GoBack()));
#endif
});
```

- MauiReactor catches an exception thrown while drawing and leaves the screen as it was; the handler says why.
- The system's Back on Android walks the history; `GoBack()` returns `false` with nothing behind, and Android does
  what it does (closes the app).

## 3. The catalog

Each scope type is drawn by one component, registered once:

```csharp
public static class ViewCatalog
{
    public static ScopeViewCatalog Create() => new ScopeViewCatalog()
        .Register<RootScope, RootView>()
        .Register<CartScope, CartView>()
        .Register<CartLineScope, CartLineView>();
}
```

`Register<TScope, TView>()` stores a factory (`new TView()`), with no reflection, so trimming keeps every view. A scope
with no registered view is drawn as a text that names its type.

## 4. Write a view

A view derives from `ScopeComponent<TScope>` and writes `Draw()` as a function of `Scope`:

```csharp
public sealed class CartView : ScopeComponent<CartScope>
{
    protected override VisualNode Draw() => new VStack(spacing: 8)
    {
        new Label(Text.CartTitle),
        new CollectionView().ItemsSource(Scope.Lines, Item),
        new Label(Scope.Total.ToString("C")),
        new Button(Text.CartBuy).OnClicked(() => _ = Scope.OnBuy()),
        Slot(Scope.Receipt),
    };
}
```

- **Read** the scope's properties. The component redraws when the scope changes: once per update window, with all
  the changes of the window, and then confirms the render with `Scope.MarkRendered()`.
- **Act** through the scope's actions, from event handlers. A failed action reaches the presenter's
  `OnActionFailure`, as on every host.
- **Children:** `Slot(scope)` draws a child scope with its view (nothing for `null`); `Item(scope)` draws a row of a
  list. A child redraws on its own: a change to a child does not redraw the parent.
- **No state in fields.** MauiReactor builds a new component object at each render of the parent, reuses a
  component when its slot receives another scope, and a `CollectionView` recycles its cells. The component follows the
  scope it draws now; what only the view knows goes in its local state (below).
- **Names.** MauiReactor's `Component` has a factory method per control (`Stepper()`, `Entry()`, `Tab()`...). A helper
  of yours with one of those names, imported with `using static`, loses to the inherited method: give it another name.

### State only the view knows

The text being typed before it is sent, a quantity picked, the tab chosen: none of it belongs to the presenter.
`ScopeComponent<TScope, TLocal>` keeps it in `Local`, for as long as the view draws the same scope; another scope
starts it anew. `UpdateLocal` changes it and redraws:

```csharp
// samples/WdcStore/WdcStore.Maui/Views/ProductView.cs
public sealed class ProductView : ScopeComponent<ProductScope, ProductView.Chosen>
{
    public sealed class Chosen
    {
        public int Quantity { get; set; } = 1;
    }

    protected override VisualNode Draw() => Card(
        // ...
        QuantityPicker(Local.Quantity,
            () => UpdateLocal(c => c.Quantity = Math.Max(1, c.Quantity - 1)),
            () => UpdateLocal(c => c.Quantity++),
            "quantity"),
        Primary("🛒 " + T(MessageKeys.ProductAddToCart), () => _ = Scope.OnAddToCart(Local.Quantity)));
}
```

Text being typed is written to `Local` as it changes (`OnTextChanged(text => Local.UserName = text)`), with no redraw,
and sent on the action (`LoginView`). Text the presenter follows as it is typed goes to the scope instead
(`AmendView`: `OnTextChanged(text => _ = Scope.OnChangeReason(text))`).

### Lists

A `CollectionView` sees rows added or removed through the list's `CollectionChanged`. A `ScopeList<T>` raises it at
the flush when it knows its property name:

```csharp
public sealed class CartScope : Scope
{
    public CartScope() => Lines = new ScopeList<CartLineScope>(this, nameof(Lines));

    public ScopeList<CartLineScope> Lines { get; }
}
```

Without the name, the rows already drawn keep updating, but a row added or removed does not show.

## 5. Test the views

MauiReactor's `TemplateHost` renders a component tree without a running MAUI application, and renders again at once
when a component is invalidated, so a test sees the screen right after the update window. The render runs on the
application's dispatcher, as on the device: with `Wdc.Cube.Testing`'s `ManualDispatcher` and a fake clock,

```csharp
var dispatcher = new ManualDispatcher();
var time = new FakeTimeProvider();
var scope = new CartScope();
_ = new ScopeUpdateManager(new UpdateScheduler(dispatcher, time), scope);

ITemplateHost? host = null;
dispatcher.Run(() =>
{
    host = TemplateHost.Create(new ContentPage { views.Render(scope) });
    return Task.CompletedTask;
});

dispatcher.Run(() => { scope.Total = 10m; return Task.CompletedTask; });
time.Advance(UpdateScheduler.DefaultWindow);
dispatcher.RunPending();

Assert.Equal("$10.00", host!.Find<Microsoft.Maui.Controls.Label>("total").Text); // AutomationId("total")
```

`tests/Wdc.Cube.Maui.Tests` uses this setup. What only the device shows (layout, gestures, the system's Back) is
checked on an emulator or simulator. There, an `AutomationId` is the view's `resource-id` on Android
(`<package>:id/<AutomationId>`), which `adb shell uiautomator dump` lists, and its accessibility identifier on iOS,
which an XCUITest finds (`app.buttons["buy"]`). On iOS, the system may show sheets of its own over the app (after a
sign-in, the offer to save the password); the first touch then closes the sheet.

## 6. The server from Android

Recent Android versions keep apps off the local network without a permission of their own, the emulator's
`10.0.2.2` (the machine) included: a connection there just times out. In development, point the app at
`http://localhost:<port>` and forward the device's port to the machine with `adb reverse tcp:<port> tcp:<port>`.
Plain HTTP needs a network security configuration that allows it for `localhost` only
(`Platforms/Android/Resources/xml/network_security_config.xml`); iOS allows it to the local network with
`NSAllowsLocalNetworking` in `Info.plist`.

## 7. Trimming

The package is marked trimmable and AOT compatible, and MauiReactor builds with no trimming warnings: the sample, built
in Release with `TrimMode=full`, gives none on Android or iOS. A value the app takes from its build (the sample's
server address) goes in a `RuntimeHostConfigurationOption` and is read with `AppContext.GetData`, which trimming
keeps; an assembly attribute read at run time would be removed:

```xml
<ItemGroup>
  <RuntimeHostConfigurationOption Include="WdcStore.StoreServer" Value="$(StoreServer)" />
</ItemGroup>
```

```csharp
public static Uri ServerAddress { get; } = new((string)AppContext.GetData("WdcStore.StoreServer")!);
```

See [Trimming and AOT](trimming-and-aot.md).
