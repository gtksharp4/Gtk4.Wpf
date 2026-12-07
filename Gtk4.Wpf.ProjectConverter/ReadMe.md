# Gtk4.ProjectConverter

The project converter of the Gtk4 compatibility layers as a .NET tool, for the cases where the package's own build
step cannot run: a **classic (non-SDK) UWP project**, which `dotnet build` cannot evaluate (it imports Visual Studio's
Windows XAML targets), and any project on Linux or macOS.

```
dotnet new tool-manifest            # once, in the solution folder
dotnet tool install Gtk4.ProjectConverter
dotnet tool run gtk4-convert --framework Uwp App.csproj
```

`--framework` is `Wpf` (the default), `WinUI` or `Uwp`. It rewrites the project file in place, exactly as the build
step of `Gtk4.Wpf`, `Gtk4.WinUI` and `Gtk4.Uwp` does: SDK-style `net10.0`, the framework opt-ins, MSIX and the
unsupported packages removed. Add the `Gtk4.*` package reference afterwards (or before) and build with plain
`dotnet build`.

Exit codes: `0` already converted, `10` converted (build again), `20` refused (a legacy project the converter cannot
carry over; the file is not modified, the reason is printed), `1` bad arguments. The Uwp mode prints its findings as
MSBuild-format warnings (`GTK4UWP101` to `GTK4UWP106`).
