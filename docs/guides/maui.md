# Hosting in .NET MAUI

`Wdc.Cube.Maui` draws a Cube application on Android and iOS with .NET MAUI and
[MauiReactor](https://github.com/adospace/reactorui-maui), which writes the UI as C# components instead of XAML. The
presentation is the same project a Blazor or Avalonia host draws; only the host changes. It brings three pieces:

- `MauiPresentation.CreateDispatcher(IDispatcher)`, which runs the presentation on MAUI's UI thread;
- `ScopeComponent<TScope>`, the base of the components that draw scopes, which confirms each render;
- `ScopeViewCatalog`, which says which component draws each scope type.

With no address bar, the history is a `MemoryHistoryManager`, which still gives the application Back, Forward and deep
links. For the reasons behind the pieces, see [Update cycle](../concepts/update-cycle.md),
[Dispatcher](../concepts/dispatcher.md) and [History](../concepts/history.md).

## 1. The project

The package targets plain `net10.0` and `net11.0`: it builds and tests without the mobile workloads, and an Android or
iOS app uses it as is. The app itself needs the workloads (`dotnet workload install maui-android maui-ios`) and, for
Android, a JDK 17 or 21 (`JAVA_HOME`).

```xml
<PropertyGroup>
  <TargetFrameworks>net11.0-android;net11.0-ios</TargetFrameworks>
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

The application presenter is built with two host-specific arguments: MAUI's dispatcher and an in-memory history. The
page that hosts the application builds it on its first render, when MAUI's application and dispatcher exist:

```csharp
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiReactorApp<MainPage>();
        return builder.Build();
    }
}

public sealed class MainPage : Component
{
    private static readonly ScopeViewCatalog Views = ViewCatalog.Create();
    private static RootPresenter? s_presenter;

    public override VisualNode Render()
    {
        if (s_presenter is null)
        {
            var dispatcher = MauiPresentation.CreateDispatcher(Microsoft.Maui.Controls.Application.Current!.Dispatcher);
            s_presenter = new RootPresenter(new MemoryHistoryManager(), service, dispatcher);
            _ = s_presenter.Start(); // the first navigation
        }

        return new ContentPage { Views.Render(s_presenter.Scope) };
    }
}
```

- `MauiPresentation.CreateDispatcher` posts to MAUI's dispatcher. Presenters, flushes and views share the UI thread,
  and an `await` in a presenter comes back to it through MAUI's synchronization context. Do not use
  `ConfigureAwait(false)` in presentation code.
- `MemoryHistoryManager(address)` starts at `address`: empty for the default face, or a deep link.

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
- **No state of its own.** MauiReactor builds a new component object at each render of the parent, reuses a
  component when its slot receives another scope, and a `CollectionView` recycles its cells. The component follows the
  scope it draws now, so all of that is correct as long as the view keeps nothing outside the scope.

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
checked on an emulator or simulator.

## 6. Trimming

The package is marked trimmable and AOT compatible, and MauiReactor builds with no trimming warnings: an iOS app
published with `TrimMode=full` gives none. See [Trimming and AOT](trimming-and-aot.md).
