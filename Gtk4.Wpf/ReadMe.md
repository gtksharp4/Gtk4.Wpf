# Gtk4.Wpf

Add one `PackageReference` to an unmodified WPF app to run it on GTK 4, on Windows, Linux and macOS. Your
`Window`s, XAML, bindings, styles and `App : Application` stay as they are: the WPF types are reimplemented in
their real `System.Windows.*` namespaces.

1. Add `<PackageReference Include="Gtk4.Wpf" Version="..." />` and build.
2. The first build rewrites the `.csproj` (removes `UseWPF`/`UseWindowsForms`, retargets `net*-windows` to
   `net10.0`, keeps `OutputType`) and stops with "re-run the build". Build again. The rewrite is one-time and
   idempotent.

The package also:

- compiles the untouched WPF XAML at build time (`InitializeComponent`, and the `[STAThread] Main` from
  `App.xaml`);
- copies the project's `<Resource>` files to the output (`SkipGtkFormsCopyResources=true` opts out);
- refuses a legacy (non-SDK-style) project: the converter exits with code 20 and leaves the project untouched.

To run the rewrite by hand, or on a project the first build cannot evaluate, use the `gtk4-convert` .NET tool (package `Gtk4.ProjectConverter`): `dotnet tool run gtk4-convert --framework Wpf App.csproj` (same exit codes).

`SkipGtkFormsConvert=true` skips the csproj rewrite. GTK 4 is downloaded on the first build on Windows; on Linux
install the distribution's GTK 4 (`libgtk-4-1`), on macOS `brew install gtk4`.

Walkthrough: [Running a Windows WPF app on Gtk4.Wpf](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/article-wpf-to-gtk4-forms.md).
API differences from WPF: [WPF conformance](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/wpf-conformance.md). Documentation index:
[docs/ReadMe.md](https://github.com/gtksharp4/Gtk4.Wpf/blob/main/docs/ReadMe.md).
