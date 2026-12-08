# Documentation index

The repository front page is [`../ReadMe.md`](../ReadMe.md). This is the index of every maintained document.

## Start here

- [`Repository ReadMe.md`](Main.md): what the project is, the packages, build and test commands.
- [`article-wpf-to-gtk4-forms.md`](article-wpf-to-gtk4-forms.md): walkthrough of running an existing WPF app on GTK 4 with `Gtk4.Wpf`.
- [`article-winui-to-gtk4.md`](article-winui-to-gtk4.md): walkthrough of running an existing WinUI 3 app on GTK 4 with `Gtk4.WinUI`.
- [`article-uwp-to-gtk4.md`](article-uwp-to-gtk4.md): walkthrough of running an existing UWP app on GTK 4 with `Gtk4.Uwp` (SDK-style and classic projects, WinUI 2, app model, platform coverage).

## WPF layer

- Package readmes (packed into each NuGet package): [`Gtk4.Wpf`](../Gtk4.Wpf/ReadMe.md),
  [`Gtk4.WindowsBase`](../Gtk4.WindowsBase/ReadMe.md), [`Gtk4.PresentationFramework`](../Gtk4.PresentationFramework/ReadMe.md),
  [`Gtk4.MarkupCompiler`](../Gtk4.MarkupCompiler/ReadMe.md), [`Gtk4.Wpf.Testing`](../Gtk4.Wpf.Testing/ReadMe.md).
- [`plans/gtk-forms-wpf-on-gtk-1to1.md`](plans/gtk-forms-wpf-on-gtk-1to1.md): the plan for running unmodified WPF on the GTK engine.
- [`wpf-conformance.md`](wpf-conformance.md): the generated comparison of the public API with the real WPF reference assemblies
  (the accepted differences are in [`wpf-known-differences.txt`](wpf-known-differences.txt)).
- [`wpf-webbrowser.md`](wpf-webbrowser.md): the WPF `WebBrowser` on the WebView2, WebKitGTK and WKWebView engines, with its deviations from WPF.
- [`samples-coverage.md`](samples-coverage.md): the measured coverage of the official WPF-Samples (per-project data in
  [`samples-coverage.json`](samples-coverage.json)).

## WinUI layer

- [`../Gtk4.WinUI/ReadMe.md`](../Gtk4.WinUI/ReadMe.md): using the `Gtk4.WinUI` package.
- [`../Gtk4.WinUI.Testing/ReadMe.md`](../Gtk4.WinUI.Testing/ReadMe.md): the WinUI UI test driver.
- Readmes of the layer's packages: [`Gtk4.WinUI.Foundation`](../Gtk4.WinUI.Foundation/ReadMe.md),
  [`Gtk4.WinUI.Xaml`](../Gtk4.WinUI.Xaml/ReadMe.md).
- [`plans/winui3-on-gtk4.md`](plans/winui3-on-gtk4.md): the plan and its living progress log.
- [`winui/phase0.md`](winui/phase0.md): phase 0 results (SDK, corpus, API census, Windows reference).
- [`winui/census.md`](winui/census.md): the generated API usage census that ranks what to implement.
- [`winui/support-matrix.md`](winui/support-matrix.md): the generated matrix of implemented, partial and unsupported types.
- [`winui/unsupported-apis.md`](winui/unsupported-apis.md): the WinRT APIs the layer does not implement, with reasons.
- [`winui/fidelity.md`](winui/fidelity.md): the layer measured against real WinUI 3 (pixel ratchet).
- [`winui/samples-coverage.md`](winui/samples-coverage.md): the WinUI corpus converted, built and run.
- [`winui/webview2.md`](winui/webview2.md): `WebView2` on GTK, its engine per OS (Edge WebView2, WebKitGTK, WKWebView) and their deviations.
- [`winui/mapcontrol.md`](winui/mapcontrol.md): `MapControl` on GTK, the Azure Maps web control inside a WebView2, and what is mapped.
- [`winui/reference/README.md`](winui/reference/README.md): the reference screenshots of real WinUI apps.
- [`../tools/WinUICensus/README.md`](../tools/WinUICensus/README.md): the census tool.
- [`../tools/WinUIReferenceCapture/README.md`](../tools/WinUIReferenceCapture/README.md): the reference capture tool.

## UWP layer

- [`plans/uwp-on-gtk4.md`](plans/uwp-on-gtk4.md): the plan for running unmodified UWP (`Windows.UI.Xaml`) apps, sharing the WinUI sources, with its living progress log.
- [`../Gtk4.Uwp/ReadMe.md`](../Gtk4.Uwp/ReadMe.md): the `Gtk4.Uwp` drop-in package.
- [`uwp/phase0.md`](uwp/phase0.md): pinned versions, corpus, census method and the WinUI 2 findings.
- [`uwp/census.md`](uwp/census.md) and [`uwp/census.json`](uwp/census.json): the API usage census of the UWP corpus (ranked types and members).
- [`uwp/winui2-keep-list.txt`](uwp/winui2-keep-list.txt): the WinUI 2 types the layer keeps under their `Microsoft.UI.Xaml.*` names, all 231 public types of the Microsoft.UI.Xaml 2.8.7 winmd (a test fails when the list goes stale); the census tool writes it, the corpus use is ranked in [`uwp/census.md`](uwp/census.md).
- [`uwp/winui2.md`](uwp/winui2.md): WinUI 2 (muxc) on the UWP layer, with its generated [support matrix](uwp/winui2-support-matrix.md).
- [`uwp/winui2-gallery.txt`](uwp/winui2-gallery.txt): the recorded run of the WinUI 2 Gallery pages (compile, load, lay out); the test fails on a regression.
- [`Gtk4.Wpf.ProjectConverter/ReadMe.md`](../Gtk4.Wpf.ProjectConverter/ReadMe.md): the `gtk4-convert` .NET tool (`Gtk4.ProjectConverter`), the way to convert a classic UWP project or any project on Linux and macOS.
- [`uwp/support-matrix.md`](uwp/support-matrix.md): generated, per type implemented / partial / unsupported against the real UWP metadata.
- [`uwp/known-differences.txt`](uwp/known-differences.txt): the accepted differences between `Gtk4.Uwp.Xaml` and the real projection.
- [`uwp/unsupported-apis.md`](uwp/unsupported-apis.md): what is not implemented, the `GTK4UWP001` scan and the census gate list.
- [`uwp/markup-compiler.md`](uwp/markup-compiler.md): `Gtk4Framework=Uwp` (XAML root, conditional XAML contract table, `x:DeferLoadStrategy`/`x:Load`, GF004).
- [`uwp/app-model.md`](uwp/app-model.md): views and threading, CoreWindow input, CoreDispatcher, CoreApplication, lifecycle and activation.
- [`uwp/shell.md`](uwp/shell.md): `ApplicationView`, title bars, `SystemNavigationManager`, `UISettings`, `DisplayInformation` and the manifest identity.
- [`uwp/controls.md`](uwp/controls.md): `MediaElement`, `WebView`, the reveal and acrylic brushes, and where the UWP shape differs from WinUI 3.
- [`../Gtk4.Uwp.Testing/ReadMe.md`](../Gtk4.Uwp.Testing/ReadMe.md): the UWP UI test driver (compiled from the WinUI driver through the name mapping).
- [`uwp/samples-coverage.json`](uwp/samples-coverage.json): the machine-readable form of the corpus measurement.
- [`uwp/samples-coverage.md`](uwp/samples-coverage.md): generated by `scripts/uwp/measure-corpus.*`, per corpus project convert / build / headless run and the missing symbols.
- [`uwp/fidelity.md`](uwp/fidelity.md): why reference captures and the UWP pixel ratchet stay deferred, and what they need.
