# Gtk4.PresentationFramework

The WPF framework of [Gtk4.Wpf](https://www.nuget.org/packages/Gtk4.Wpf), rendered on GTK 4: `UIElement`,
`FrameworkElement`, layout, `Window`, the control set, the binding engine, styles, `ControlTemplate`s and themes,
in their real `System.Windows.*` namespaces. Each WPF control is backed by a GTK 4 widget, so WPF code and XAML
run unchanged on Windows, Linux and macOS.

Apps do not reference this package directly: add `Gtk4.Wpf`, which converts the project and brings in this
package, `Gtk4.WindowsBase` and the markup compiler. The native GTK 4 runtime comes with the `GtkSharp4` package
on Windows; on Linux install `libgtk-4-1`, on macOS `brew install gtk4`.

Differences from WPF: [WPF conformance](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/wpf-conformance.md) and
[WebBrowser](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/wpf-webbrowser.md). Documentation index: [docs/ReadMe.md](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/ReadMe.md).
