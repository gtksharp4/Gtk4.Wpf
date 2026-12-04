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

Captures and their provenance: [reference/README.md](reference/README.md). Reproduce: `WINUI_FIDELITY_REPORT=<file> dotnet test Gtk4.WinUI.Tests --filter "DisplayName~pixels"` writes one
line per case; `WINUI_FIDELITY_DUMP=<dir>` also saves what the layer rendered (and skips the Segoe UI Variable gate);
a failing case writes `pixel-diffs/<page>-<theme>-diff.png` (reference | layer | diff) under the test output.

| Control | Theme | Diff pixels | Before (wave 1) | Worst delta | Bounds delta (px) | Bounds before |
|---|---|---|---|---|---|---|
| Button (normal, disabled) | Light | 305 | 673 | 52 | 1 | 1 |
| Button | Dark | 199 | 581 | 88 | 1 | 1 |
| ToggleButton (4 states) | Light | 827 | 6289 | 244 | 1 | 1 |
| ToggleButton | Dark | 722 | 1570 | 206 | 1 | 1 |
| CheckBox (5 states) | Light | 1297 | 3434 | 255 | 0 | 2 |
| CheckBox | Dark | 1288 | 4256 | 255 | 0 | 2 |
| RadioButton (4 states) | Light | 1120 | 1761 | 84 | 0 | 0 |
| RadioButton | Dark | 1060 | 2105 | 129 | 0 | 0 |
| TextBox (4 states) | Light | 3130 | 3667 | 224 | 0 | 0 |
| TextBox | Dark | 2626 | 3063 | 210 | 0 | 0 |
| ComboBox (closed, 3 states) | Light | 1584 | 10758 | 224 | 8 | 26 |
| ComboBox | Dark | 1573 | 19127 | 210 | 8 | 26 |
| Slider | Light | 3273 | 3273 | 250 | 2 | 2 |
| Slider | Dark | 3341 | 3341 | 223 | 2 | 2 |
| ToggleSwitch (4 states) | Light | 744 | 6288 | 217 | 1 | 42 |
| ToggleSwitch | Dark | 721 | 6787 | 223 | 1 | 42 |
| ProgressBar | Light | 9 | 4750 | 27 | 0 | 3 |
| ProgressBar | Dark | 10 | 4752 | 24 | 0 | 3 |
| ListView (selected item) | Light | 999 | 10527 | 217 | 0 | 0 |
| ListView | Dark | 1001 | 10572 | 223 | 0 | 0 |
| NavigationView (Left, open) | Light | 1726 | 16720 | 217 | 0 | 0 |
| NavigationView | Dark | 1795 | 75338 | 223 | 0 | 0 |
| InfoBar (4 severities) | Light | 2618 | 24523 | 255 | 0 | 6 |
| InfoBar | Dark | 2516 | 21997 | 228 | 0 | 6 |

## What the measurements found

Wave 1 (the harness) fixed the default font size (14 px never reached the peer), the TextBox minimum height and the
ToggleSwitch stretch. Fidelity round 1 (maturity wave 2) fixed these, each proven by its ratchet going down:

* **A visual state entered during construction was not painted in Light.** `DependencyObject.SetValue` pushed the new
  local value to the peer even when a visual state or storyboard held the property, so the template's own `Background`
  binding repainted the Normal brush over Checked/Disabled. Dark hid it (the theme refresh re-pushed every effective
  value). Now the effective value is pushed. ToggleButton Light 6289 to 1658; CheckBox, RadioButton and ComboBox Dark
  improved too.
* **Text under a RequestedTheme panel was black in Dark.** A Panel or Border peer never put `TextElement.Foreground` on
  its GTK widget (only controls did), so a `TextBlock` under a Dark `Grid` kept the GTK black. Panel and Border now emit
  the explicit text colour and `FrameworkElement.ApplyInheritedForeground` refreshes it.
* **Text was ClearType, WinUI's is greyscale.** The captures have no colour fringes; the WPF peers emulate ClearType.
  The WinUI layer switches the whole process to the existing greyscale path (`WpfTextRaster.GreyscaleText`, module
  initialiser in `Gtk4.WinUI.Xaml/Internal/GreyscaleText.cs`). Button 581 to 199.
* **A bare Border drew the GTK theme's frame.** A WinUI Border has no border until it has a thickness; `PaddedBorder`
  now declares `border-width: 0` when none is set.
* **A templated control's root did not fill it.** The peer also padded and aligned the template root with the control's
  `Padding` and content alignment (ListViewItem root 172x19 in a 200x40 item; ComboBox the same; the NavigationView
  composite 109 px of 300). A templated control leaves both to the template. ListView 10.3k to 3.2k, ComboBox 18.8k to
  3.7k.
* **NavigationView**: empty header/custom/footer presenters no longer reserve a text line, the content beside a left
  pane is a layer-fill card with the 1 px stroke and rounded top-left corner, the icon box is 48 wide (text at x=48),
  items start 4 px below the top. Dark 75338 to 1795.
* **ToggleSwitch** is a real Fluent template now (`OuterBorder`, `SwitchKnobBounds`, `SwitchKnob`, `SwitchKnobOn/Off`,
  content presenters, header, the generated `CommonStates`/`ToggleStates`/`ContentStates`); a tap toggles it. 6288 to
  744, bounds 42 to 1.
* **ProgressBar** is a real Fluent template (1 px track, 3 px rounded indicator, a sweeping indeterminate segment) on a
  WPF peer whose GTK bar is replaced by the template host. 4750 to 9, bounds 3 to 0.
* **InfoBar**: 50 high (the 48 minimum sits inside the border), drawn severity icon disc with glyph, drawn close X on a
  transparent 38x32 button, 12/14 px text gaps. 24523 to 2618, bounds 6 to 0.
* **CheckBox**: the GTK check button hosting the template kept a 1 px margin around its empty indicator (set by the WPF
  glyph alignment), which moved the template 2 px right. 3434 to 1297, bounds 2 to 0.
* **ComboBox** 32 high (was 31), normal border `ControlElevationBorderBrush` (was the strong stroke), drawn chevron.
* **ListViewItem** rows are inset (4,2,4,2) like the real selection pill, indicator on its left edge.
* **TextBox** default style carries the real padding (10,5,6,6), a 1 px border and the corner radius.

Text rasterisation (priority 5): after the greyscale switch the text residual is glyph shape and position, not the
coverage curve. A sweep of the greyscale correction (gamma 1.4 to 2.2, contrast 0.2 to 1.2, 11 settings over the Button,
ToggleButton, CheckBox and RadioButton pages in both themes) moved the summed difference by at most 5 per cent (best
gamma 1.7, contrast 0.8: 6493 against 6818 for the WPF-calibrated 1.6/0.5), inside run-to-run noise for single cases, so
the WPF calibration is kept and no text-aware tolerance was added. What is left of the text is Pango/GTK hinting and
sub-pixel placement against DirectWrite.

Open, ordered by what they cost:

1. **Icons that need Segoe Fluent Icons** (NavigationView Home/Documents/Settings, any `SymbolIcon`/`FontIcon`): Pango's
   Win32 font map does not offer the symbol font, so the glyph is a hex box. The WPF layer already reads the outline
   from the font file for the caption glyphs (`TrueTypeOutline`); doing the same for `IconElement` is the next step and
   is most of the NavigationView residual (1.7k).
2. **TextBox** (3.1k / 2.6k): still the GTK entry. The default style now carries the real padding, border and corner
   radius (above); the remainder was not re-diagnosed after that change (the entry's own text offset and the focus
   bottom stroke were the earlier causes). A TextBox template may still be needed.
3. **Slider** (3.3k, bounds 2): still the GTK scale (thumb, track and 34 px height differ); a template needs the thumb
   drag and keyboard handling the scale does natively.
4. **ComboBox bounds 8**: the real UIA bounds are 208x40 at x=16 (they include the 4 px focus margin of the
   `HighlightBackground`), the visible box is 200x32 as in the layer; not comparable, left as measured.
5. **RadioButton / ToggleButton / Button** (about 1k, 800, 300): text and 1 px corner antialiasing, plus the radio
   glyph's ring; the focus ring appears in a case when another application steals the desktop during the run.
6. **Pointer-over and pressed** are still not captured or compared.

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

See also: [reference/README.md](reference/README.md) (the captures), [phase0.md](phase0.md) (the capture method), the plan
[winui3-on-gtk4.md](../plans/winui3-on-gtk4.md) and the [documentation index](../ReadMe.md).
