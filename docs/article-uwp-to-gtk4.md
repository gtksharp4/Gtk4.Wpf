# Running a UWP App on Gtk4.Uwp: One Codebase, Three Desktops

## What this gets you

A UWP application (`Windows.UI.Xaml`, `Window.Current`, `CoreDispatcher`) runs on Windows 10/11 only, and Microsoft no
longer evolves the platform. **Gtk4.Uwp** reimplements the UWP surface in its real `Windows.UI.Xaml.*`,
`Windows.UI.Core` and `Windows.*` namespaces on top of **GTK 4**, so the same XAML and C# run on **Windows, Linux and
macOS**. One package, **`Gtk4.Uwp`**, rewrites the project file. The pages, the `App`, the XAML, `{x:Bind}` and
`{Binding}`, the styles and the view models stay as they are.

The layer does not contain a second UI stack. `Gtk4.Uwp.Xaml` is compiled from the sources of the WinUI layer
([article](article-winui-to-gtk4.md)) after a build-time namespace rewrite, and renders through the same GTK 4 engine as
[`Gtk4.Wpf`](article-wpf-to-gtk4-forms.md). That has two consequences you should know before starting: the controls look
like WinUI 3 on GTK (see "Limits"), and a fix in one layer reaches the others.

| | UWP | Gtk4.Uwp |
| --- | --- | --- |
| Platforms | Windows 10/11 only | Windows, Linux, macOS |
| Rendering | the Windows XAML framework | GTK 4 widgets (GtkSharp 4) through the Gtk4.Wpf engine |
| XAML namespace | `.../winfx/2006/xaml/presentation` | the same |
| API surface | Windows SDK projection 10.0.26100 | a subset with the same names and signatures, checked against it |
| Packaging | MSIX, sandbox, package identity | an ordinary .NET executable; the manifest is read for identity and icon only |
| Threads | one thread per view | one UI thread for every view (see "App model") |
| Control set | system controls + WinUI 2 | the census-ranked controls + WinUI 2 (`muxc`) |

## Prerequisites

- **.NET SDK 10.0.100 or later.**
- **Native GTK 4**, as for the other layers: on Windows the build downloads GTK 4.22 into `%LOCALAPPDATA%\Gtk`; on Linux
  install the distribution's GTK 4 (`sudo apt install libgtk-4-1`, and a display or `xvfb-run`); on macOS
  `brew install gtk4`. No Windows SDK runtime is needed on any OS.

## Add the package

Two project shapes exist. Both end in a plain `net10.0` SDK-style project that builds with `dotnet build`.

### SDK-style UWP (`UseUwp`, `net9.0-windows10.0.x`)

Add one reference and build twice:

```xml
<ItemGroup>
  <PackageReference Include="Gtk4.Uwp" Version="..." />
</ItemGroup>
```

```bash
dotnet build -p:EnableWindowsTargeting=true   # converts the project and stops (exit code 10 of the converter)
dotnet build                                  # the clean build
```

An MSBuild target cannot retarget a build that is already running, so the first build rewrites the `.csproj` and stops
with a message; the second compiles the converted project. The rewrite is idempotent. `-p:EnableWindowsTargeting=true`
is only needed on Linux and macOS, for the first build.

### Classic UWP (non-SDK, `TargetPlatformIdentifier=UAP`)

`dotnet build` cannot evaluate this shape: the project imports the Windows XAML targets of Visual Studio. Use the
converter as a .NET tool, on any OS and without Visual Studio:

```bash
dotnet new tool-manifest
dotnet tool install Gtk4.ProjectConverter
dotnet tool run gtk4-convert --framework Uwp App.csproj    # exit code 10: rewritten
dotnet add App.csproj package Gtk4.Uwp                     # the converter does not add it to this project
dotnet build
```

(Visual Studio's `MSBuild.exe -restore` also works: the package converts on that first build.) The converter turns the
project into an SDK-style `net10.0` project and keeps `Content`, `Page`, `Compile` items
and the manifest. See [`Gtk4.Wpf.ProjectConverter/ReadMe.md`](../Gtk4.Wpf.ProjectConverter/ReadMe.md) for the exit
codes. A project that uses `packages.config` is refused (exit code 20, nothing is modified): migrate it to
`PackageReference` first. Without the `Gtk4.Uwp` reference the build warns with `GTK4UWP104`; the converter adds the
reference only to sibling projects that the main project references.

### What the package does at build time

- Rewrites the project (frameworks, UWP opt-ins, `Microsoft.NETCore.UniversalWindowsPlatform`, WinUI 2 and unsupported
  packages) and reports what it could not carry over as `GTK4UWP101` to `GTK4UWP106`.
- Compiles the markup with `Gtk4Framework=Uwp`: `InitializeComponent`, `x:Name` fields, `{x:Bind}` code,
  `x:DeferLoadStrategy`/`x:Load` and the generated `Program.Main`. You write no bootstrap.
  [`uwp/markup-compiler.md`](uwp/markup-compiler.md) has the details.
- Copies `Content` items, `.resw` files and `Package.appxmanifest` to the output (opt-outs
  `SkipGtkFormsCopyContent`, `SkipGtk4UwpCopyResw`, `SkipGtk4UwpCopyManifest`).
- Scans the C# sources for namespaces that are not implemented and reports `GTK4UWP001` before the compiler fails on
  them (`Gtk4UwpUnsupportedApiSeverity` = `warning`, `error` or `none`).

## What converts

The proof is the **Blank App**: `Gtk4.UwpSample` is the classic template's code (App, MainPage, assets, manifest,
resources) with a greeting, and runs through the layer.

```csharp
// App.xaml.cs, as the template writes it; Program.Main is generated from App.xaml.
sealed partial class App : Application
{
    public App()
    {
        InitializeComponent();
        Suspending += OnSuspending;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs e)
    {
        // create the root Frame, navigate to MainPage, Window.Current.Activate()
    }
}
```

What carries over unchanged: `Window.Current`, `Frame`/`Page` navigation and `SystemNavigationManager`, the layout,
input, list, navigation and dialog controls with their default styles, `ThemeResource` with light and dark,
`VisualStateManager`, `{x:Bind}`, `{Binding}`, `x:Uid` with `.resw`, `CoreDispatcher`, `Application.Suspending`,
`ApplicationData`, `StorageFile` and the pickers, the clipboard, `Launcher`, and `Package.Current`. Two documents say
exactly where each of them stands:

- [`uwp/support-matrix.md`](uwp/support-matrix.md): generated against the real metadata; for `Windows.UI.Xaml*`,
  `Windows.UI.Core` and `Windows.ApplicationModel.Activation` it lists 1,084 types implemented, 34 partial (with the
  missing members) and 307 unsupported (mostly maps, activation kinds and a few specialised controls).
- [`uwp/unsupported-apis.md`](uwp/unsupported-apis.md): the WinRT namespaces that are not implemented, with the
  reason. Those are the ones `GTK4UWP001` reports.

## WinUI 2

UWP apps usually take controls from the WinUI 2 library (`xmlns:muxc="using:Microsoft.UI.Xaml.Controls"`:
`NavigationView`, `TabView`, `InfoBar`, `NumberBox`, `XamlControlsResources`, ...). `Gtk4.Uwp.WinUI2` provides the
`Microsoft.UI.Xaml` 2.8.7 surface under its own names, and the `Gtk4.Uwp` package references it, so the usings and the
XAML stay. A `Microsoft.UI.Xaml` package reference is removed by the converter; no package is needed. The generated
[`uwp/winui2-support-matrix.md`](uwp/winui2-support-matrix.md) lists 215 types implemented, 6 partial and 10
unsupported; how it is built and what is stored but not applied (compact resources, `XamlControlsResources.Version`) is
in [`uwp/winui2.md`](uwp/winui2.md).

## The app model differs, on purpose

UWP's process model (one thread per view, suspension by the OS, background tasks) has no GTK equivalent, so the layer
keeps the API and states each difference rather than faking it. Read these two before porting an app that uses
secondary views, lifecycle events or the title bar:

- [`uwp/app-model.md`](uwp/app-model.md): **one UI thread for every view** (`CoreApplication.CreateNewView()` makes a
  second GTK window on the same thread; `Window.Current` follows the dispatcher the code runs for); `CoreWindow` input
  events, `CoreDispatcher` priorities, `Suspending` when the last window closes or the session ends (with deferrals and
  a 5 s deadline), `Resuming` never raised (nothing suspends a process without ending it), `PreviousExecutionState`
  from a marker file, protocol and file activation from the command line, and no background task host.
- [`uwp/shell.md`](uwp/shell.md): `ApplicationView`, title bars (including `ExtendViewIntoTitleBar`),
  `SystemNavigationManager.BackRequested`, `UISettings`, `DisplayInformation` and the manifest identity.
- [`uwp/controls.md`](uwp/controls.md): `MediaElement` and `WebView` (which engine each OS uses), the reveal and acrylic
  brushes, and the places where the UWP shape of an API differs from WinUI 3.

## Platform coverage

CI is `.github/workflows/build-and-test.yml`, with the scripts in `scripts/ci`. The table says what exists for the UWP
layer and where it runs; a dash means it is not wired.

| | Windows | Linux | macOS |
| --- | --- | --- | --- |
| GTK 4 in CI | gvsbuild 4.22 | Ubuntu 24.04 `libgtk-4-1` (4.14), Xvfb | Homebrew `gtk4`, Quartz |
| CI job gates the build | yes | yes | no (`continue-on-error`) |
| `Gtk4.Uwp.Conformance.Tests` (API against the real metadata, no GTK) | run | run | run |
| `Gtk4.Uwp.Tests` (real GTK widgets: `Window.Current`, dispatcher, `Frame`, lifecycle, WinUI 2) | run | run | run in CI, not gating (`continue-on-error`) |
| `Gtk4.Uwp.Testing.Tests` (UI driver over the automation tree) | run | run | run in CI, not gating (`continue-on-error`) |
| Drop-in gate: add `Gtk4.Uwp` to the Blank App, convert, build, run | `UwpConversionBuildAndRunTests` in the Windows CI job (.NET 9 shape, and the classic shape through `gtk4-convert`; the Visual Studio MSBuild classic case skips without it) | `scripts/uwp/hello-gate-linux.sh` in Docker, in the Linux CI job (.NET 9 shape, and the classic shape through `gtk4-convert`) | not run |
| Corpus measurement (`scripts/uwp/measure-corpus.*`) | yes | yes | not run |
| Shell app (title bar, `ApplicationView`, navigation, lifecycle: `ShellAppTests`) | run | run | wired in CI, not run |
| Pixel comparison against real UWP | none ([`uwp/fidelity.md`](uwp/fidelity.md)) | none | none |

The corpus ([`uwp/samples-coverage.md`](uwp/samples-coverage.md): the Windows universal samples, the Xaml Controls
Gallery of the WinUI 2 era and the Contoso orders sample) was measured at 196 projects: 195 convert, 22 build and run
headless (the window maps). The rest stop at a named missing API, listed in that file; the most frequent blockers are
the device enumeration and sensor namespaces, `CaptureElement` and `Windows.Networking`. The WinUI 2 Gallery pages are
measured separately: 54 of 99 pages load ([`uwp/winui2-gallery.txt`](uwp/winui2-gallery.txt)). This is an honest measure of
the current coverage, not a promise that an arbitrary UWP app builds.

Behaviour that differs by OS:

- **Application data:** `ApplicationData.Current` folders live under the .NET local application data folder plus
  `Packages/<family name>`.
- **File names:** `ms-appx:///` paths and resource folders must match the case on disk on Linux.
- **Fonts and look:** `Segoe UI Variable` exists on Windows only; elsewhere GTK substitutes a font, so text metrics
  differ a little.
- **Media and web:** `MediaElement` has no decoder on the Windows GTK runtime (sources end in `MediaFailed`);
  `WebView` uses the OS engine (WebView2, WebKitGTK, WKWebView) with the gaps in `uwp/controls.md`.
- **Window sizing:** a shown window does not shrink through the preferred size on the Windows backend, and no GTK 4
  backend lets an app position its own window.

## Limits

- **Look.** The Windows SDK `generic.xaml` (the UWP default styles) is not redistributable. A UWP page therefore looks
  like WinUI 3 on GTK: rounded corners, WinUI 3 control heights and templates. Templates your app copied from the SDK
  are applied as written. There are no reference captures of real UWP renderings.
- **Services without a portable mapping:** background tasks, device enumeration and sensors, media capture, tile and
  badge rendering (accepted and dropped), part of cryptography. [`uwp/unsupported-apis.md`](uwp/unsupported-apis.md)
  has the list.
- **Third-party UWP packages** (Windows Community Toolkit, Win2D, behaviors) bind the real Windows SDK and are removed
  by the converter with a warning, not replaced.
- **Errors** surface as .NET exceptions where UWP throws a `COMException` with an HRESULT.
- **Visual Studio's own project templates** have not been run through the gate (see
  [`uwp/phase0.md`](uwp/phase0.md) for what that needs). The Blank App fixtures are the template's code in the converter's
  project shapes.

A practical order of work: convert, build, read the `GTK4UWP001` and compiler messages (a missing type or member names
the gap), then run the app and walk the pages. [`Gtk4.Uwp.Testing`](../Gtk4.Uwp.Testing/ReadMe.md) drives an app in
process for UI tests.

## Summary

1. Add **`Gtk4.Uwp`** to the project (SDK-style: build twice; classic: `gtk4-convert --framework Uwp` first).
2. Keep your code, XAML, bindings, styles and view models.
3. Check `GTK4UWP001`, the support matrix and `app-model.md` for what your app uses.
4. Run the same build on Windows, Linux and macOS.

---

*Part of the Gtk4.Wpf repository. See also the [documentation index](ReadMe.md), the plan
[`plans/uwp-on-gtk4.md`](plans/uwp-on-gtk4.md), the [`Gtk4.Uwp` package readme](../Gtk4.Uwp/ReadMe.md), and the sibling
articles for [WinUI](article-winui-to-gtk4.md) and [WPF](article-wpf-to-gtk4-forms.md).*
