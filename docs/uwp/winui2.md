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

## Maturity (wave 3)

- `XamlControlsResources.UseCompactResources` writes compact values (smaller vertical padding of the button family,
  `CheckBoxHeight` 24) into the dictionary; `Version` (`StylesVersion.WinUI_2dot5`) and `ControlsResourcesVersion.Version1`
  write the pre-2.6 `ControlCornerRadius` 2 / `OverlayCornerRadius` 4 (Version2: 4 and 8). An app key of the same name is never replaced or removed. Both are the layer's own approximations: the real compact and
  pre-2.6 resource sets are not reproduced, only the controls the layer styles read these keys, and a control resolves them
  when its style is applied, so the dictionary has to be merged before the content that uses it is created.
- `BackdropMaterial.ApplyToRootOrPageBackground` sets the control's `Background` to the opaque `SolidBackgroundFillColorBase`
  of the active theme (re-applied on a theme change) when the control has no background of its own. There is no translucent
  window material on GTK, so Mica is never shown.
- The keep mode of the rewriter has unit tests (`Gtk4.Uwp.Conformance.Tests/KeepModeRewriterTests`).
- Application lookups that find nothing now also fall back to the built-in control resources (`ButtonBackground`,
  `ControlCornerRadius`, ...), and the system colours (`SystemColorWindowColor`, ...) exist in every theme.

## WinUI 2 Gallery (Xaml-Controls-Gallery, branch winui2)

`Gtk4.Uwp.Tests/Samples/WinUI2GalleryTests` compiles each of the 99 `ControlPages` unmodified (XAML through the markup compiler
in UWP mode, then Roslyn) and shows it in a real window. The result of a run is committed as
[winui2-gallery.txt](winui2-gallery.txt) (`ok`, or the first compile or load error); the test fails when a page that was ok
no longer is and when a page became ok without being recorded (`GTK4_UPDATE_WINUI2_GALLERY=1` rewrites the file).

Harness stand-ins (the gallery files they replace are not used): `AppUIBasics.ControlExample` and
`ControlExampleSubstitution` (the real control needs ColorCode.UWP, `Windows.Media.AppRecording` and
`CoreApplicationView.TitleBar`; the stand-in keeps the public properties and the content property and shows header, example,
output and options), `NavigationRootPage`, `PageHeader`, `ItemPage` and `DeviceFamilyTrigger` (the real ones need the whole
shell, `TextBlock.GetAlphaMask` and `Windows.System.Profile.AnalyticsInfo`), and the `App` class (the gallery's `App.xaml`
itself is compiled, with the converters, `ItemTemplates`, `ItemsPageBase`, the data source and three sample pages). The
pages compile in a second pass against the first one, because the front end only sees `[ContentProperty]` of types that are
in a referenced assembly.

Status of the last run: 53 of 99 pages compile, load and are laid out. The others, by cause:

| Cause | Pages |
|---|---|
| Missing UWP surface: `VirtualKey` letters and `VirtualKeyModifiers.Control`, `FontStyle.Italic`, `AutomationHeadingLevel` values, `Vector2.ToSize`, `double.IsNaN` overload clash, `IAnimationObject` | AppBarButton, CommandBar, MenuBar, MenuFlyout, TabView, XamlUICommand, RichTextBlock, Sound, TextBlock, TextBox, AutomationProperties, RadialGradientBrush, ProgressRing, XamlCompInterop |
| Controls the layer does not have: `InkCanvas`, `InkToolbar`, `ValidationError`, `WebView2` | InkCanvas, InkToolbar, InputValidation, WebView2 |
| Front end: `{Binding}` on an attached-property element, content property of a WinUI 2 type (`AnimatedVisualPlayer`, `ItemsRepeater`, `ScrollViewer` under `muxc:`) | Breadcrumb bar, ProgressBar, AnimatedVisualPlayer, ItemsRepeater, ScrollViewer2 |
| Gallery files the harness does not compile (the shell, other samples, `Helper`, `Common`) | AppBar, CalendarView, CompactSizing, ConnectedAnimation, GridView, ListView, NavigationView, PageTransition, PullToRefresh, RichEditBox, ComboBox (CS0165 unassigned local in the sample code-behind, cause not analysed) |
| Styles and resources the layer lacks: `AccentButtonStyle`, `BodyRichTextBlockStyle`, `ButtonRevealStyle` and the reveal brushes, acrylic in-app brushes | Acrylic, Button, EasingFunction, RevealFocus, Reveal, SwipeControl, SplitButton, ToggleSplitButton, TreeView |
| Load or layout failures not yet analysed | ColorPicker, ContentDialogExample, ListBox, SemanticZoom, SplitView |

The per-page status is [winui2-gallery.txt](winui2-gallery.txt). The `ControlPages` whose examples use `Expander` or
`TeachingTip` (every page wraps its examples in `ControlExample`) are covered here through the stand-in; compiling the real
`ControlExample` is the corpus lane's work.
