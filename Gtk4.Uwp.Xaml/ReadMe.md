# Gtk4.Uwp.Xaml

UWP (`Windows.UI.Xaml.*`, `Windows.UI.Core`) on the GTK 4 engine of `Gtk4.Wpf`. The element, control and binding code is
the shared `Gtk4.WinUI.Xaml` source, rewritten at build time with `build/uwp/namespace-map.txt` (see
`docs/plans/uwp-on-gtk4.md`); the UWP app model (`Window.Current`, `CoreDispatcher`, `Application.Suspending`) is in `Uwp/`.
