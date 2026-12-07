# Gtk4.MarkupCompiler

The build-time XAML compiler of [Gtk4.Wpf](https://www.nuget.org/packages/Gtk4.Wpf) and
[Gtk4.WinUI](https://www.nuget.org/packages/Gtk4.WinUI). An MSBuild task, free of System.Xaml, that reads the
untouched WPF or WinUI XAML of a project and generates its `InitializeComponent` and `x:Name` partial classes,
and for `App.xaml` the `[STAThread] Main`.

The XAML namespace URI is the same for WPF and WinUI, so the build says which framework the XAML is:
`Gtk4Framework` = `WPF` (the default), `WinUI` (set by the `Gtk4.WinUI` package) or `Uwp` (an option set of the WinUI front end,
see [`docs/uwp/markup-compiler.md`](../docs/uwp/markup-compiler.md)).

Apps do not reference this package directly: `Gtk4.Wpf` and `Gtk4.WinUI` bring it in. Documentation index:
[docs/ReadMe.md](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/ReadMe.md).
