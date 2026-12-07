# Running a WinUI 3 App on Gtk4.WinUI — One Codebase, Three Desktops

## What this gets you

A WinUI 3 application (the Windows App SDK, `Microsoft.UI.Xaml`) runs on Windows only. **Gtk4.WinUI**
reimplements the WinUI surface in its real `Microsoft.UI.Xaml.*`, `Microsoft.UI.*` and `Windows.*` namespaces on
top of **GTK 4**, so the *same* XAML and C# run on **Windows, Linux and macOS** from one project.

As with [`Gtk4.Wpf`](article-wpf-to-gtk4-forms.md) for WPF, there is almost nothing to translate. A single package,
**`Gtk4.WinUI`**, rewrites the project file; your `App`, `Window`s, `Page`s, XAML, `{x:Bind}` and `{Binding}`
markup, styles and view models stay as they are. This article is the step-by-step, and what to check when
something does not carry over.

| | WinUI 3 | Gtk4.WinUI |
| --- | --- | --- |
| Platforms | Windows 10/11 only | Windows, Linux, macOS |
| Rendering | the WinUI compositor (DirectX) | GTK 4 widgets (via GtkSharp 4), through the Gtk4.Wpf engine |
| XAML namespace | `.../winfx/2006/xaml/presentation` | the same |
| API surface | Windows App SDK | a subset of the Windows App SDK 2.7.0 projection, same names and signatures |
| Packaging | MSIX or unpackaged | an ordinary .NET executable (no MSIX, no package identity) |
| Control set | full WinUI | the census-ranked WinUI controls (see "What does not port automatically") |

## Prerequisites

### 1. .NET SDK

```
.NET SDK 10.0.100 or later
```

Pin it in `global.json` if you want reproducibility (`rollForward: latestFeature`).

### 2. Native GTK 4 runtime

The managed binding (`GtkSharp4`, GTK 4.22) comes with the package; the native GTK 4 libraries come per OS:

| OS | Native GTK 4 | What you do |
| --- | --- | --- |
| Windows | gvsbuild GTK 4.22, downloaded by the `GtkSharp4` build targets into `%LOCALAPPDATA%\Gtk\4.22.4` on the first build | nothing (`SkipGtkInstall=true` opts out if you provide GTK yourself) |
| Linux | the distribution's GTK 4 | install it, e.g. `sudo apt install libgtk-4-1` (Ubuntu 24.04 ships 4.14, which CI uses); a display server is needed (X11/Wayland, or `xvfb-run` headless) |
| macOS | Homebrew's GTK 4 | `brew install gtk4`; GTK renders through the Quartz backend |

The Windows App SDK runtime is not needed on any OS.

## Set up the project — add one package

Add a single `PackageReference` to **`Gtk4.WinUI`** in your existing WinUI 3 project:

```xml
<ItemGroup>
  <PackageReference Include="Gtk4.WinUI" Version="..." />
</ItemGroup>
```

The package pulls in `Gtk4.WinUI.Foundation`, `Gtk4.WinUI.Xaml` and the markup compiler, and at build time:

- **Rewrites the `.csproj`** — collapses the Windows target framework (`net8.0-windows10.0.19041.0`,
  `net10.0-windows10.0.26100.0`, ...) to `net10.0`, and removes the Windows App SDK opt-ins (`UseWinUI`,
  `EnableMsixTooling`, `WindowsPackageType`, `WindowsAppSDKSelfContained`, `TargetPlatform*Version`, `Platforms`,
  `PublishProfile`, Windows `RuntimeIdentifier`s) and the `Microsoft.WindowsAppSDK`, `Microsoft.Windows.SDK.BuildTools`
  and `Microsoft.Windows.CsWinRT` package references. `OutputType`, the manifest, the icon, `Content` items and the
  `Publish*` properties stay. Third-party WinUI libraries (`CommunityToolkit.WinUI.*`, `WinUIEx`, `Win2D`, ...) bind the
  real Windows App SDK, so the converter replaces each with a comment saying so. Sibling `UseWinUI` projects
  referenced by the app are converted with the same rules. A legacy (non-SDK-style) project is refused (exit code
  20) and left untouched.
- **Compiles your markup** — `Gtk4Framework=WinUI` tells the markup compiler the XAML is WinUI (the namespace URI is
  the same as WPF's). It generates `InitializeComponent`, the `x:Name` fields, the `{x:Bind}` code and the
  `Program.Main` that calls `Application.Start` and creates your `App`. You write no bootstrap.
- **Copies `Content` items and `.resw` files** to the output, keeping their relative paths (`ms-appx:///` URIs and
  `ResourceLoader`/`x:Uid` resolve against the application directory).
- **Reports unsupported WinRT namespaces** as `GTK4WINUI001` before the compiler fails on them (see below).

The same rewrite is available as a .NET tool, `dotnet tool run gtk4-convert --framework WinUI App.csproj` (package `Gtk4.ProjectConverter`), which needs no first build and works on any OS.

Because an MSBuild target cannot retarget the build already running, the conversion is **one-time**: the **first**
build rewrites the project and stops with a message asking you to build again, and the **second** build is the
clean one. The rewrite is idempotent.

On **Linux and macOS** the first build still sees the `net*-windows` target framework, so pass
`-p:EnableWindowsTargeting=true` once, or restore fails with NETSDK1100 before the converter runs:

```bash
dotnet build -p:EnableWindowsTargeting=true   # converts the project and stops
dotnet build                                  # the clean build
```

Opt-outs: `SkipGtkFormsConvert=true` (the rewrite), `SkipGtkFormsCopyContent=true` and `SkipGtk4WinUICopyResw=true`
(the copies), `Gtk4WinUIUnsupportedApiSeverity` = `warning` (default), `error` or `none`, and
`SkipGtk4WinUIUnsupportedApiCheck=true`. The package README, [`Gtk4.WinUI/ReadMe.md`](../Gtk4.WinUI/ReadMe.md),
lists them all.

## What you change in the code

Usually nothing. The unmodified `dotnet new winui` template, `Gtk4.WinUISample` in this repository, is the proof:

```csharp
// App.xaml.cs — the template's own code; Program.Main is generated from App.xaml.
public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Activate();
    }
}
```

`Window` (not a `UIElement`, as in WinUI) with `AppWindow`, `Frame`/`Page` navigation, `Grid`/`StackPanel`/`Canvas`,
`Border`, `ScrollViewer`, the input controls (`TextBox`, `ComboBox`, `ToggleSwitch`, `NumberBox`, ...), `ListView`/
`GridView` with `DataTemplate`, `NavigationView`, `TabView`, `ContentDialog`, flyouts and `CommandBar`, `Style`/
`ControlTemplate`/`VisualStateManager` with the Fluent default styles, `{ThemeResource}` with Light and Dark,
`{x:Bind}` (typed paths, function bindings, `x:DataType` in templates), `{Binding}` (including TwoWay), `x:Uid` with
`.resw`, `DispatcherQueue`, and the `Windows.Storage`/pickers/clipboard/launcher basics keep their WinUI names and
behaviour. [`winui/support-matrix.md`](winui/support-matrix.md) lists every type as implemented, partial or
unsupported, with the missing members.

## Assets

`Content` items are copied to the output directory with their relative paths, and `ms-appx:///Assets/logo.png` or a
relative `Source="Assets/logo.png"` resolves against it. Keep the files at the same relative path in the project.

## Building and running on each OS

After the one-time conversion the build is plain `dotnet`, and the **same** output runs on all three OSes.

```powershell
dotnet build MyApp.csproj
dotnet run   --project MyApp.csproj
```

### Windows

- The first build downloads the GTK 4 runtime (see Prerequisites); no `DISPLAY`, no X server — the Win32 GDK
  backend is used directly.
- `WinRT.Interop.WindowNative.GetWindowHandle` returns the real window handle, so Win32 interop that only needs an
  `HWND` keeps working on Windows.

### Linux

```bash
dotnet run --project MyApp.csproj
```

- Needs a display server (X11 or Wayland). Force X11 with `GDK_BACKEND=x11` if a renderer misbehaves.
- **Headless/CI** needs a virtual framebuffer, large enough for your windows:

  ```bash
  xvfb-run -a --server-args="-screen 0 1280x1024x24" \
    env GDK_BACKEND=x11 dotnet run --project MyApp.csproj
  ```

- `AppWindow.Move` and `AppWindow.Position` only remember the value: GTK 4 has no window-position API on X11,
  Wayland or macOS.

### macOS

```bash
dotnet run --project MyApp.csproj
```

- Install GTK 4 with `brew install gtk4`; GTK renders through the Quartz GDK backend. If the GTK libraries are not
  found at startup, point the loader at Homebrew's lib folder (`DYLD_FALLBACK_LIBRARY_PATH="$(brew --prefix)/lib"`),
  as the CI script does.
- GTK on Quartz must run on the process's main thread; the generated `Program.Main` runs `Application.Start` there.
- On Apple Silicon, make sure the GTK 4 arch matches the .NET runtime arch (both arm64, or both x64 under Rosetta).

## Platform coverage

What runs where, and how it is verified. CI is `.github/workflows/build-and-test.yml` (scripts in `scripts/ci`); it
runs on every push to `main`.

| | Windows | Linux | macOS |
| --- | --- | --- | --- |
| GTK 4 used in CI | gvsbuild 4.22 | Ubuntu 24.04 `libgtk-4-1` (4.14), Xvfb | Homebrew `gtk4`, Quartz |
| CI job gates the build | yes | yes | no (the hosted runner stalls the GTK process; failures are read against the stall log) |
| WinUI suites (Foundation, MarkupCompiler, GTK controls, UI driver) | run | run | run |
| Drop-in: convert, build and run the unmodified `dotnet new winui` template | `WinUIConversionBuildAndRunTests` | `scripts/winui/hello-gate-linux.sh` in Docker | not run |
| Pixel comparison against real WinUI ([`winui/fidelity.md`](winui/fidelity.md)) | run | skipped (needs Segoe UI Variable) | skipped |
| `WebView2` engine ([`winui/webview2.md`](winui/webview2.md)) | Edge WebView2 (Evergreen runtime), `WebView2EdgeTests` run | WebKitGTK 6.0 (`libwebkitgtk-6.0-4`), `WebView2WebKitGtkTests` run | WKWebView (system WebKit), `WKWebViewEngineTests` run (not yet verified on a Mac) |

Behaviour that differs by OS:

- **Window handle:** `WindowNative.GetWindowHandle` returns the real `HWND` on Windows and a stable, process-unique
  value elsewhere (enough for `InitializeWithWindow` and `Win32Interop.GetWindowIdFromWindow` round trips, not for
  P/Invoke).
- **Window position:** `AppWindow.Move`/`Position` move the window on Windows only; GTK 4 has no position API on X11,
  Wayland or Quartz, so elsewhere the value is remembered.
- **Application data:** `ApplicationData.Current` folders live under the .NET local application data folder plus
  `Packages/<family name>`: `%LOCALAPPDATA%` on Windows, `~/.local/share` on Linux, `~/Library/Application Support`
  on macOS.
- **File names:** Linux file systems are case-sensitive, so `ms-appx:///` paths and `Strings/<language>` folders
  must match the case on disk there; Windows and macOS are case-insensitive.
- **Fonts and look:** WinUI's Segoe UI Variable exists only on Windows; elsewhere GTK substitutes a font, so text
  metrics and layout widths differ a little. The Fluent look is otherwise the same on every OS.
- **WebView2:** the page renders inside the GTK window with the browser of the OS. On Windows and macOS the browser
  is a native window above the GTK content (GTK popups cannot draw over it); on Linux it is an ordinary GTK widget.
  Without the engine (no WebView2 runtime, no WebKitGTK) `EnsureCoreWebView2Async` fails as with a missing runtime
  on Windows. Per-OS deviations: [`winui/webview2.md`](winui/webview2.md).
- **macOS open item:** in CI one WinUI test,
  `ContentDialogTests.An_element_title_is_shown_in_the_dialog`, fails on Quartz (an element dialog title never
  settles); see the plan's Progress log.

## Threading

WinUI's rule carries over: **everything that touches a control runs on the UI thread**. Marshal back exactly as in
WinUI:

```csharp
DispatcherQueue.TryEnqueue(() => StatusText.Text = "done");
```

`DispatcherQueue.GetForCurrentThread()`, `DispatcherQueueTimer` and `Window.DispatcherQueue` work as in WinUI, on the
GTK main loop.

## What does not port automatically

The layer implements a subset of the Windows App SDK, chosen by how often real apps use each API (the census in
[`winui/census.md`](winui/census.md)). Three documents tell you what to expect:

- [`winui/unsupported-apis.md`](winui/unsupported-apis.md) — WinRT namespaces the layer does not implement and why
  (for example toast notifications, background tasks, `AppLifecycle` and other Windows App SDK services;
  `Package.Current` and `ApplicationData` work without MSIX). A reference to one of them is reported as `GTK4WINUI001` at build time, so you see the list for your
  app before the compiler errors.
- [`winui/support-matrix.md`](winui/support-matrix.md) — every WinUI type as implemented, partial (with the missing
  members) or unsupported.
- [`winui/samples-coverage.md`](winui/samples-coverage.md) — how the WinUI-Gallery and Windows App SDK sample
  projects fare through the drop-in: which convert, build and run, and the first missing API of each.

Things to expect beyond the lists:

- **Look:** the Fluent default styles are reproduced, and [`winui/fidelity.md`](winui/fidelity.md) measures the main
  controls pixel by pixel against real WinUI. Text is rendered by Pango rather than DirectWrite, Mica and acrylic
  backdrops are flat colours, and `SymbolIcon`/`FontIcon` glyphs from Segoe Fluent Icons currently show as boxes
  (Pango's font map does not offer the symbol font; an open fidelity item).
- **Markup:** the attribute forms of `x:Bind`, `x:Load` and `x:DeferLoadStrategy` are build errors; `x:Phase` is
  accepted but there is no virtualisation.
- **Errors:** some failures surface as .NET exceptions (`InvalidOperationException`, `ArgumentException`) where
  WinUI throws a `COMException` with an HRESULT; code that catches `COMException` by HRESULT needs checking.
- **Third-party WinUI libraries** (Community Toolkit, Win2D, WinUIEx) do not run, because they bind the real
  Windows App SDK.

A pragmatic order of work: convert and build the project, then fix what `GTK4WINUI001` and the compiler report (a
missing type or member names the gap); run it, and walk the pages one at a time. `Gtk4.WinUI.Testing`
([`README`](../Gtk4.WinUI.Testing/ReadMe.md)) drives a WinUI app in process for UI tests.

## Summary

1. Add one `PackageReference` to **`Gtk4.WinUI`** — it turns the project into a cross-platform GTK executable (build
   twice the first time, with `-p:EnableWindowsTargeting=true` on Linux and macOS; the conversion is one-time and
   idempotent).
2. Keep your code, XAML, `{x:Bind}` bindings, styles and view models as they are.
3. Check `GTK4WINUI001` and the support matrix for the APIs your app uses.
4. Run the **same** build on Windows, Linux and macOS — GTK 4 is downloaded on Windows and installed from the
   distribution or Homebrew elsewhere, and the Windows App SDK runtime is not needed on any of them.

The reward is the WinUI codebase you already have, no longer tied to Windows.

---

*Part of the Gtk4.Wpf repository. See also the [documentation index](ReadMe.md), the plan
[`plans/winui3-on-gtk4.md`](plans/winui3-on-gtk4.md), the WPF counterpart
[`article-wpf-to-gtk4-forms.md`](article-wpf-to-gtk4-forms.md), and the `Gtk4.WinUISample` project for a complete
runnable example.*
