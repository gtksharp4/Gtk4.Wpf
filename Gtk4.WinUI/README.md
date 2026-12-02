# Gtk4.WinUI

Add one `PackageReference` to an unmodified WinUI 3 app to run it on GTK 4.

1. Add `<PackageReference Include="Gtk4.WinUI" Version="..." />` and build.
2. The first build rewrites the `.csproj` (TFM to `net10.0`, Windows App SDK properties and packages removed) and
   stops with "re-run the build". Build again.

Linux and macOS: the project still targets `net*-windows` during that first build, so pass
`-p:EnableWindowsTargeting=true` (otherwise restore fails with NETSDK1100 before the converter can run):

    dotnet build -p:EnableWindowsTargeting=true

The package cannot supply this itself, because it is an evaluation-time property needed before any package target runs.
