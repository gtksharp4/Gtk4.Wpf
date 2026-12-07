# Gtk4.Uwp.WinUI2

The WinUI 2 library (`Microsoft.UI.Xaml` 2.8, the `muxc` controls) for UWP apps on the GTK 4 engine of `Gtk4.Wpf`.
Its types keep their `Microsoft.UI.Xaml.*` names and derive from the `Windows.UI.Xaml` types of `Gtk4.Uwp.Xaml`.

- Source: the shared `Gtk4.WinUI.Xaml` sources, not a copy. The build rewrites them with `build/uwp/namespace-map.txt`
  and compiles only the declarations of the public types listed in `docs/uwp/winui2-keep-list.txt` (generated from the
  `Microsoft.UI.Xaml.winmd` of 2.8.7). Everything else of the shared sources is what `Gtk4.Uwp.Xaml` compiles.
- `build/uwp/winui2-extra-types.txt` and the internal types beside a kept type: helpers that name kept types (their
  in-box twins live in `Windows.UI.Xaml.Controls`) are compiled here too, internal, so they name the `muxc` type.
- `build/uwp/winui2-hidden-members.txt`: members of the shared types that the real WinUI 2 type does not have are
  declared `internal`.
- `#if GTK4_UWP_WINUI2` (defined here, together with `GTK4_UWP`) marks code that only this assembly compiles.
- Not provided: `WebView2` (needs the WebView2 runtime types), the WinUI 3 only members of shared types.

An app takes this assembly through `Gtk4.Uwp` (or a `Microsoft.UI.Xaml` 2.x `PackageReference`, which the converter maps).
