# Gtk4.WinUI.Xaml

`Microsoft.UI.Xaml.*` on GTK 4 for [Gtk4.WinUI](https://www.nuget.org/packages/Gtk4.WinUI): controls, `Window`,
`Application`, binding, templates, navigation, composition, `AppWindow`, pickers and `WebView2`. Each element
is built on the engine of `Gtk4.PresentationFramework`, so layout, input and GTK rendering are shared with the WPF
layer, while the public surface stays a subset of the real Windows App SDK 2.7.0 projection (checked against its
metadata).

Apps do not reference this package directly: add `Gtk4.WinUI`, which converts the project and brings it in.
What is implemented: [support matrix](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/winui/support-matrix.md),
[unsupported APIs](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/winui/unsupported-apis.md) and the
[walkthrough](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/article-winui-to-gtk4.md).
