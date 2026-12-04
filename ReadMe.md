# Gtk4.Wpf — WPF on GTK 4 #

Run an **unmodified WPF** application — its `System.Windows.*` code and WPF XAML, with **no namespace
or XAML changes** — as a native desktop app on **Windows, Linux and macOS**, powered by a GTK 4
engine. The WPF types are reimplemented in their real `System.Windows.*` namespaces, so your code
binds against them unchanged; only the project file is rewritten (strip `UseWPF`, retarget to
`net10.0`) by a one-time, idempotent converter.

A second layer, **WinUI 3 on GTK 4** (`Gtk4.WinUI*`), does the same for an unmodified WinUI 3 app
(`Microsoft.UI.Xaml.*`, the Windows App SDK 2.7.0 surface) and uses the WPF layer as its rendering engine
(see [WinUI on GTK 4](#winui-on-gtk-4)).

Lineage: this began as a fork of [`xamarin/Xamarin.Forms`](https://github.com/xamarin/Xamarin.Forms)
(MIT) and once also carried a full Xamarin.Forms→GTK 4 port; that port has been removed and the
repository is now the WPF-on-GTK compatibility layer and the WinUI-on-GTK layer built on it.

**Documentation:** [`docs/ReadMe.md`](docs/ReadMe.md) is the index of every maintained document. Key entry
points: the WPF plan [`docs/plans/gtk-forms-wpf-on-gtk-1to1.md`](docs/plans/gtk-forms-wpf-on-gtk-1to1.md), the
WinUI plan [`docs/plans/winui3-on-gtk4.md`](docs/plans/winui3-on-gtk4.md), the porting walkthroughs
[`docs/article-wpf-to-gtk4-forms.md`](docs/article-wpf-to-gtk4-forms.md) (WPF) and
[`docs/article-winui-to-gtk4.md`](docs/article-winui-to-gtk4.md) (WinUI 3), and [`CLAUDE.md`](CLAUDE.md).

## How it works

1. Add **one** `PackageReference` to `Gtk4.Wpf` to an existing WPF project.
2. On the first build, the package's converter rewrites the `.csproj` (removes `UseWPF`, collapses
   `net*-windows` to `net10.0`) and stops with a message to re-run.
3. The second build compiles the **unchanged** `System.Windows.*` code and WPF XAML against the
   Gtk4.Wpf reimplementation and produces a GTK 4 desktop app.

No source edits. The `[STAThread] Main` is generated from `App.xaml` by the markup compiler.

## Packages

Published under the `Gtk4.` prefix. The GTK backend binds **GtkSharp 4 (GTK 4.22)**; where the native GTK 4
runtime comes from on each OS is under [Native GTK 4 runtime](#native-gtk-4-runtime).

| Package id | TFM | Role |
| --- | --- | --- |
| `Gtk4.Wpf` | netstandard2.0;net8.0;net10.0 | **The drop-in.** One `PackageReference` converts and runs a WPF app. Pulls in the three below + the converter. |
| `Gtk4.WindowsBase` | netstandard2.0 | `DependencyObject`/`DependencyProperty` + routed-event property system (`namespace System.Windows`). |
| `Gtk4.PresentationFramework` | netstandard2.0;net8.0;net10.0 (+ net8.0-windows, net10.0-windows when built on Windows) | `UIElement`→`Window`/controls, binding engine, themes — rendered on GtkSharp 4 (`namespace System.Windows`). |
| `Gtk4.MarkupCompiler` | netstandard2.0 | Build-time MSBuild task: generates `InitializeComponent` from the untouched WPF (or WinUI) XAML. |
| `Gtk4.WinUI` | netstandard2.0;net8.0;net10.0 | **The WinUI drop-in** (see [WinUI on GTK 4](#winui-on-gtk-4)). |
| `Gtk4.Wpf.Testing`, `Gtk4.WinUI.Testing` | net10.0 | UI test drivers for WPF and WinUI apps (see [Tests](#tests)). |

`Gtk4.PresentationFramework` references `Gtk4.WindowsBase`; the layer depends on **no**
external WPF or `Microsoft.WindowsDesktop` SDK.

## WinUI on GTK 4

`Gtk4.WinUI` runs an **unmodified WinUI 3** app on the same GTK 4 engine, on Windows, Linux and macOS: add one
`PackageReference` to `Gtk4.WinUI`, build, and build again (the first build rewrites the project, as for `Gtk4.Wpf`).
Each WinUI element owns an internal WPF peer from `Gtk4.PresentationFramework`, so layout, input and rendering are
shared. Projects: `Gtk4.WinUI`, `Gtk4.WinUI.Foundation`, `Gtk4.WinUI.Xaml`, `Gtk4.WinUI.Testing`, the template app
`Gtk4.WinUISample`, and the WinUI front end inside `Gtk4.MarkupCompiler`. Read next:

- [`Gtk4.WinUI/README.md`](Gtk4.WinUI/README.md): how to use the package (Linux and macOS need
  `-p:EnableWindowsTargeting=true` on the first build).
- [`docs/plans/winui3-on-gtk4.md`](docs/plans/winui3-on-gtk4.md): the plan and its progress log.
- [`docs/winui/support-matrix.md`](docs/winui/support-matrix.md) and
  [`docs/winui/unsupported-apis.md`](docs/winui/unsupported-apis.md): what is implemented, what is not.
- [`docs/winui/fidelity.md`](docs/winui/fidelity.md): the layer measured against real WinUI 3.

## Build

Plain `dotnet` / MSBuild. `global.json` pins .NET SDK **10.0.100** (`rollForward: latestFeature`).

```powershell
dotnet build Gtk4.Wpf.sln                 # whole solution (23 projects plus the WPF HelloWorld sample)
dotnet build Gtk4.Wpf.sln -c Release
```

`Gtk4.Wpf.sln` is the only solution in the tree; `Gtk4.Wpf.CrossPlatform.slnf` is its filter for Linux and macOS
(it leaves out the Windows-only HelloWorld sample). Build-wide settings live in
`Directory.Build.props` / `Environment.Build.props`: `TreatWarningsAsErrors=true` everywhere, and
`UseOSSpecificOutputPaths=true` (redirects to `bin-wsl/` / `obj-wsl/` so a Windows and a WSL build of
the same tree do not fight over `obj/`).

## Tests

Eleven suites, all **xUnit v3 on `net10.0`**, run with `dotnet test`. Counts are approximate (theory rows
included); the detail is in [`CLAUDE.md`](CLAUDE.md#tests).

| Project | Approx. tests | GTK? | Covers |
| --- | --- | --- | --- |
| `Gtk4.WindowsBase.Tests` | ~330 | no | DP / routed-event / property system |
| `Gtk4.MarkupCompiler.Tests` | ~880 | no | XAML → code generation |
| `Gtk4.Wpf.ProjectConverter.Tests` | ~160 | no | csproj rewrite and the MSBuild targets |
| `Gtk4.PresentationFramework.Tests` | ~7,000 | **yes** | controls, binding, themes on **real GTK 4 widgets** |
| `Gtk4.Wpf.Testing.Tests` | ~110 | yes | the WPF UI test driver, `Gtk4.WpfSample` and WPF-Samples compiled in process |
| `Gtk4.Wpf.Conformance.Tests` | 3 | no | the WPF public API against the real reference assemblies ([`docs/wpf-conformance.md`](docs/wpf-conformance.md)) |
| `Gtk4.Integration.Tests` | few | yes | end-to-end: convert + build + run the embedded WPF sample and the WinUI template (window detection is Windows-only) |
| `Gtk4.WinUI.Foundation.Tests` | ~125 | no | the WinUI surface against the real Windows App SDK 2.7.0 metadata |
| `Gtk4.WinUI.Tests` | ~860 | **yes** | WinUI controls, binding, templates on real GTK 4 widgets; the pixel ratchet |
| `Gtk4.WinUI.MarkupCompiler.Tests` | ~150 | no | the WinUI XAML front end |
| `Gtk4.WinUI.Testing.Tests` | ~36 | yes | the WinUI UI test driver and automation peers |

```powershell
dotnet test Gtk4.Wpf.sln
```

`PresentationFramework.Tests` drives real GTK 4 windows. On **Windows** it initialises GTK on an STA
thread (the GDK Win32 backend requires it) and needs no display. On **Linux** it needs an X server:

```bash
xvfb-run -a --server-args="-screen 0 1280x1024x24" env GDK_BACKEND=x11 \
  dotnet test Gtk4.PresentationFramework.Tests
```

On **macOS** GTK's Quartz backend requires thread 0, so the test assembly is executed directly. CI is
`.github/workflows/build-and-test.yml` (Windows, Linux, macOS; the macOS job does not gate); per-OS logic lives in
`scripts/ci/test-windows.ps1`, `test-linux.sh` and `test-macos.sh`.

## Native GTK 4 runtime

The managed binding comes with the `GtkSharp4` package; the native GTK 4 libraries come per OS:

- **Windows:** nothing to do. The `GtkSharp4` build targets download the gvsbuild GTK 4.22 runtime into
  `%LOCALAPPDATA%\Gtk\4.22.4` on the first build (`SkipGtkInstall=true` opts out).
- **Linux:** install the distribution's GTK 4 (`sudo apt install libgtk-4-1`; CI uses Ubuntu 24.04's 4.14) and run
  with a display (X11/Wayland, or Xvfb headless).
- **macOS:** `brew install gtk4`; GTK renders through the Quartz backend.

The porting articles ([WPF](docs/article-wpf-to-gtk4-forms.md), [WinUI 3](docs/article-winui-to-gtk4.md)) give the
per-OS run instructions; the WinUI one also tabulates what CI verifies on each OS.

## GtkSharp4

The GTK 4 binding is a hard fork of GtkSharp (on Windows its build targets fetch the native runtime, see above). The
version is
floated `4.22.4.*` via `$(GtkSharp4Version)` in `Directory.Build.props`. For hermetic/offline restore
the wrapper `nupkg`s are vendored under `build/gtksharp4-packages/` (feed `GtkSharp4Vendored` in
`nuget.config`); refresh them with `build/update-gtksharp4-packages.ps1`.

## Getting started

See [`docs/article-wpf-to-gtk4-forms.md`](docs/article-wpf-to-gtk4-forms.md) for a full
WPF-to-Gtk4.Wpf walkthrough, [`docs/article-winui-to-gtk4.md`](docs/article-winui-to-gtk4.md) for the WinUI 3
walkthrough (package reference: [`Gtk4.WinUI/README.md`](Gtk4.WinUI/README.md)), and
the `Gtk4.WpfSample` project for a runnable, **unmodified-WPF** app that compiles through the layer:

```csharp
// App.xaml.cs — nothing GTK-specific; the [STAThread] Main is generated from App.xaml.
namespace WpfSample
{
    public partial class App : System.Windows.Application
    {
    }
}
```

## Coding style

.NET Foundation style with the project's exceptions (`.editorconfig` is authoritative):

- **Hard tabs**, not spaces, in `.cs` files.
- **Never write `private`** — it is the C# default.
- Lines up to ~120 characters; Allman braces; `var` only when the type is apparent.
- Fields camelCase, private/internal fields prefixed `_`; constants PascalCase.

## Contributing

- [Documentation index](docs/ReadMe.md)
- [Code of Conduct](.github/CODE_OF_CONDUCT.md)
- Bugs: [GitHub Issues](https://github.com/pieroviano/Gtk4.Wpf/issues)
