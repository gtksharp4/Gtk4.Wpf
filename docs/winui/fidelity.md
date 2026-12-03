# WinUI fidelity: the layer against real WinUI 3

Measured by `Gtk4.WinUI.Tests/ReferencePixelTests.cs` against the captures in `docs/winui/reference/controls`
(real WinUI 3, Windows App SDK 2.7.0). Each page of `docs/winui/reference/app` is built by the same C# file in the
real app and in the layer (`ReferencePages.cs`), 400x300 at 96 DPI, on a flat page background, Light and Dark
(`RequestedTheme` on the root), accent colour pinned to the Windows default blue in both.

* **Pixels**: the page in the layer is compared with the capture channel by channel; a pixel counts as different when
  any channel differs by more than 6. Of 120,000 pixels per page. The column is the baseline the test holds each
  case to (the `Baseline` table in `ReferencePixelTests.cs`), plus 40 px of run-to-run text anti-aliasing jitter: a
  case may get better, never worse. Text is the bulk of every number: real WinUI draws Segoe UI Variable with its own
  anti-aliasing, the layer rasterises through GTK, so no page reaches 0 yet.
* **Bounds**: the largest difference in x, y, width or height, in pixels, between the UI Automation bounds of each
  control in the real app and the control's allocation in the layer. 0 or 1 is a match.

Reproduce: `WINUI_FIDELITY_REPORT=<file> dotnet test Gtk4.WinUI.Tests --filter "DisplayName~pixels"` writes one
line per case; `WINUI_FIDELITY_DUMP=<dir>` also saves what the layer rendered (and skips the Segoe UI Variable gate);
a failing case writes `pixel-diffs/<page>-<theme>-diff.png` (reference | layer | diff) under the test output.

| Control | Theme | Diff pixels | Worst delta | Bounds delta (px) |
|---|---|---|---|---|
| Button (normal, disabled) | Light | 673 | 154 | 1 |
| Button | Dark | 581 | 149 | 1 |
| ToggleButton (4 states) | Light | 6289 | 251 | 1 |
| ToggleButton | Dark | 1570 | 206 | 1 |
| CheckBox (5 states) | Light | 3434 | 255 | 2 |
| CheckBox | Dark | 4256 | 255 | 2 |
| RadioButton (4 states) | Light | 1761 | 120 | 0 |
| RadioButton | Dark | 2105 | 189 | 0 |
| TextBox (4 states) | Light | 3667 | 224 | 0 |
| TextBox | Dark | 3063 | 210 | 0 |
| ComboBox (closed, 3 states) | Light | 10758 | 225 | 26 |
| ComboBox | Dark | 19127 | 223 | 26 |
| Slider | Light | 3273 | 250 | 2 |
| Slider | Dark | 3341 | 223 | 2 |
| ToggleSwitch (4 states) | Light | 6288 | 250 | 42 |
| ToggleSwitch | Dark | 6787 | 244 | 42 |
| ProgressBar | Light | 4750 | 243 | 3 |
| ProgressBar | Dark | 4752 | 223 | 3 |
| ListView (selected item) | Light | 10527 | 243 | 0 |
| ListView | Dark | 10572 | 223 | 0 |
| NavigationView (Left, open) | Light | 16720 | 243 | 0 |
| NavigationView | Dark | 75338 | 252 | 0 |
| InfoBar (4 severities) | Light | 24523 | 245 | 6 |
| InfoBar | Dark | 21997 | 252 | 6 |

## What the measurements found

Fixed with this harness (each is a real difference found by comparing against the capture):

* **Default font size never reached the WPF peer.** Controls, text blocks and content presenters have a default
  `FontSize` of 14, equal to the dependency property default, so no change callback pushed it and the peer kept WPF's
  12. All stock text rendered 14/12 too small ("Button" 36 px wide instead of 43, a button 60x29 instead of 66x32).
  Fixed by giving the WPF window peer `FontSize` 14, so WPF inheritance supplies the default and an explicit
  `FontSize` on a control still flows down to its text. Largest single drop:
  Button 1119 to 581 px, geometry of Button, CheckBox, RadioButton and ListView now within 2 px.
* **TextBox had no minimum height**: 21 px against the real 32 (`TextControlThemeMinHeight`), now a default-style
  setter (`InputDefaultStyles`), so a user style or `ClearValue` behaves as in WinUI. TextBox Dark went from
  27,454 to 3,082 differing pixels.
* **ToggleSwitch stretched** across its parent (360 px wide); the real default style aligns it left, as the layer's
  default style now does. Width delta 288
  to 42 px.

Open, ordered by what they cost:

1. **Visual states are not painted in the default (Light) theme** when the state is entered while the control is built:
   a `ToggleButton { IsChecked = true }` or a disabled `ToggleButton` inside `Grid > StackPanel` renders in its Normal
   colours although `VisualState` and the template part's `Background` hold the Checked/Disabled values. The WPF peer
   of the template's `Chrome` border keeps the Normal brush. In Dark the states paint, because the theme refresh
   re-resolves the current states. This is why ToggleButton Light (6289) is four times ToggleButton Dark (1570); the
   Light numbers of CheckBox, RadioButton and ToggleSwitch probably carry it too. Repro: put a checked ToggleButton in a
   `StackPanel` in a `Grid` as window content under the default theme and capture the window. Found, not fixed (the
   cause is in the overlay/peer path, outside this lane).
2. **NavigationView** pane: the layer shows one stacked item with a placeholder icon where the real control lists
   Home, Documents, Settings with Segoe Fluent Icons glyphs and a selection indicator; Dark is far worse (75k px).
3. **ToggleSwitch** is not a Fluent control yet (no knob/track template: real has an outlined track and a dark knob
   on the left when off).
4. **ComboBox** is 43 px tall in the layer, 40 in real; its focus-margin UIA bounds (208 wide at x=16) are not
   comparable and show as 26. **InfoBar**: 48 px against 50. **Slider** 34 against 32. **ProgressBar** 4 against 3.
5. **Text**: Segoe UI Variable Text at 14 px is within a pixel in size but every glyph differs in anti-aliasing; no page
   can reach 0 differing pixels until text is compared with a text-aware tolerance (measured, not yet decided).

## Not captured

* **ContentDialog**: it lives in the popup layer, which `RenderTargetBitmap` does not include, and the window capture
  (`PrintWindow`) is blank while the Windows session is locked (see `docs/winui/reference/README.md`). Needs the window
  route on an unlocked session.
* **Pointer-over and pressed states**: UI Automation has no way to hover or press; they need real input, which the
  capture tool never sends. The Disabled and Checked/Selected states are captured, as are Light and Dark.
* **Indeterminate ProgressBar and animated states**: not deterministic.
* **CheckBox/RadioButton glyphs**: the captures were taken with `RenderTargetBitmap`; the real CheckBox shows a white
  dash in the Unchecked and Checked boxes there. That could be a `RenderTargetBitmap` artefact of the check glyph;
  confirm with a window capture once the session is unlocked before trusting the CheckBox numbers.
