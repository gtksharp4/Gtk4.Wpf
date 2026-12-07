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

Plan and progress: [docs/plans/uwp-on-gtk4.md](../docs/plans/uwp-on-gtk4.md). Limits of this version:
[docs/uwp/unsupported-apis.md](../docs/uwp/unsupported-apis.md) and [docs/uwp/support-matrix.md](../docs/uwp/support-matrix.md).
