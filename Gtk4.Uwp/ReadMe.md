# Gtk4.Uwp

Add one `PackageReference` to an existing UWP app to run it on GTK 4 (Windows, Linux, macOS) without editing its C#,
its XAML or its `Windows.UI.Xaml.*` usings. The package is a meta-package, like `Gtk4.WinUI`: it ships no code of its
own.

- **Runtime:** `Gtk4.Uwp.Xaml` (`Windows.UI.Xaml*`, `Windows.UI.Core`, `Window.Current`, `CoreDispatcher`,
  `Application.Suspending`), the shared `Gtk4.WinUI.Foundation` (`Windows.Foundation`, `Windows.Storage`, ...) and the
  GTK 4 engine of `Gtk4.Wpf`. It never references `Gtk4.WinUI.Xaml`: an app takes the WinUI layer or the UWP layer, not
  both (`PackageIndependenceTests`).
- **Build:** `Gtk4.Uwp.props` sets `Gtk4Framework=Uwp`; `Gtk4.Uwp.targets` runs the project converter in Uwp mode before the
  first build (exit code 10 = project rewritten, build again), copies `Content` and `.resw` files to the output, and
  reports references to unsupported WinRT namespaces as `GTK4UWP001` (see
  [docs/uwp/unsupported-apis.md](../docs/uwp/unsupported-apis.md)).
- **Converter:** a classic (non-SDK) UWP project becomes an SDK-style `net10.0` project; an SDK-style UWP project
  collapses its target framework. What cannot be carried over is reported as `GTK4UWP101` to `GTK4UWP106`.

Walkthrough: [docs/article-uwp-to-gtk4.md](../docs/article-uwp-to-gtk4.md).

Plan and progress: [docs/plans/uwp-on-gtk4.md](../docs/plans/uwp-on-gtk4.md). Limits of this version:
[docs/uwp/unsupported-apis.md](../docs/uwp/unsupported-apis.md) and [docs/uwp/support-matrix.md](../docs/uwp/support-matrix.md).

## Project shapes

| Shape | First build | Notes |
|---|---|---|
| SDK-style UWP (`UseUwp`, `net9.0-windows10.0.x`) | `dotnet build`: the package converts the project and stops with the re-run message | Linux and macOS need `-p:EnableWindowsTargeting=true` on this first build |
| Classic UWP (non-SDK, `TargetPlatformIdentifier=UAP`) | `dotnet tool run gtk4-convert --framework Uwp App.csproj` (the `Gtk4.ProjectConverter` .NET tool, any OS, no Visual Studio), then `dotnet build` | Or Visual Studio's `MSBuild.exe -restore` (`dotnet build` cannot evaluate the project: it imports the Windows XAML targets of Visual Studio): the package converts on that first build |

Either way the second build is a plain `dotnet build` of a `net10.0` project. A classic project's restore of the UWP
packages is slow and its paths are long (keep the project folder and the package cache path short).

## In this repository

- `Gtk4.UwpSample`: the classic Blank App (App, MainPage, assets, manifest, resources) with a greeting in `MainPage`,
  compiled through the layer (its project is the converter's output for the classic Blank App project). `UwpConversionBuildAndRunTests` (Gtk4.Integration.Tests) takes the same sources, adds
  this package to the converter fixtures' two project files (classic and .NET 9 style), converts, builds and runs
  them with `GTK4_WINUI_SMOKE=1`; `scripts/uwp/hello-gate-linux.sh` does the .NET 9 style one in a Linux container.

## The `gtk4-convert` tool

The converter is also a .NET tool, `Gtk4.ProjectConverter` (command `gtk4-convert`), so a project of any shape converts on
any operating system without Visual Studio:

```
dotnet new tool-manifest
dotnet tool install Gtk4.ProjectConverter
dotnet tool run gtk4-convert --framework Uwp App.csproj    # exit code 10: rewritten
dotnet build                                                # a plain build of the net10.0 project
```

`--framework` is `Wpf` (default), `WinUI` or `Uwp`; the exit codes are those of the build step (`0` already converted,
`10` converted, `20` refused, `1` bad arguments). `scripts/uwp/hello-gate-linux.sh` converts the classic Blank App with
the tool in a Linux container.
