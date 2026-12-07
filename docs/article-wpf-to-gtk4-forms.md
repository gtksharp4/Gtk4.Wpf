# Running a Windows WPF App on Gtk4.Wpf — One Codebase, Three Desktops

## What this gets you

A classic WPF application runs on Windows only. **Gtk4.Wpf** reimplements WPF in its real
`System.Windows.*` namespaces on top of **GTK 4**, so the *same* XAML and C# run unchanged on
**Windows, Linux and macOS** from one project.

Unlike a port to another UI framework, there is almost nothing to translate. The project plumbing — the
target framework, the package references and the application entry point — is done for you by a single
package, **`Gtk4.Wpf`**. Your `Window`s, XAML, bindings, styles, view models and `App : Application` stay as
they are. This article is the step-by-step, and what to check when something does not carry over.

| | WPF | Gtk4.Wpf |
| --- | --- | --- |
| Platforms | Windows only | Windows, Linux, macOS |
| Widget toolkit | Win32 / DirectX | GTK 4 (via GtkSharp 4) |
| XAML namespace | `.../winfx/2006/xaml/presentation` | the same |
| Top-level UI | `Window` | `Window` |
| Property system | `DependencyProperty` | `DependencyProperty` |
| Data context | `DataContext` | `DataContext` |
| Control set | full WPF | the WPF control set, on GTK widgets (see "What does not port automatically") |

## Prerequisites

### 1. .NET SDK

```
.NET SDK 10.0.100 or later
```

Pin it in `global.json` if you want reproducibility (`rollForward: latestFeature`).

### 2. Native GTK 4 runtime

Gtk4.Wpf binds **GtkSharp 4 (GTK 4.22)**. The managed binding comes with the package; the native GTK 4
libraries come per OS:

| OS | Native GTK 4 | What you do |
| --- | --- | --- |
| Windows | gvsbuild GTK 4.22, downloaded by the `GtkSharp4` build targets into `%LOCALAPPDATA%\Gtk\4.22.4` on the first build | nothing (`SkipGtkInstall=true` opts out if you provide GTK yourself) |
| Linux | the distribution's GTK 4 | install it, e.g. `sudo apt install libgtk-4-1` (Ubuntu 24.04 ships 4.14, which CI uses); a display server is needed (X11/Wayland, or `xvfb-run` headless) |
| macOS | Homebrew's GTK 4 | `brew install gtk4`; GTK renders through the Quartz backend |

## Set up the project — add one package

Add a single `PackageReference` to **`Gtk4.Wpf`** in your existing WPF project:

```xml
<ItemGroup>
  <PackageReference Include="Gtk4.Wpf" Version="..." />
</ItemGroup>
```

The package pulls in `Gtk4.WindowsBase`, `Gtk4.PresentationFramework` and `Gtk4.MarkupCompiler`, and at
build time:

- **Rewrites the `.csproj`** — removes `UseWPF` / `UseWindowsForms`, collapses `net*-windows` to a single
  OS-neutral `net10.0`, and leaves `OutputType` as it is (a WPF app keeps its `WinExe`). A legacy
  (non-SDK-style) project is refused and left untouched: convert it to an SDK-style project first.
- **Compiles your markup** — the markup compiler generates `InitializeComponent` and the `x:Name` fields
  from your untouched XAML, and the `[STAThread] Main` from `App.xaml`. You write no bootstrap.
- **Copies `<Resource>` files** to the output directory, keeping their relative paths, because the layer
  loads them from the application directory rather than from the assembly.

Because an MSBuild target cannot retarget the build already running, the conversion is **one-time**: the
**first** build rewrites the project and stops with a message asking you to build again, and the **second**
build is the clean one. The rewrite is idempotent. `SkipGtkFormsConvert=true` opts out of the rewrite and
`SkipGtkFormsCopyResources=true` opts out of the resource copy.

To convert without a first build (or on a project `dotnet build` cannot evaluate), use the .NET tool instead: `dotnet tool run gtk4-convert App.csproj` (package `Gtk4.ProjectConverter`, same rewrite, same exit codes).

If your app is a WinUI 3 app instead, use `Gtk4.WinUI`; see the WinUI counterpart of this article,
[`article-winui-to-gtk4.md`](article-winui-to-gtk4.md).

## What you change in the code

Nothing is required. The unmodified sample `Gtk4.WpfSample` in this repository is the proof:

```csharp
// App.xaml.cs — nothing GTK-specific; the [STAThread] Main is generated from App.xaml.
namespace WpfSample
{
    public partial class App : System.Windows.Application
    {
    }
}
```

`Window`, `UserControl`, `Page`, `Grid`/`StackPanel`/`DockPanel`/`WrapPanel`, `TextBox`, `ComboBox`,
`ListView`/`DataGrid`, `DependencyProperty`, `{Binding}`, `{StaticResource}`/`{DynamicResource}`,
`Style`/`Trigger`/`ControlTemplate`, `ICommand` and `INotifyPropertyChanged` all keep their WPF names and
behaviour. Your view models, commands and converters compile as they are.

## Assets

`Resource` and `Content` build actions keep working, and relative `Source="images/a.png"` URIs resolve
against the output directory, so keep the files at the same relative path in the project.

## Building and running on each OS

The build is plain `dotnet`, and the **same** output runs on all three OSes.

```powershell
dotnet build MyApp.csproj
dotnet run   --project MyApp.csproj
```

### Windows

- The first build downloads the GTK 4 runtime (see Prerequisites).
- No `DISPLAY`, no X server — the Win32 GDK backend is used directly.

### Linux

```bash
dotnet run --project MyApp.csproj
```

- Needs a display server (X11 or Wayland). Force X11 with `GDK_BACKEND=x11` if a renderer misbehaves.
- **Headless/CI** needs a virtual framebuffer, and the screen must be large enough for your windows (the
  640×480 default clamps an 800×600 window):

  ```bash
  xvfb-run -a --server-args="-screen 0 1280x1024x24" \
    env GDK_BACKEND=x11 dotnet run --project MyApp.csproj
  ```


### macOS

```bash
dotnet run --project MyApp.csproj
```

- Install GTK 4 with `brew install gtk4`. If the libraries are not found at startup, point the loader at
  Homebrew's lib folder (`DYLD_FALLBACK_LIBRARY_PATH="$(brew --prefix)/lib"`), as the CI script does.
- GTK renders through the Quartz GDK backend; no XQuartz required for GTK 4.
- On Apple Silicon, make sure the GTK 4 arch matches the .NET runtime arch (both arm64, or both x64 under
  Rosetta) or the native load fails.

## Threading

GTK is not thread-safe, and WPF's rule is the same: **everything that touches a control must run on the UI
thread**. From a background thread, marshal back exactly as in WPF:

```csharp
Application.Current.Dispatcher.Invoke(() => statusText.Text = "done");
```

## What does not port automatically

The layer reimplements the WPF surface; it is not complete. The measured difference from the real WPF
reference assemblies is in [`wpf-conformance.md`](wpf-conformance.md) (real types the layer does not
implement are the `T-` rows: for example `System.Windows.Ink`, `System.Windows.Interop` and
`System.IO.Packaging`). Rendering is done by GTK widgets, so pixel-exact custom drawing and WPF-only
subsystems need checking per app. [`samples-coverage.md`](samples-coverage.md) shows how the official
WPF-Samples fare: which build and run unmodified, and what the remaining failures are.

A pragmatic order of work: build the project, run it, and fix what the build reports (a missing type or
member names the gap); then walk the windows one at a time so layout problems surface early rather than all
at once. Other tools in the repository help: `Gtk4.Wpf.Testing` drives a WPF app in process for UI tests.

## Summary

1. Add one `PackageReference` to **`Gtk4.Wpf`** — it turns the project into a cross-platform GTK
   executable (build twice the first time; the conversion is one-time and idempotent).
2. Keep your code, XAML, bindings, styles and view models as they are.
3. Run the **same** build on Windows, Linux and macOS — GTK 4 is downloaded on Windows and installed from the
   distribution or Homebrew elsewhere (Linux also needs a display: X11/Wayland or `xvfb-run`).

The reward is the WPF codebase you already have, no longer tied to Windows.

---

*Part of the Gtk4.Wpf repository. See also the [documentation index](ReadMe.md), the plan
[`plans/gtk-forms-wpf-on-gtk-1to1.md`](plans/gtk-forms-wpf-on-gtk-1to1.md), and the `Gtk4.WpfSample`
project for a complete runnable example.*
