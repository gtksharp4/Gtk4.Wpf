# UWP shell integration

How the view-level shell APIs of a UWP app map onto the one GTK toplevel of `Window`. Behaviour that differs from
Windows is listed here, not hidden.

| API | Behaviour |
|---|---|
| `ApplicationView` | One per window. `Title` becomes the window title (the manifest display name while it is empty). `TryEnterFullScreenMode`/`ExitFullScreenMode` ask GTK for full screen; `SetPreferredMinSize` sets the minimum size; `TryResizeView` sets the size; `VisibleBounds` is the window bounds and `VisibleBoundsChanged` follows size changes; `Consolidated` is raised when the window closes. `PreferredLaunchViewSize` and `PreferredLaunchWindowingMode` (`PreferredLaunchViewSize`, `FullScreen`, `Maximized`) are read when a window is first activated; `CompactOverlay` opens a normal window. Not provided: view modes, overlays, `GetApplicationViewIdForWindow` (needs `ICoreWindow`). |
| `ApplicationViewTitleBar` | Background and foreground (active and inactive) and the caption button backgrounds colour the GTK header bar. A caption button's foreground is a fixed glyph image and is only stored. No effect while the view extends into the title bar. |
| `CoreApplicationViewTitleBar` | `ExtendViewIntoTitleBar` removes the native decoration and draws minimise, maximise and close over the top right corner (flat, no Fluent hover colours); `Window.SetTitleBar` names the drag region; `Height`, `SystemOverlayRightInset` (3 x 46), `SystemOverlayLeftInset` (the back button width while it is shown in the extended bar) and `LayoutMetricsChanged` follow it. `IsVisible` is false in full screen. It is reached through `Window.CoreTitleBar` internally; `CoreApplicationView.TitleBar` belongs to the CoreApplication work. |
| `SystemNavigationManager` | `AppViewBackButtonVisibility` shows a back button at the start of the header bar (greyed for `Disabled`); a click raises `BackRequested`. While the view extends into the title bar the header bar is gone and the same button is drawn at the left edge of the extended view. No hardware back button, no Alt+Left. |
| `UISettings` | Background and foreground follow the application theme; accent colours are the Windows default palette; `ColorValuesChanged` is raised on an application theme change. Animations, caret blink, double-click time and text scale come from the GTK settings. Complement is the accent colour. Scroll bar, cursor and hand-preference members are not provided. |
| `DisplayInformation` | Scale from the window's GTK scale factor (whole factors only), DPI is 96 times it, screen size and orientation from the first GDK monitor (no primary monitor in GTK 4). `DpiChanged` follows the window's scale. No rotation. |
| `Package.Current` | Identity, display names, description and logo come from `Package.appxmanifest` next to the executable (copied by the `Gtk4.Uwp` package; `SkipGtk4UwpCopyManifest=true` opts out). Values that are `ms-resource:` references or `$...$` placeholders are ignored. Without a manifest the identity is derived from the entry assembly as before. |
| Window icon | The manifest's `Square44x44Logo` (best scaled variant). The splash screen and its colour are ignored. |

Verified on Windows with real GTK widgets; `TryResizeView` growing a window works (the GTK size request is put back to the
preferred minimum once the size is reached). The GTK 4 Windows backend never shrinks a mapped window for a smaller default
size or size request, so `TryResizeView` to a smaller size also resizes the HWND with `SetWindowPos` (no activation, no move; the
scale is read from the window's own rectangle); the target is clamped to the preferred minimum size. Verified on Windows by
`ShellTests.TryResizeView_shrinks_a_shown_window`. Linux and macOS have no such call: the GTK default size and request are
set as before and the window manager decides (not run there). The WPF and WinUI windows keep their behaviour: only the UWP
`ApplicationView` uses the native call.
