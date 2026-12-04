# Gtk4.WinUI

Add one `PackageReference` to an unmodified WinUI 3 app to run it on GTK 4.

1. Add `<PackageReference Include="Gtk4.WinUI" Version="..." />` and build.
2. The first build rewrites the `.csproj` (TFM to `net10.0`, Windows App SDK properties and packages removed) and
   stops with "re-run the build". Build again.

Linux and macOS: the project still targets `net*-windows` during that first build, so pass
`-p:EnableWindowsTargeting=true` (otherwise restore fails with NETSDK1100 before the converter can run):

    dotnet build -p:EnableWindowsTargeting=true

The package cannot supply this itself, because it is an evaluation-time property needed before any package target runs.

The package also:

- defaults `Gtk4Framework=WinUI` (the XAML namespace URI is shared with WPF, so the markup compiler is told which
  framework the XAML is);
- refuses a legacy (non-SDK-style) project: the converter exits with code 20 and leaves the project untouched;
- copies the project's `<Content>` items and its `.resw` files to the output (opt out with
  `SkipGtkFormsCopyContent=true` and `SkipGtk4WinUICopyResw=true`);
- declares the empty `System.Runtime.InteropServices.WindowsRuntime` namespace so the templates' unused using compiles
  (`SkipGtk4WinUINamespaceShims=true` opts out);
- reports references to known-unsupported WinRT namespaces as `GTK4WINUI001` before the compiler fails
  (`Gtk4WinUIUnsupportedApiSeverity` = `warning` (default), `error` or `none`; `SkipGtk4WinUIUnsupportedApiCheck=true`
  skips it). `SkipGtkFormsConvert=true` skips the csproj rewrite.

See also: [unsupported APIs](../docs/winui/unsupported-apis.md), [support matrix](../docs/winui/support-matrix.md),
[corpus coverage](../docs/winui/samples-coverage.md), the plan [winui3-on-gtk4.md](../docs/plans/winui3-on-gtk4.md) and
the [documentation index](../docs/ReadMe.md).
