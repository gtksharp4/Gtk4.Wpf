# WinUI 2 on Gtk4.Uwp (phase 4)

`Gtk4.Uwp.WinUI2` provides the `Microsoft.UI.Xaml.*` controls of the WinUI 2 library (`Microsoft.UI.Xaml` 2.8.7, "muxc")
for UWP apps, so `xmlns:muxc="using:Microsoft.UI.Xaml.Controls"` and `using Microsoft.UI.Xaml.Controls;` work unchanged.
The `Gtk4.Uwp` package references it; a `Microsoft.UI.Xaml` `PackageReference` is removed by the converter (no package is needed).

## How it is built

- No second copy of the code: the project compiles, from the sources of `Gtk4.WinUI.Xaml`, only the declarations of the
  types in [winui2-keep-list.txt](winui2-keep-list.txt) (the public types of the 2.8.7 winmd). `MapSourcesTask` runs in
  "keep" mode (`KeepListFile`): the kept types keep their `Microsoft.UI.Xaml.*` names, and their bases and every other
  name are mapped to the `Windows.UI.Xaml.*` types of `Gtk4.Uwp.Xaml` by the wave-1 map. Everything else of a file is what
  `Gtk4.Uwp.Xaml` compiles, so no type is defined twice (checked by `WinUI2ConformanceTests`).
- Internal helpers the kept types need are declared next to them (`build/uwp/winui2-extra-types.txt` and the non-public types of the
  files that declare a kept type); helpers in `Microsoft.UI.Xaml` itself move to `Microsoft.UI.Xaml.WinUI2Support`.
- `GTK4_UWP_WINUI2` (with `GTK4_UWP`) is defined: `#if !GTK4_UWP || GTK4_UWP_WINUI2` re-enables code that WinUI 2 also has;
  members only WinUI 3 has stay under `#if GTK4_UWP` or in [winui2-hidden-members.txt](../../build/uwp/winui2-hidden-members.txt).
- Types the 2.8.7 library has that the layer does not provide, and why, are in the support matrix.

## Verification

- `Gtk4.Uwp.Conformance.Tests/WinUI2ConformanceTests`: surface, sealedness and the exact public type set against the 2.8.7
  projection (read with `MetadataLoadContext`, never compiled against); accepted differences would go in `docs/uwp/winui2-known-differences.txt` (none at the moment, the file does not exist).
- [winui2-support-matrix.md](winui2-support-matrix.md): generated (`GTK4_UPDATE_UWP_SUPPORT_MATRIX=1 dotnet test Gtk4.Uwp.Conformance.Tests`).
- `Gtk4.Uwp.Tests/WinUI2Tests`: a page with `NavigationView`, `TabView`, `InfoBar`, `NumberBox` and `XamlControlsResources` renders on GTK.
