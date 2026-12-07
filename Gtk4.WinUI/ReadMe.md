# Gtk4.WinUI

Add one `PackageReference` to an unmodified WinUI 3 app to run it on GTK 4.

1. Add `<PackageReference Include="Gtk4.WinUI" Version="..." />` and build.
2. The first build rewrites the `.csproj` (TFM to `net10.0`, Windows App SDK properties and packages removed) and
   stops with "re-run the build". Build again.

Linux and macOS: the project still targets `net*-windows` during that first build, so pass
`-p:EnableWindowsTargeting=true` (otherwise restore fails with NETSDK1100 before the converter can run):

    dotnet build -p:EnableWindowsTargeting=true

The package cannot supply this itself, because it is an evaluation-time property needed before any package target runs.

The converted app runs on Windows, Linux and macOS. GTK 4 is downloaded on the first build on Windows; on Linux
install the distribution's GTK 4 (`libgtk-4-1`), on macOS `brew install gtk4`. What CI verifies on each OS, and the
behaviour that differs between them, is in the
[platform coverage](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/article-winui-to-gtk4.md#platform-coverage) section of the walkthrough.

The package also:

- defaults `Gtk4Framework=WinUI` (the XAML namespace URI is shared with WPF, so the markup compiler is told which
  framework the XAML is);
- refuses a legacy (non-SDK-style) project: the converter exits with code 20 and leaves the project untouched; The `gtk4-convert` .NET tool (package `Gtk4.ProjectConverter`, `dotnet tool run gtk4-convert --framework WinUI App.csproj`) runs the same rewrite by hand, with the same exit codes.
- copies the project's `<Content>` items and its `.resw` files to the output (opt out with
  `SkipGtkFormsCopyContent=true` and `SkipGtk4WinUICopyResw=true`);
- declares the empty `System.Runtime.InteropServices.WindowsRuntime` namespace so the templates' unused using compiles
  (`SkipGtk4WinUINamespaceShims=true` opts out);
- reports references to known-unsupported WinRT namespaces as `GTK4WINUI001` before the compiler fails
  (`Gtk4WinUIUnsupportedApiSeverity` = `warning` (default), `error` or `none`; `SkipGtk4WinUIUnsupportedApiCheck=true`
  skips it). `SkipGtkFormsConvert=true` skips the csproj rewrite.

Walkthrough: [docs/article-winui-to-gtk4.md](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/article-winui-to-gtk4.md).

See also: [unsupported APIs](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/winui/unsupported-apis.md), [support matrix](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/winui/support-matrix.md),
[corpus coverage](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/winui/samples-coverage.md), the plan [winui3-on-gtk4.md](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/plans/winui3-on-gtk4.md) and
the [documentation index](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/ReadMe.md).
