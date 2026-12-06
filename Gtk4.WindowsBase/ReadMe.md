# Gtk4.WindowsBase

The property engine of [Gtk4.Wpf](https://www.nuget.org/packages/Gtk4.Wpf), the WPF-on-GTK 4 compatibility layer:
`DependencyObject` and `DependencyProperty` (value precedence, coercion, change callbacks), the routed event
system and `Dispatcher`, in their real `System.Windows` namespaces. It has no GTK dependency and targets
`netstandard2.0`.

Apps do not reference this package directly: add `Gtk4.Wpf`, which brings it in together with
`Gtk4.PresentationFramework` and the markup compiler.

How the public surface compares with WPF's `WindowsBase`: [WPF conformance](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/wpf-conformance.md).
Documentation index: [docs/ReadMe.md](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/ReadMe.md).
