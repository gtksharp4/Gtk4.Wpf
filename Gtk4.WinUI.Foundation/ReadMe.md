# Gtk4.WinUI.Foundation

The framework-free part of [Gtk4.WinUI](https://www.nuget.org/packages/Gtk4.WinUI), the layer that runs an
unmodified WinUI 3 app (Windows App SDK 2.7.0) on GTK 4: `Windows.Foundation`, `Windows.Storage`,
`Windows.UI`, `Microsoft.UI`, the dispatcher queue, number formatters, app lifecycle, notifications and the other
types that need no UI framework. It targets `netstandard2.0` and no GTK, WPF or Windows type appears in its public
signatures.

The public surface is a subset of the real Windows App SDK 2.7.0 projection, checked against its metadata.

Apps do not reference this package directly: add `Gtk4.WinUI`. What is implemented:
[support matrix](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/winui/support-matrix.md) and [unsupported APIs](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/winui/unsupported-apis.md).
