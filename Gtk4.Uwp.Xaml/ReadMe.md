# Gtk4.Uwp.Xaml

UWP (`Windows.UI.Xaml.*`, `Windows.UI.Core`) on the GTK 4 engine of `Gtk4.Wpf`. The element, control and binding code is
the shared `Gtk4.WinUI.Xaml` source, rewritten at build time with `build/uwp/namespace-map.txt` (see
`docs/plans/uwp-on-gtk4.md`); the UWP app model (`Window.Current`, `CoreDispatcher`, `Application.Suspending`) is in `Uwp/`.

How the mapping handles a difference between the two frameworks, in order of preference:

- `*.WinUI.cs` / `*.Uwp.cs` partials of the shared file for a member or interface list that exists in one framework only.
- `build/uwp/hidden-members.txt`: a member the real UWP type does not have is declared `internal` in the mapped source
  (an interface member is dropped); a `seal` line seals a class the real UWP projection seals.
- `build/uwp/namespace-map.txt` (generated): a `type` entry whose UWP namespace differs from the mapped one moves the
  declaration there (the rewriter emits it as `*.relocN.cs`); a dropped constructor leaves an internal placeholder.
- `#if GTK4_UWP` only for a line or two.
