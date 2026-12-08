# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Repository

A **WPF-on-GTK 4 compatibility layer**: it runs an **unmodified WPF** application — its
`System.Windows.*` code and WPF XAML — on a GTK 4 engine, with no namespace or XAML changes, across
**Windows, Linux and macOS**. The WPF types are reimplemented in their real `System.Windows.*`
namespaces so consumer code binds against them unchanged; only the project file is rewritten (strip
`UseWPF`, retarget to `net10.0`) by a one-time, idempotent converter.

A second layer, **WinUI 3 on GTK 4** (`Gtk4.WinUI*`), does the same for an unmodified WinUI 3 app
(`Microsoft.UI.Xaml.*`, the Windows App SDK 2.7.0 surface) and uses the WPF layer as its rendering engine
(see "WinUI layer" below).

Documentation index: [`docs/ReadMe.md`](docs/ReadMe.md).

Lineage: this started as a fork of `xamarin/Xamarin.Forms` (the GTK leg) and once also carried the
full Xamarin.Forms→GTK 4 port. That port has been **removed** — the repository is now the WPF-on-GTK layer
and the WinUI-on-GTK layer built on it. Branch/history notes for the earlier prune live under [`docs/plans/`](docs/plans/).

**Solution:** `Gtk4.Wpf.sln` is the only solution in the tree, with the product and test projects of the three layers (the last test project being
`Gtk4.Wpf.Conformance.Tests`) plus the
WPF-Samples `HelloWorld`; every test project is in the solution (see
Tests). Project/package names use the `Gtk4.*` prefix; the reimplemented WPF types keep their
`System.Windows.*` namespaces (that identity is the whole point — it is what lets WPF code compile
unchanged).

## Projects

| Project | Assembly | TFM | Role |
|---|---|---|---|
| `Gtk4.WindowsBase` | `Gtk4.WindowsBase` (`namespace System.Windows`) | netstandard2.0 | The `DependencyObject`/`DependencyProperty` property system + routed events. No GTK dependency. |
| `Gtk4.PresentationFramework` | `Gtk4.PresentationFramework` (`namespace System.Windows`) | netstandard2.0;net8.0;net10.0 | `UIElement`→`Window`/controls, the binding engine, the control set, themes — rendered on GtkSharp 4. |
| `Gtk4.MarkupCompiler` | `Gtk4.MarkupCompiler` | netstandard2.0 | Build-time MSBuild task: generates `InitializeComponent` from the untouched WPF XAML, System.Xaml-free. `[assembly: XmlnsDefinition]` makes the WPF xmlns resolve to our types. |
| `Gtk4.Wpf.ProjectConverter` | `Gtk4.Wpf.ProjectConverter` | net10.0 (Exe) | Pure, idempotent, minimal-diff csproj rewrite: strip `UseWPF`/`UseWindowsForms`, collapse `net*-windows`→`net10.0` (OutputType left as-is). |
| `Gtk4.Wpf` | package `Gtk4.Wpf` | netstandard2.0;net8.0;net10.0 | The one-package drop-in. References the four above; its `build/`+`buildTransitive/` props+targets run the converter; it packs the converter DLL into `tools/`. |
| `Gtk4.WpfSample` | app (Exe) | net10.0 | An **unmodified WPF** app (`App : System.Windows.Application`, WPF XAML) compiled through the layer as the end-to-end proof. Its `[STAThread] Main` is generated from `App.xaml` by the MarkupCompiler. |
| `Gtk4.Wpf.Testing` | package `Gtk4.Wpf.Testing` | net10.0 | UI test driver (xUnit v3): `WpfAppHost` runs an app in the test process on the GTK thread, `By` locators, waits that pump the loop, semantic actions over UI Automation, routed `Input`, GTK-snapshot screenshots and failure evidence. References PresentationFramework only; tests live in `Gtk4.Wpf.Testing.Tests`. |

`Gtk4.PresentationFramework` references `Gtk4.WindowsBase`; everything else references
only within this set. The WinUI projects (`Gtk4.WinUI*`) are described under "WinUI layer"; `Gtk4.WinUI.Xaml`
additionally references `Gtk4.PresentationFramework`. Product assemblies take no dependency on any external WPF or
Windows App SDK; the conformance suites download the real reference packages as metadata only (`PackageDownload`,
read with `MetadataLoadContext`, never compiled against).

## Build

Plain `dotnet` / MSBuild. `global.json` pins .NET SDK **10.0.100** (`rollForward: latestFeature`).

```powershell
dotnet build Gtk4.Wpf.sln                 # whole solution
dotnet build Gtk4.Wpf.sln -c Release
```

The native GTK 4 runtime arrives with the `GtkSharp4` package (GTK 4.22, floated `4.22.4.*` via
`$(GtkSharp4Version)` in `Directory.Build.props`, restored from the `Local`/vendored feed). On
Windows the first build downloads a gvsbuild runtime into `%LOCALAPPDATA%\Gtk`; the CI scripts warm
it up serially to avoid a parallel-download race (see below).

Build-wide settings live in `Directory.Build.props` / `Environment.Build.props`:
- **`TreatWarningsAsErrors=true` for every project** — a new warning breaks the build.
- **Strong-name signing**: every `Gtk4.*` project is signed with the repo-root `sign-key.snk` (public key
  token `a5ab967c088e8330`). Each `InternalsVisibleTo` must carry `Key="$(Gtk4FormsPublicKey)"`, or the signed
  friend loses access. Projects outside the prefix (user-app stand-ins, WPF-Samples) stay unsigned.
- `UseOSSpecificOutputPaths=true` redirects output to `bin-wsl/` / `obj-wsl/`, so a Windows build
  and a WSL build of the same tree do not fight over `obj/`.
- Versions come from GitInfo + `Version.targets`.

## Tests
The suites below (the three UWP ones are described again under "UWP layer"), all **xUnit v3 on `net10.0`**, run with `dotnet test`. Counts are test cases from a run (theory rows
The suites below (the UWP ones, `Gtk4.Uwp.Tests`, `Gtk4.Uwp.Conformance.Tests` and `Gtk4.Uwp.Testing.Tests`, are under "UWP layer"), all **xUnit v3 on `net10.0`**, run with `dotnet test`. Counts are test cases from a run (theory rows
included). `tools/WinUICensus.Tests` (the census tool, not in the solution) also runs in CI:

| Project | Tests | GTK? | Covers |
|---|---|---|---|
| `Gtk4.WindowsBase.Tests` | ~330 | no | DP / routed-event / property system |
| `Gtk4.MarkupCompiler.Tests` | ~880 | no | XAML → `InitializeComponent` code generation |
| `Gtk4.Wpf.ProjectConverter.Tests` | ~270 | no GTK | csproj rewrite, plus MSBuild target tests that spawn a nested `dotnet build` (needs a working SDK on PATH) |
| `Gtk4.PresentationFramework.Tests` | ~7,600 | **yes** | controls, binding, themes — on **real GTK 4 widgets**; a full run on Windows can hit an intermittent native crash of the test host, see "Known flakes and the host crash" |
| `Gtk4.Wpf.Testing.Tests` | ~115 | **yes** | the driver itself, plus UI tests of `Gtk4.WpfSample` and 17 official WPF-Samples compiled in process (the build needs the `WPF-Samples` submodule) |
| `Gtk4.Integration.Tests` | few | yes | end-to-end: add `Gtk4.Wpf` to the embedded WPF sample, or `Gtk4.WinUI` to the `dotnet new winui` template, build (converts), run, detect the window |
| `Gtk4.WinUI.Foundation.Tests` | ~580 | no GTK | the WinUI surface against the real Windows App SDK 2.7.0 metadata (MetadataLoadContext): conformance (kinds, bases, signatures, enum values, sealedness), the purity rule (no public signature mentions WindowsBase/PresentationFramework/GtkSharp types), the census completeness gate, the generated support matrix, plus the Foundation types (storage, formatters, dispatcher queue) |
| `Gtk4.WinUI.Tests` | ~3,300 | **yes** | WinUI controls, binding, templates, navigation, dialogs on **real GTK 4 widgets**; the pixel ratchet against real WinUI captures; corpus pages compiled in process (skip without the `samples/` submodules) |
| `Gtk4.WinUI.MarkupCompiler.Tests` | ~270 | no GTK | the WinUI XAML front end: generator output, Roslyn compile against the real runtime, framework dispatch |
| `Gtk4.WinUI.Testing.Tests` | ~54 | **yes** | the WinUI UI test driver and automation peers: a catalog page, custom peers, the template app (`Gtk4.WinUISample`) |
| `Gtk4.Wpf.Conformance.Tests` | 3 | no GTK | the WPF layer's public API against the real `Microsoft.WindowsDesktop.App.Ref` assemblies; new drift fails (in the solution, and run by all three CI scripts) |
| `Gtk4.Uwp.Tests` | ~146 | **yes** | the UWP surface on real GTK 4 widgets (app model, shell, controls, services, deferred load, WinUI 2) and corpus pages, sample projects and the 99 WinUI 2 Gallery pages compiled in process (those skip without the `samples/` submodules: 17 skips) |
| `Gtk4.Uwp.Testing.Tests` | ~36 | **yes** | the UWP UI test driver over the Blank App and a catalog page, plus `ShellAppTests` over `Gtk4.UwpShellSample` (navigation, back, theme, suspend and restore) |
| `Gtk4.Uwp.Conformance.Tests` | ~68 | no GTK | `Gtk4.Uwp.Xaml` and `Gtk4.Uwp.WinUI2` against the real UWP and WinUI 2 metadata, the source rewriter and its keep mode, the census gate, the generated matrices, package independence |

```powershell
dotnet test Gtk4.Wpf.sln                              # everything
dotnet test Gtk4.WindowsBase.Tests --no-build
dotnet test Gtk4.PresentationFramework.Tests --no-build
```

The suites marked "no GTK" need no GTK runtime or display (the converter suite needs an SDK on PATH). `PresentationFramework.Tests`
drives real GTK 4 widgets. `Integration.Tests` needs the packages already packed in the repo `Packages/` feed and
the native GTK runtime; its window detection is Windows-only. Windows CI packs them and runs only
`WinUIConversionBuildAndRunTests`, `UwpConversionBuildAndRunTests` and `WpfConversionBuildAndRunTests` (the WinUI and WPF ones fail instead of skipping under
`XF_GTK_REQUIRE_NATIVE=1`; the build goes through `BuildRunner`, which scrubs the `MSBUILD*`/`VSTEST*` variables of the test
host, the cause of MSB4216 in the MarkupCompileTask host). Linux CI runs the WinUI drop-in gate
as `scripts/winui/hello-gate-linux.sh` in Docker.

### GTK renderer tests

`Gtk4.PresentationFramework.Tests` is an `Exe` with a custom `Program.cs`, and `WpfGtkFixture`
owns the single thread GTK is initialised on. GTK 4 is thread-sensitive per OS:

- **Windows** — the GDK Win32 backend calls `OleInitialize`, which needs **STA**. `WpfGtkFixture`
  runs a dedicated STA background thread; every test body runs on it. No `DISPLAY`, no Xvfb.
- **Linux** — needs an X server: `xvfb-run -a --server-args="-screen 0 1280x1024x24" dotnet test …`
  with `GDK_BACKEND=x11` (the default 640x480 would clamp the 800x600 test windows).
- **macOS** — GTK 4's Quartz backend requires **thread 0**, which `dotnet test` owns, so the
  assembly is executed directly (`dotnet exec …dll`) and `Program.RunOnThreadZero` (selected by
  `XF_GTK_MAC_RUNNER=1`) owns thread 0.

`XF_GTK_REQUIRE_NATIVE=1` turns "no display / no GTK runtime" from a harness skip into a failure, so
a broken install goes red rather than green-by-absence. Test parallelisation stays disabled.

Known intermittent: on the macOS runner GTK occasionally never allocates a newly shown window (it stays 0x0 and
inactive), so `TextGapsTests.TextBox_wrapping_without_AcceptsReturn_is_content_sized_in_a_StackPanel` times out.
It passed on re-run (run 44899539173). Treat a repeat as real.

The macOS CI job does not gate (`continue-on-error`): on the hosted runner the test process freezes for up to ~30 s at
a time, with App Nap off (measured by the `GtkPump STALL` lines, ~135 per run), so a different time-bounded test
fails each run. Read its failures against the stall lines before treating one as a regression.

### Known flakes and the host crash

- `TextScrollingTests` (for example `ScrollToEnd_right_after_AppendText_scrolls_to_the_bottom_and_ScrollToHome_back`)
  is timing-dependent: it fails in some full runs and passes alone.
- `CommandWeakRequeryTests.Disposing_Button_unsubscribes_from_CanExecuteChanged` and
  `Disposing_MenuItem_unsubscribes_from_CanExecuteChanged` depend on GC timing (a weak handler must be collected); they
  fail on a loaded machine (seen on macOS) and pass alone.
- Linux uses the distro GTK (4.14 on Ubuntu 24.04), Windows the gvsbuild 4.22. A horizontal `Gtk.FlowBox` (the
  `WrapPanel`) measured with no for-size reports one child per line on 4.14, so a `WrapPanel` row in a `ContextMenu` is
  taller and narrower there; `ContextMenuAero2GtkTests` gates those assertions with `GtkVersion.FlowBoxMeasuresOneLine`.
- Native host crash (0xC0000005, `ExecutionEngineException`) of a full `Gtk4.PresentationFramework.Tests` run, seen
  intermittently on Windows (a different test each time, with other GTK processes on the desktop). The dumps show it is
  not managed memory: the faulting thread is the GTK thread inside `g_main_context_iteration` ->
  `gsk_cairo_renderer_render` -> `gsk_outset_shadow_node_draw` -> `gsk_cairo_blur_finish_drawing` ->
  `cairo_set_source_rgba` with a NULL `cairo_t*` (4 of 5 dumps; GTK 4.22's cairo renderer dereferences the missing
  context when the A8 blur surface cannot be created), or `gdk_win32_clipdrop_transmute_contentformat` after
  `g_utf8_to_utf16: assertion 'str != NULL'` (a clipboard render). Two layer-side triggers are removed, neither can be
  proven to be the only one: (1) the suite wrote text, files, audio and images to the real desktop clipboard
  (`TextBox.Copy`, `Clipboard.Clear`, `SetFileDropList`), which a clipboard manager then renders while the next test
  runs; the test assembly now turns the native clipboard side-channel off (`GtkClipboardBackend.NativeEnabled`,
  `NativeClipboardGuard`; `XF_GTK_NATIVE_CLIPBOARD=1` restores it; it covers only the layer's backend, GTK's own text-widget copy/cut/paste actions on a selection bypass it); (2) a closed `Window` only hid its native toplevel,
  so closed windows and their surfaces piled up (about 790 per run, up to 2.9 GB working set, which makes the blur
  surface allocation fail); `Window.Close` now destroys the toplevel (`Window.Destroy.cs`) and the fixture destroys
  every window a test leaves shown. Three consecutive full runs after the change had no crash.
- Window leak accounting: `WindowLeakCheck` (assembly attribute) counts the toplevels each test leaves alive, destroys
  the shown ones and prints the per-class totals at the end of a run (also to the file named by `XF_GTK_LEAK_REPORT`,
  rewritten every 250 tests so a crash keeps it). Hidden toplevels are not destroyed: some are process-wide helpers
  (the detached-source host's `Bare` window), and destroying them hangs later tests. The remainder are tests that
  create a window and never show or close it.
- To analyse a crash: `dotnet test ... --blame-crash`, then `cdbX64 -z <dump> -c ".ecxr; kn 40"` (WinDbg from winget;
  `dotnet-dump` shows no native frames).

CI is `.github/workflows/build-and-test.yml` (Windows, Linux, macOS); per-OS logic lives in
`scripts/ci/test-{windows,linux,macos}`.

## Drop-in conversion

`Gtk4.Wpf` makes an existing WPF project run on GTK by adding one `PackageReference`:

1. NuGet auto-imports `build/Gtk4.Wpf.{props,targets}` (and `buildTransitive/` copies for
   transitive consumers).
2. The `GtkFormsConvertProject` target runs `Gtk4.Wpf.ProjectConverter` (packed under
   `tools/`) at `BeforeBuild`, rewriting the consumer `.csproj` on disk.
3. Because that build was already evaluated as a WPF project (the WindowsDesktop SDK), the converter
   **returns exit code 10 when it changed the project** and the target stops this build with an
   actionable message. The **next** build re-evaluates the converted (non-WPF) project and compiles
   against `Gtk4.Wpf`. Exit 0 = already converted → build proceeds. (`SkipGtkFormsConvert=true`
   opts out of the rewrite only; design-time/IntelliSense builds are skipped. `<Resource>` files are
   copied to the output either way; `SkipGtkFormsCopyResources=true` opts out of that.)

The csproj rewrite is a **one-time conversion** — a build target cannot retarget the build in
progress, so the first build rewrites and the second is clean. `Gtk4.Integration.Tests` proves
the whole loop end-to-end against the embedded sample.

## WinUI layer

`Gtk4.WinUI` runs an **unmodified WinUI 3** app (`Microsoft.UI.Xaml.*`, `Windows.*`, Windows App SDK 2.7.0) on the
same GTK 4 engine. The plan and its living progress log are [`docs/plans/winui3-on-gtk4.md`](docs/plans/winui3-on-gtk4.md); the API usage census
that ranks what to implement is [`docs/winui/census.md`](docs/winui/census.md).

| Project | TFM | Role |
|---|---|---|
| `Gtk4.WinUI.Foundation` | netstandard2.0 | The framework-free part of the WinUI surface (`Windows.Foundation`, `Windows.Storage`, `Windows.UI`, `Microsoft.UI`, dispatcher queue, number formatters, ...). **No GTK, WindowsBase or PresentationFramework type may appear in a public signature** (`PurityTests`). |
| `Gtk4.WinUI.Xaml` | net10.0 | `Microsoft.UI.Xaml.*` (controls, `Window`, `Application`, binding, templates, navigation, `AppWindow`, pickers). Each element owns an **internal WPF peer** from `Gtk4.PresentationFramework`, reached through `InternalsVisibleTo`, so layout, input and GTK rendering are shared with the WPF layer. |
| `Gtk4.MarkupCompiler` (`WinUI/`) | netstandard2.0 | The WinUI XAML front end (`WinUIXamlCodeGenerator`, partial files per feature). The XAML namespace URI is the same as WPF's, so the build says which framework the XAML is: `Gtk4Framework` = `WPF` or `WinUI`. A WPF-mode build whose code-behind uses `Microsoft.UI.Xaml` fails with a hint to set `Gtk4Framework=WinUI`. |
| `Gtk4.Wpf.ProjectConverter` | net10.0 | Has a WinUI mode (`--framework WinUI`): `net*-windows` to `net10.0`, drops `UseWinUI`, MSIX and Windows App SDK opt-ins and packages; sibling `UseWinUI` projects are converted with the same rules. |
| `Gtk4.WinUI` | package `Gtk4.WinUI` | The one-package drop-in: `Gtk4.WinUI.props` defaults `Gtk4Framework=WinUI`; `Gtk4.WinUI.targets` runs the converter (exit code 10 = rewritten, build again, as for `Gtk4.Wpf`) and the `GTK4WINUI001` scan of C# sources for known-unsupported WinRT namespaces ([`docs/winui/unsupported-apis.md`](docs/winui/unsupported-apis.md)). On Linux and macOS the first build needs `-p:EnableWindowsTargeting=true`. |
| `Gtk4.WinUISample` | net10.0 | The `dotnet new winui` template app, unmodified except the greeting, compiled through the layer (`Gtk4Framework=WinUI`). |
| `Gtk4.WinUI.Testing` | net10.0 | UI test driver for WinUI apps (`WinUIAppHost`, `By`, waits, actions, evidence) over the WinUI automation peers (`Microsoft.UI.Xaml.Automation.Peers`, bridged onto the engine's UI Automation tree by `WinUIPeerBridge`). Shares the GTK thread, snapshot and evidence code of `Gtk4.Wpf.Testing` by reference. |

Suites: `Gtk4.WinUI.Foundation.Tests`, `Gtk4.WinUI.Tests` (real GTK widgets, same fixture rules as the WPF GTK suite),
`Gtk4.WinUI.MarkupCompiler.Tests` and `Gtk4.WinUI.Testing.Tests` (see Tests). Rules that keep the layer honest:

- The public surface must be a **subset of the real 2.7.0 projection**: `ConformanceTests` and `SealednessTests` read
  the real assemblies (restored as `PackageDownload`, never compiled against) and fail on a type, member,
  signature, parameter name, enum value or sealedness that differs. Never invent an API.
- **Census gate:** every one of the top 100 census types, and every member of them with at least 3 hand-written
  uses, is implemented or listed with a reason in the `census-unsupported` block of [`docs/winui/unsupported-apis.md`](docs/winui/unsupported-apis.md)
  (`CensusCompletenessTests`). A listed item that becomes implemented fails the test until it is removed.
- [`docs/winui/support-matrix.md`](docs/winui/support-matrix.md) (type to implemented / partial / unsupported, with the missing members) is
  **generated** and checked for staleness by `SupportMatrixTests`; regenerate with
  `GTK4_UPDATE_SUPPORT_MATRIX=1 dotnet test Gtk4.WinUI.Foundation.Tests --filter SupportMatrixTests`.
- Inside `namespace Microsoft.UI.Xaml*` write `global::Windows.UI...` / `global::Windows.Foundation...`: the layer
  has `Microsoft.Windows.*` namespaces that would otherwise capture a bare `Windows.*`.
- [`tools/WinUICensus`](tools/WinUICensus/README.md) regenerates the census; [`tools/WinUIReferenceCapture`](tools/WinUIReferenceCapture/README.md) produces the reference screenshots in
  `docs/winui/reference/` (`controls/` is re-created by `capture-controls.sh` from the real app in
  `docs/winui/reference/app`).
- **Pixel ratchet:** `ReferencePixelTests` (Gtk4.WinUI.Tests) renders the same `ReferencePages.cs` the real app
  captured and holds each control and theme to its baseline (pixels plus 40 px jitter, and bounds); a case may
  improve, never regress. Lower the baseline when it improves. It is gated on the `Segoe UI Variable` fonts, so it
  skips where they are missing (Linux and macOS CI). Measured table: [`docs/winui/fidelity.md`](docs/winui/fidelity.md).
- **Corpus:** `samples/WinUI-Gallery` and `samples/WindowsAppSDK-Samples` are submodules with `update = none` (CI's
  recursive checkout leaves them out); check them out with `git submodule update --init --checkout samples/...`.
  `Gtk4.WinUI.Tests/Samples` compiles some of their pages in process and skips without them;
  `scripts/winui/measure-corpus.{ps1,sh}` measure the whole corpus into [`docs/winui/samples-coverage.md`](docs/winui/samples-coverage.md).
- **WebView2:** `WebView2` and the `Microsoft.Web.WebView2.Core` subset (in `Gtk4.WinUI.Xaml`, checked against the real
  `Microsoft.Web.WebView2` 1.0.3719.77 projection) render through the internal `IWebViewEngine`
  (`Gtk4.PresentationFramework/Controls/Web/Engines/`, net8.0/net10.0 only): Edge WebView2 over hand-written COM on
  Windows (only the package's native `WebView2Loader.dll` flows to apps, never its managed `Microsoft.Web.WebView2.Core.dll`),
  WebKitGTK 6.0 over P/Invoke on Linux, WKWebView over the Objective-C runtime on macOS (not yet run on a Mac). Real-engine
  tests skip without the engine unless `GTK4_REQUIRE_WEBVIEW=1` (all three CI scripts set it; Linux CI also needs
  `WEBKIT_DISABLE_SANDBOX_THIS_IS_DANGEROUS=1`, test harness only). Deviations: [`docs/winui/webview2.md`](docs/winui/webview2.md).
- **WPF `WebBrowser`:** `System.Windows.Controls.WebBrowser` drives the same engines (Photino and CefSharp are gone), in the
  GTK window; its WPF-semantics members and deviations are in [`docs/wpf-webbrowser.md`](docs/wpf-webbrowser.md). Its tests are
  `Gtk4.PresentationFramework.Tests/Controls/WebBrowser*` (the real-engine ones need the engine like the WinUI ones).

## UWP layer

`Gtk4.Uwp` runs an **unmodified UWP app** (`Windows.UI.Xaml.*`, `Windows.UI.Core`, `Window.Current`, classic or
`UseUwp` project) on the same engine. Plan and living progress log: [`docs/plans/uwp-on-gtk4.md`](docs/plans/uwp-on-gtk4.md);
the docs are listed in [`docs/ReadMe.md`](docs/ReadMe.md) (section "UWP layer").

| Project | TFM | Role |
|---|---|---|
| `Gtk4.Uwp.Xaml` | net10.0 | `Windows.UI.Xaml*` and the `Windows.*` types, **compiled from the sources of `Gtk4.WinUI.Xaml` and `Gtk4.WinUI.Foundation`** after a build-time namespace rewrite (no second copy of the code). |
| `tools/Gtk4.Uwp.BuildTasks` | netstandard2.0 | The MSBuild task (`MapSourcesTask`) and the token-based source rewriter. Build tool, never shipped. |
| `Gtk4.Uwp` | package `Gtk4.Uwp` | The one-package drop-in, like `Gtk4.WinUI`: `Gtk4.Uwp.props` defaults `Gtk4Framework=Uwp`; `Gtk4.Uwp.targets` runs the converter (`--framework Uwp`, exit code 10 = rewritten, build again), copies `Content` and `.resw` to the output and scans for `GTK4UWP001`. References `Gtk4.Uwp.Xaml`, `Gtk4.WinUI.Foundation`, the engine and the markup compiler, **never `Gtk4.WinUI.Xaml`** (an app takes one XAML layer). |
| `Gtk4.UwpSample` | net10.0 | The Blank App (sources of the classic template, project in converted form) compiled through the layer. |
| `Gtk4.UwpShellSample` | net10.0 | A Template Studio style shell written new (not a Microsoft template): `NavigationView` and a content `Frame` (Home, a list/detail page bound to an `ObservableCollection`, Settings with a persisted theme and an About section), back through `SystemNavigationManager`, and `Suspending`/`PreviousExecutionState` save and restore of the navigation state. Driven by `Gtk4.Uwp.Testing.Tests/ShellAppTests.cs`; `scripts/uwp/shell-tests-linux.sh` runs them in a container, and `test-linux.sh` / `test-macos.sh` have their own annotated shell-test step (macOS not run). |
| `Gtk4.Uwp.WinUI2` | net10.0 | WinUI 2 (`Microsoft.UI.Xaml` 2.8.7, "muxc") for UWP apps: a third compilation of the shared `Gtk4.WinUI.Xaml` sources through the "keep" mode of the map, only the types of `docs/uwp/winui2-keep-list.txt` (all 231 public winmd types), keeping their `Microsoft.UI.Xaml.*` names over the `Windows.UI.Xaml` bases of `Gtk4.Uwp.Xaml`. Packed into `Gtk4.Uwp`. See `docs/uwp/winui2.md`. |
| `Gtk4.Wpf.ProjectConverter` (tool) | net10.0 | Also packed as the .NET tool `Gtk4.ProjectConverter` (command `gtk4-convert`): `dotnet tool install` + `dotnet tool run gtk4-convert --framework Uwp App.csproj` converts a classic UWP project (or any project) without Visual Studio, on any OS. Exit code 10 = rewritten. |
| `Gtk4.Uwp.Tests`, `Gtk4.Uwp.Conformance.Tests` | net10.0 | Real-GTK tests of the UWP surface (app model, shell, controls, services, WinUI 2, deferred load, corpus pages and sample projects compiled in process); the no-GTK conformance (UWP and WinUI 2 against the real metadata), rewriter, census and package-independence suites. |
| `Gtk4.Uwp.Testing`, `Gtk4.Uwp.Testing.Tests` | net10.0 | The UWP UI test driver (`UwpAppHost`, `By`, waits, actions, evidence), **compiled from the sources of `Gtk4.WinUI.Testing`** through the name mapping and `build/uwp/testing-renames.txt` (`*.WinUI.cs` files stay WinUI-only; the UWP halves are `*.Page.cs`), and its tests over the Blank App and a catalog page. `Gtk4.Uwp.Tests/Samples` compiles corpus pages and whole sample projects in process (skips without the submodules); `scripts/uwp/measure-corpus.*` measures the corpus into `docs/uwp/samples-coverage.md`. |

Rules:

- **Shared-source mapping.** A change to a shared `Gtk4.WinUI.Xaml` file is a change to the UWP layer too. The map
  (`build/uwp/namespace-map.txt`, generated from the real UWP and WinUI metadata; `GTK4_UPDATE_UWP_NAMESPACE_MAP=1`),
  the excluded files (`build/uwp/excluded-files.txt`), the hidden members (`build/uwp/hidden-members.txt`) and the
  targets (`build/uwp/Gtk4.Uwp.Mapping.targets`) say what is rewritten, left out or hidden. A file named `*.WinUI.cs`
  belongs to the WinUI assembly only, `*.Uwp.cs` to the UWP one. The mapped copies are under `obj/` with `#line`
  directives to the originals. Write `global::Windows.UI...` as for WinUI.
- **Conformance.** `Gtk4.Uwp.Conformance.Tests` compares `Gtk4.Uwp.Xaml` with the real `Microsoft.Windows.UI.Xaml` /
  `Microsoft.Windows.SDK.NET` metadata (`PackageDownload`, never compiled against). Accepted differences:
  [`docs/uwp/known-differences.txt`](docs/uwp/known-differences.txt), regenerated with `GTK4_UPDATE_UWP_CONFORMANCE=1`. Never invent an API.
- **Generated files.** The support matrices [`docs/uwp/support-matrix.md`](docs/uwp/support-matrix.md) and [`docs/uwp/winui2-support-matrix.md`](docs/uwp/winui2-support-matrix.md) are checked for staleness
  (`GTK4_UPDATE_UWP_SUPPORT_MATRIX=1 dotnet test Gtk4.Uwp.Conformance.Tests`); the implemented-type list the converter
  embeds (`Gtk4.Wpf.ProjectConverter/UwpImplementedTypes.txt`) with `GTK4_UPDATE_UWP_IMPLEMENTED_TYPES=1`.
- **Census gate.** The top 100 census types ([`docs/uwp/census.md`](docs/uwp/census.md)) and their members with at least 3
  hand-written uses are implemented or listed in the `census-unsupported` block of
  [`docs/uwp/unsupported-apis.md`](docs/uwp/unsupported-apis.md) (`CensusCompletenessTests`).
- **Gate.** `UwpConversionBuildAndRunTests` (Gtk4.Integration.Tests: the Blank App in .NET 9 and classic project shape; the
  classic one needs Visual Studio's MSBuild for its first build, or converts with the `gtk4-convert` .NET tool
  (`Gtk4.ProjectConverter`, the converter project packed as a tool) without it) and `scripts/uwp/hello-gate-linux.sh`
  (Linux container; its classic phase converts with the tool).
  Accepted differences each carry a reason after " ## " (`KnownDifferenceReasonTests`). The census tool runs with `--framework Uwp`;
  the WinUI 2 keep list is [`docs/uwp/winui2-keep-list.txt`](docs/uwp/winui2-keep-list.txt) and `Gtk4.Uwp.WinUI2` is checked against the 2.8.7 winmd by `WinUI2ConformanceTests`.
- **Corpus.** `scripts/uwp/measure-corpus.{ps1,sh}` convert, build and smoke-run corpus projects (Docker Xvfb) into [`docs/uwp/samples-coverage.md`](docs/uwp/samples-coverage.md); `Gtk4.Uwp.Tests/Samples` compiles corpus pages in process and skips without the submodules. Reference captures and a UWP pixel ratchet are deferred ([`docs/uwp/fidelity.md`](docs/uwp/fidelity.md)). `WinUI2GalleryTests` compiles the 99 WinUI 2 Gallery ControlPages unmodified and records each outcome in [`docs/uwp/winui2-gallery.txt`](docs/uwp/winui2-gallery.txt) (a regression fails, an improvement must be recorded with `GTK4_UPDATE_WINUI2_GALLERY=1`). `Gtk4.UwpShellSample` is the phase 2 shell app (see its row above).

## WPF conformance

`Gtk4.Wpf.Conformance.Tests` compares the public surface of `Gtk4.WindowsBase` and `Gtk4.PresentationFramework`
with the real `Microsoft.WindowsDesktop.App.Ref` reference assemblies (kinds, bases, interfaces, sealedness, member
signatures). The accepted differences are the lines of [`docs/wpf-known-differences.txt`](docs/wpf-known-differences.txt); a new difference fails the
test, and so does a listed one that no longer exists. [`docs/wpf-conformance.md`](docs/wpf-conformance.md) is the measured summary. Regenerate
both with `GTK4_UPDATE_WPF_CONFORMANCE=1 dotnet test Gtk4.Wpf.Conformance.Tests`. The project is in `Gtk4.Wpf.sln`, the
cross-platform filter and the Windows, Linux and macOS CI scripts.

## Architecture

- **`Gtk4.WindowsBase`** (`namespace System.Windows`, netstandard2.0) is the property engine:
  `DependencyObject`/`DependencyProperty` (value precedence, coercion, change callbacks), the routed
  event system, and `Dispatcher`. No GTK.
- **`Gtk4.PresentationFramework`** (`namespace System.Windows`) builds the visual tree on top:
  `UIElement`→`FrameworkElement`→controls, `Window`, layout/measurement, the binding engine, default
  styles/`ControlTemplate`s and theming (`System.Windows.Themes`), and the GtkSharp 4 rendering.
  Each WPF control is backed by a GTK 4 widget (e.g. `TextBox`→`Gtk.Entry`, `ComboBox`→`Gtk.DropDown`
  + `Gtk.StringList`, `Border`→`Gtk.Frame`). GTK 4-native widgets are preferred over the deprecated
  GTK 3 compat shims (`[Obsolete]` in GtkSharp4), which `TreatWarningsAsErrors` would otherwise
  reject.
- **`Gtk4.MarkupCompiler`** is the build-time half of XAML: a System.Xaml-free MSBuild task
  that generates the `InitializeComponent` + `x:Name` partial class (and, for `App.xaml`, the
  `[STAThread] Main`) from the untouched presentation-namespace XAML.

**The GTK binding is GtkSharp 4 (GTK 4.22), not GtkSharp 3.** The fork keeps assembly name
`GtkSharp.dll` and `namespace Gtk` but exposes the GTK 4 API, restored from the `Local` feed
(`nuget.config` → `Packages`) or the vendored `build/gtksharp4-packages/` feed.

## Coding style

.NET Foundation style with the project's exceptions (see `.editorconfig`, which is authoritative):
- **Hard tabs**, not spaces, in `.cs` files.
- **Never write `private`** — it's the C# default (`dotnet_style_require_accessibility_modifiers = never`).
- Lines up to ~120 characters.
- Allman braces; `var` only when the type is apparent.
- Fields are camelCase, private/internal fields prefixed with `_`; constants PascalCase.
