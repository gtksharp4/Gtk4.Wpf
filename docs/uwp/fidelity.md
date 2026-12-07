# UWP fidelity

Status: **deferred**, for the second time (phase 5 of [the plan](../plans/uwp-on-gtk4.md)). There are no reference
captures of real UWP renderings and no UWP pixel ratchet. What exists instead:

* Behaviour is measured, not pixels: `Gtk4.Uwp.Tests` compile and launch corpus pages and whole sample projects in
  process, `Gtk4.Uwp.Testing.Tests` drive an app through its automation tree, and
  [samples-coverage.md](samples-coverage.md) measures conversion, build and a headless run of the corpus projects.
* The controls share their templates, and therefore their rendering, with the WinUI layer, whose own ratchet
  ([../winui/fidelity.md](../winui/fidelity.md)) covers them. A UWP page differs from its WinUI twin in the XAML
  default styles (the UWP set, `Windows.UI.Xaml` themeresources), which have no ratchet.

## Why it stays deferred

The WinUI ratchet rests on captures of a real WinUI 3 app taken on Windows by `tools/WinUIReferenceCapture`: the app
is started, its window rendered with `PrintWindow` and its controls measured through UI Automation. A UWP app cannot be
captured the same way without disturbing the user:

1. A UWP app is a packaged, sandboxed process. It needs a signed package and a developer-mode registration, and it
   is launched through the shell (activation), which gives its window the foreground. There is no `NoActivate` switch
   to put in front of the real runtime, so the capture steals focus. This workflow never does that.
2. `PrintWindow` does not render the XAML island of an inactive or occluded UWP window reliably. The capture needs the
   window visible on a desktop, which again takes the screen.
3. The reference pages (`docs/winui/reference/app/ReferencePages.cs`) are WinUI 3 code. UWP needs the same pages
   written against `Windows.UI.Xaml` (a mechanical mapping through the namespace map is possible), and the default
   style licence question of the plan (risk 5) is unchanged.

## What would be needed

* A Windows machine (or VM) the capture may use exclusively: a UWP reference app project (`ReferencePages.cs` mapped to
  `Windows.UI.Xaml`), developer mode, a certificate, and a capture script that activates the app, renders each page
  and exits, plus the UI Automation bounds. Captures go to `docs/uwp/reference/`, with their provenance.
* `ReferencePixelTests` for UWP, a copy of the WinUI test over the mapped pages with its own baseline table, gated on the
  UWP fonts the way the WinUI one is gated on Segoe UI Variable.
* A decision on the default styles: the layer's UWP controls take the Fluent templates of the WinUI layer, while real
  UWP draws its own (earlier) design. Either the pixel ratchet measures that difference and accepts it, or the
  UWP default styles are written, which the licence question blocks.

Until then, the visible behaviour is checked by the tests above. `docs/uwp/known-differences.txt` lists the API
differences and [unsupported-apis.md](unsupported-apis.md) what is not implemented.
