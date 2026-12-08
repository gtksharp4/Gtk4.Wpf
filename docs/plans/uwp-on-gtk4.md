# Plan: extend Gtk4.Wpf to run unmodified UWP applications

Status: phase 1 implemented in wave 1 (see "Progress (living)" at the end); phases 2 onwards are proposals. The figures under "Measured starting point" were measured on 2026-12-06 from the
reference packages in the NuGet cache. Claims about UWP behaviour beyond that metadata come from knowledge of the
platform and are marked "verify" where phase 0 must confirm them.

Documentation index: [docs/ReadMe.md](../ReadMe.md). Repository guide: [CLAUDE.md](../../CLAUDE.md). Sister plans:
[WPF](gtk-forms-wpf-on-gtk-1to1.md), [WinUI 3](winui3-on-gtk4.md).

## Goal and non-goals

Goal: an unmodified C# UWP application (`Windows.UI.Xaml`), its code and its XAML, runs on the existing GTK 4 engine
on Windows, Linux and macOS, with only the project file rewritten. This is what `Gtk4.Wpf` does for WPF and
`Gtk4.WinUI` does for WinUI 3. It covers both project styles:

- **Classic UWP:** a non-SDK `.csproj` with `TargetPlatformIdentifier=UAP`, the
  `Microsoft.NETCore.UniversalWindowsPlatform` package, .NET Native and `Package.appxmanifest`. Almost every UWP app in
  the wild is this style.
- **UWP on modern .NET:** an SDK-style `net9.0-windows10.0.x` project with `UseUwp=true`, compiled against the
  `Windows.UI.Xaml` projection in `Microsoft.Windows.SDK.NET.Ref`.

The plan also covers the **WinUI 2 library** (`Microsoft.UI.Xaml` 2.x NuGet: `NavigationView`, `TabView`, `InfoBar`,
`NumberBox`, `XamlControlsResources` and so on). Most modern UWP apps use it alongside `Windows.UI.Xaml`.

Non-goals:
- C++/CX, C++/WinRT and VB UWP apps.
- Package identity and MSIX: capabilities, background tasks, app services, live tiles beyond the stubs that already
  exist.
- Binary UWP libraries compiled against `Windows.winmd`, such as the Windows Community Toolkit UWP builds, Win2D and
  Telerik UWP. Those need source or a ported build (see Risks).
- .NET Native specifics (`Default.rd.xml`). These are ignored, not emulated.

## Measured starting point

| Fact | Value | Source |
|---|---|---|
| UWP XAML reference assembly | `Microsoft.Windows.UI.Xaml.dll` in `Microsoft.Windows.SDK.NET.Ref` 10.0.26100.87, the version the WinUI conformance tests already download (`RealSdkNetRefVersion`) | NuGet cache |
| Public `Windows.UI.Xaml*` types (excluding the `ABI.*` marshalling types) | 1240: Controls 532, Media 206, Automation 187, root 129, Input 61, Documents 29, Data 23, Markup 17, Hosting 17, Navigation 12, Printing 8 | the reference assembly's metadata |
| UWP types that have a same-named WinUI 3 type once `Windows.UI.Xaml` is mapped to `Microsoft.UI.Xaml` | **1038 of 1240 (84 %)** | compared with `Microsoft.WinUI.dll` 2.7.0 |
| UWP-only types (no WinUI 3 twin) | 202. Examples: the `Window*EventHandler` delegates, `MediaElement` and its timeline markers, `RevealBrush`, `AcrylicBackgroundSource`, the XAML designer hosting types, `ContentLink`, `IComponentConnector2` | same comparison |
| App-model types in the SDK projection (`Windows.UI.Core`, `Windows.UI.ViewManagement`, `Windows.UI.Composition`, `Windows.ApplicationModel.Core`) | 310 | `Microsoft.Windows.SDK.NET.dll` |
| Existing `Windows.*` implementation | `Gtk4.WinUI.Foundation` already implements `Windows.Foundation`, `Windows.Storage`, `Windows.UI` (`Color`), `Windows.UI.Text`, `Windows.System`, `Windows.Globalization`, `Windows.ApplicationModel.Resources` and more. `Gtk4.WinUI.Xaml` has a few UI-bound `Windows.*` namespaces (pickers, `Windows.UI.Popups`, `Windows.UI.ViewManagement`). | the repository |
| WinUI 3 implementation | `Gtk4.WinUI.Xaml`, 582 C# files over internal WPF peers; support matrix at [`../winui/support-matrix.md`](../winui/support-matrix.md) | the repository |

The 84 % overlap is the central fact. UWP XAML and WinUI 3 are the same framework at different ages. WinUI 3 is the
UWP XAML stack lifted out of the OS and renamed. Most of the WinUI 3 implementation therefore expresses UWP behaviour
already. What differs is the type identity (namespace), the app model, and a minority of types.

## Where UWP differs from WinUI 3

| Area | WinUI 3 (implemented) | UWP (to do) |
|---|---|---|
| Namespaces | `Microsoft.UI.Xaml.*`, `Microsoft.UI.Composition`, `Microsoft.UI.Input`, `Microsoft.UI.Dispatching` | `Windows.UI.Xaml.*`, `Windows.UI.Composition`, `Windows.UI.Core`/`Windows.UI.Input`, `Windows.System.DispatcherQueue` and `CoreDispatcher` |
| Window | `new Window()`, any number of windows, `AppWindow` | `Window.Current`, one per view, created by the framework and backed by `CoreWindow`; the app sets `Window.Current.Content` and calls `Activate()`; more views through `CoreApplication.CreateNewView` + `ApplicationViewSwitcher` |
| Dispatcher | `DependencyObject.DispatcherQueue` | `DependencyObject.Dispatcher` (`CoreDispatcher.RunAsync(CoreDispatcherPriority, DispatchedHandler)`) as well as `DispatcherQueue` (verify which members the 26100 projection keeps) |
| Activation | `Application.OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs)` | `OnLaunched(Windows.ApplicationModel.Activation.LaunchActivatedEventArgs)` with `PreviousExecutionState`, `PrelaunchActivated`, `TileId`; also `OnActivated`, `OnFileActivated`, `OnBackgroundActivated` |
| Lifecycle | none to speak of | `Application.Suspending`/`Resuming`, `EnteredBackground`/`LeavingBackground`, `SuspendingDeferral`; templates save state in `OnSuspending` |
| Shell integration | `AppWindow`, `AppWindowTitleBar` | `ApplicationView` (title, `TryEnterFullScreenMode`, `SetPreferredMinSize`, `VisibleBounds`), `CoreApplicationViewTitleBar.ExtendViewIntoTitleBar`, `SystemNavigationManager.BackRequested` + `AppViewBackButtonVisibility` |
| XAML | WinUI 3 XAML | the same plus **conditional XAML** (`xmlns:c7="...presentation?IsApiContractPresent(Windows.Foundation.UniversalApiContract,7)"`), `x:DeferLoadStrategy`, `x:Phase`; `ms-appx:///` and `ms-appdata:///` URIs everywhere |
| Media and web | `MediaPlayerElement`, `WebView2` | also `MediaElement` (UWP-only) and the old `WebView` (EdgeHTML: `InvokeScriptAsync`, `ScriptNotify` through `window.external.notify`, `NavigateToString`) |
| Look | Fluent styles from WinUI 3 (MIT) | the in-box UWP styles (Reveal era) unless the app uses `XamlControlsResources` from WinUI 2, which restyles the in-box controls with the newer Fluent styles |
| Control library | in-box | in-box `Windows.UI.Xaml.Controls`, plus WinUI 2 types in `Microsoft.UI.Xaml.Controls` that derive from **`Windows.UI.Xaml`** base classes, referenced through `xmlns:muxc="using:Microsoft.UI.Xaml.Controls"` |

## Architecture decision

Recommendation: **one source tree, compiled twice.** `Gtk4.WinUI.Xaml` stays the single source of the XAML framework.
A new assembly `Gtk4.Uwp.Xaml` compiles the same files after a build-time namespace mapping, plus `Uwp/` partials for
what only UWP has. Type identity stays separate (`Windows.UI.Xaml.Controls.Button` is a different type from
`Microsoft.UI.Xaml.Controls.Button`, as it must be), while behaviour, fixes and tests are written once.

Why:
- 84 % of the UWP surface is the WinUI 3 surface renamed.
- A fork would double every future fix.
- The WinUI layer already proved the peer architecture: each element owns an internal WPF peer from
  `Gtk4.PresentationFramework`, so layout, input and rendering come free.

How the mapping works:

1. **A namespace map**, one table under source control. It is applied by an MSBuild task (in `Gtk4.MarkupCompiler`'s
   task assembly or a small build-tools project) that writes mapped copies of the shared files into `obj/` before
   `CoreCompile`:
   - `Microsoft.UI.Xaml` → `Windows.UI.Xaml`
   - `Microsoft.UI.Composition` → `Windows.UI.Composition`
   - `Microsoft.UI.Input` → `Windows.UI.Input` / `Windows.UI.Core`, per type
   - `Microsoft.UI.Dispatching.DispatcherQueue` → `Windows.System.DispatcherQueue`
   - `Microsoft.UI.Colors` → `Windows.UI.Colors`
   - `Microsoft.UI.Text` → `Windows.UI.Text`

   The mapping is token-based on `namespace`/`using` lines and fully qualified names, never a blind text replace. It is
   deterministic and its output is inspectable. Diagnostics point back to the original file through `#line`
   directives.
2. **Divergence by partial files, not `#if` soup.** A shared type with UWP-only members gets a `Foo.Uwp.cs` partial
   compiled only into `Gtk4.Uwp.Xaml`. A WinUI-only member moves to `Foo.WinUI.cs`. `#if GTK4_UWP` is allowed only for
   a line or two; a file that needs more is split.
3. **UWP-only types** live in `Gtk4.Uwp.Xaml/Uwp/`. Examples: `MediaElement`, `WebView`, `RevealBrush` with a flat
   fallback, the `Window*EventHandler` delegates, `Window.Current`, `CoreWindow`, `CoreDispatcher`, `ApplicationView`,
   `SystemNavigationManager`.
4. **`Windows.*` types inside `Gtk4.WinUI.Xaml`** (pickers, `Windows.UI.Popups`, `Windows.UI.ViewManagement`,
   `Windows.Graphics.Imaging`, ...) must not be compiled into both assemblies. They move to a shared GTK-aware assembly,
   `Gtk4.WinRT.Platform`, referenced by both layers. This is the first refactor of phase 1 and keeps WinUI green.
5. **`Gtk4.WinUI.Foundation` is shared unchanged.** Its `Windows.*` types are the very types UWP apps use. Its
   `Microsoft.UI.*` types (WinUI 3 only) are harmless to a UWP app. A test asserts that no Foundation type shares a full
   name with a WinUI 2 type (see 6). Renaming the assembly is not worth the package churn.
6. **WinUI 2** is a third compilation of the same sources, `Gtk4.Uwp.WinUI2`. It uses the same map, except that the
   types present in the WinUI 2 metadata keep `Microsoft.UI.Xaml.Controls` (and `...Primitives`, `...AnimatedVisuals`)
   and derive from the `Windows.UI.Xaml` bases in `Gtk4.Uwp.Xaml`. The keep-list is generated from the real WinUI 2
   metadata, not maintained by hand.

New projects, all following the `Gtk4.*` conventions (signed, `TreatWarningsAsErrors`, hard tabs):

| Project | TFM | Role |
|---|---|---|
| `Gtk4.WinRT.Platform` | net10.0 | the GTK-aware `Windows.*` types moved out of `Gtk4.WinUI.Xaml` (shared by both layers) |
| `Gtk4.Uwp.Xaml` | net10.0 | `Windows.UI.Xaml.*` from the shared sources + `Uwp/` |
| `Gtk4.Uwp.WinUI2` | net10.0 | `Microsoft.UI.Xaml.Controls` (WinUI 2) on the UWP bases |
| `Gtk4.Uwp` | package | the drop-in: `Gtk4Framework=Uwp`, converter, the `GTK4UWP001` unsupported-API scan; never brings `Gtk4.WinUI.Xaml` |
| `Gtk4.UwpSample` | net10.0 | the Visual Studio "Blank App (Universal Windows)" template, unmodified apart from the greeting, as `Gtk4.WinUISample` is for WinUI |
| `Gtk4.Uwp.Testing` | net10.0 | the UI test driver over the UWP automation peers, sharing `Gtk4.WinUI.Testing` sources the same way |
| `Gtk4.Uwp.Tests` | net10.0 | real-GTK tests; conformance against `Microsoft.Windows.UI.Xaml.dll` and the WinUI 2 metadata (in a no-GTK sibling if the WinUI split is kept) |

Front ends:
- **Markup compiler:** `Gtk4Framework=Uwp` in `Gtk4.MarkupCompiler/WinUI/` with an option set, not a fourth front end.
  The UWP options are:
  - the default xmlns resolves to `Windows.UI.Xaml`;
  - `using:Microsoft.UI.Xaml.Controls` resolves to WinUI 2;
  - conditional XAML evaluates `IsApiContractPresent` against the emulated SDK and contract versions;
  - `x:DeferLoadStrategy` and `x:Phase` are accepted;
  - `App.xaml` generates the UWP `Main` (`Application.Start`) and the `OnLaunched` activation args.
- **Converter:** `--framework Uwp` in `Gtk4.Wpf.ProjectConverter`, with the same one-time, idempotent, exit-code-10
  contract. The classic-UWP rewrite is the hardest converter work so far. It turns a non-SDK project into SDK style:
  - explicit `Compile`/`Page`/`Content`/`PRIResource` items become globs or kept items;
  - `.resw` files feed the existing `ResourceLoader`;
  - `Package.appxmanifest` is kept as data, read at run time for display name, logo and splash colour;
  - `Microsoft.NETCore.UniversalWindowsPlatform`, the .NET Native properties and `ProjectTypeGuids` are dropped;
  - `Microsoft.UI.Xaml` 2.x maps to `Gtk4.Uwp.WinUI2`;
  - known UWP-only packages are reported, not silently dropped.
  - Asset copying: the classic rewrite adds `CopyToOutputDirectory=PreserveNewest` to `Content` items, but the SDK-style
    path leaves `Content`/`Assets` as written (a plain `Microsoft.NET.Sdk` project does not copy them). The `Gtk4.Uwp`
    package targets (a later lane) must copy `Content` items and `Assets**` for both shapes; until then a converted
    .NET 9 UWP app does not find its assets next to the executable.

Rejected alternatives:
- **Fork `Gtk4.WinUI.Xaml`:** it doubles the maintenance of 582 files, and the two would diverge.
- **Thin public facades over an internal core:** each public type in both namespaces would delegate to one internal
  implementation. This is cleaner in theory, but it means a large refactor of the whole WinUI layer for no user-visible
  gain. Keep it as the fallback if the mapping proves fragile in the phase 1 prototype.
- **Type forwarding or aliasing between the namespaces:** impossible, because the full type names differ and both must
  exist.
- **Uno Platform:** it already runs UWP and WinUI XAML. It stays the effort benchmark, as in the WinUI plan.

## Phases

Each phase ends with a measurable gate. Commit at each milestone. The full WPF and WinUI suites stay green at every
merge, because the shared sources make every UWP change a WinUI change too.

### Phase 0 - Scope and reference (1-2 weeks)

- Pin the versions:
  - the SDK projection (10.0.26100.87, already downloaded), with the highest `UniversalApiContract` it implies;
  - the WinUI 2 version (2.8.x; verify which package ships a .NET projection usable with MetadataLoadContext, or read
    its `.winmd` directly).
- Corpus, which forms the acceptance tests:
  - `microsoft/Windows-universal-samples` (C# scenarios);
  - the WinUI 2 era of the XAML Controls Gallery (the UWP branch of WinUI-Gallery);
  - the Windows Template Studio UWP templates;
  - `Windows-appsample-customers-orders-database`;
  - the VS "Blank App (Universal Windows)" template;
  - a private app if one is available.
  Add them as submodules with `update = none`, as the WinUI corpus is.
- Census: `tools/WinUICensus --framework Uwp` compiles the corpus against the UWP projection. The classic projects need
  a compilation loader that reads explicit item lists. Rank types and members by usage.
- Windows reference captures of the corpus pages with a real UWP build (PrintWindow plus UI Automation, as
  `tools/WinUIReferenceCapture` does), without synthetic input on the developer machine.
- Gate: census document; corpus builds on Windows; reference screenshots; the namespace map and the WinUI 2 keep-list
  generated from metadata.

### Phase 1 - Shared-source build, conformance and the template app (3-4 weeks)

- Move the `Windows.*` types out of `Gtk4.WinUI.Xaml` into `Gtk4.WinRT.Platform`, with WinUI suites green.
- The mapping MSBuild task and `Gtk4.Uwp.Xaml` compiling from the shared sources. Measure the compile errors after
  mapping, and turn each into a `.Uwp.cs`/`.WinUI.cs` split or a UWP-only file.
- Conformance:
  - `Gtk4.Uwp.Xaml` is checked against `Microsoft.Windows.UI.Xaml.dll` (kinds, bases, signatures, enum values,
    sealedness), with a purity rule and a generated support matrix (`docs/uwp/support-matrix.md`), as for WinUI. The
    starting point is the 84 % already implemented under the other namespace.
  - A census gate as `CensusCompletenessTests` does for WinUI.
- The converter's `--framework Uwp` for both project styles, the markup compiler's `Gtk4Framework=Uwp` options
  (default xmlns, conditional XAML, UWP `Main`), and the `Gtk4.Uwp` package skeleton with the `GTK4UWP001` scan.
- Gate: the unmodified Blank App template, in both classic and .NET 9 style, converts, builds and shows its page through
  `Window.Current` on Windows and Linux.

### Phase 2 - The UWP app model (3-4 weeks)

- `Window.Current`, `CoreWindow` (`SizeChanged`, `Activated`, `VisibilityChanged`, `KeyDown`, `PointerPressed`,
  `Dispatcher`).
- `CoreDispatcher` with priorities, mapped onto the same GTK main loop as `DispatcherQueue`.
- `DependencyObject.Dispatcher`.
- `CoreApplication`, with `CreateNewView` and `ApplicationViewSwitcher` mapped onto extra GTK toplevels.
- Lifecycle:
  - `Suspending` on the last window close or session end, with a deferral honoured before exit;
  - `Resuming` is never raised, which is documented;
  - `EnteredBackground` on minimise.
- Activation args (`LaunchActivatedEventArgs` with `PreviousExecutionState` from a persisted marker, `Arguments` from
  the command line, `PrelaunchActivated` = false).
- `ApplicationView` (title, minimum size, full screen, `VisibleBounds`), `CoreApplicationViewTitleBar`,
  `SystemNavigationManager` (back button in the GTK header bar), `UISettings`.
- `Package.Current`, its display name, and `Package.appxmanifest` metadata used for the window title and icon.
- Gate: the Template Studio UWP shell (navigation, settings, suspend/restore of state) runs on Windows, Linux and macOS.

### Phase 3 - UWP-only and divergent controls (4-6 weeks, parallelisable by control)

- `MediaElement` over the existing media player implementation.
- `WebView` (the UWP one) over the WebView2/WebKitGTK/WKWebView engines from [`../winui/webview2.md`](../winui/webview2.md):
  `NavigateToString`, `InvokeScriptAsync`, and `ScriptNotify` through a `window.external.notify` shim on the existing
  bridge.
- `RevealBrush`/`RevealBorderBrush` (flat fallback) and `AcrylicBrush` differences.
- Controls whose UWP templates or defaults differ from WinUI 3 (verify each against the census): `CommandBar`/`AppBar`
  defaults, `Pivot`, `Hub`/`HubSection`, `FlipView`, `ContentDialog` placement in `Window.Current`, `MenuFlyout` and
  `ToolTip` defaults.
- Default styles:
  - The in-box UWP `generic.xaml` ships with the Windows SDK under the SDK licence. Do **not** vendor it.
  - Use the MIT WinUI 2 styles where `XamlControlsResources` is present, and the WinUI 3 Fluent styles otherwise. Gate
    the visual difference with the pixel ratchet instead of copying.
- Gate: the corpus pages ranked in the census top 100 compile and render, with the pixel ratchet set against the real
  UWP captures.

### Phase 4 - WinUI 2 (3-5 weeks)

- `Gtk4.Uwp.WinUI2` from the shared sources with the generated keep-list. It covers `XamlControlsResources` (merged
  Fluent resources restyling the in-box controls), and `muxc` controls in XAML and code, including the WinUI 2 types
  whose in-box namesakes still exist (`ProgressRing`, `TreeView`, `TwoPaneView`).
- Conformance against the WinUI 2 metadata. A test asserts that no full type name is defined twice across
  `Gtk4.WinUI.Foundation`, `Gtk4.WinRT.Platform`, `Gtk4.Uwp.Xaml` and `Gtk4.Uwp.WinUI2`.
- Gate: the WinUI 2 Gallery pages in the census top 100 compile and render.

### Phase 5 - Testing, corpus, CI and docs (ongoing from phase 1, closed here)

- `Gtk4.Uwp.Testing` (`UwpAppHost`, `By`, waits, actions, evidence) over the UWP automation peers.
- Corpus pages compiled in process in `Gtk4.Uwp.Tests`, skipped without the submodules, and
  `scripts/uwp/measure-corpus` writing `docs/uwp/samples-coverage.md`.
- CI:
  - the UWP suites in `Gtk4.Wpf.sln`, the cross-platform filter and the three CI scripts;
  - the drop-in gate (`Gtk4.Integration.Tests`: add `Gtk4.Uwp` to the Blank App template, build twice, run, detect the
    window) on Windows, plus the Linux Docker gate as `hello-gate-linux.sh` does for WinUI.
- Docs:
  - `docs/uwp/` with the census, support matrix, unsupported APIs and fidelity;
  - `docs/article-uwp-to-gtk4.md` (walkthrough and platform coverage table, like the WinUI article);
  - `Gtk4.Uwp/README.md`, the index in [`../ReadMe.md`](../ReadMe.md), and a UWP layer section in `CLAUDE.md`.

### Phase 6 - Maturity programme

Apply the WinUI maturity programme to the UWP layer:
- the census gate at the top 100 types and members with three or more hand-written uses;
- a pixel ratchet per control and theme;
- corpus coverage measured;
- stability and leak accounting in the GTK suites;
- real-app trials.

Because the sources are shared, most WinUI maturity work lands in UWP for free. Track the UWP-only remainder here.

## Cross-cutting rules

- Never invent an API. The UWP surface is a subset of the real 26100 projection and of WinUI 2, enforced by
  conformance, as the WinUI layer is.
- One source of truth. A behaviour fix goes into the shared file once. UWP-only behaviour lives only in `Uwp/` or
  `.Uwp.cs`.
- No public signature mentions GTK, WindowsBase or PresentationFramework types (purity rule, extended to the new
  assemblies).
- Inside `namespace Windows.UI.Xaml*`, write `global::Windows.*` for references that must not resolve to a nested
  namespace. This mirrors the existing WinUI rule.
- The generated files (support matrix, census, known differences) are regenerated by their tests, never hand-edited.

## Effort

These are estimates, not measurements; the phase 0 census should replace them.
- Phases 0-4: roughly 4-6 person-months to the Blank App, the Template Studio shell and the census top 100. That is
  less than the WinUI layer took, because about 84 % of the XAML types and the whole engine exist.
- Phase 6: open-ended, as for WinUI.

## Risks and open questions

1. **Mapping fragility.** A token-based namespace map over 582 files can mis-map a fully qualified name or a string
   (for example a type name in a XAML type-info table). Mitigation:
   - the phase 1 prototype measures this first;
   - conformance and the full WinUI and UWP suites catch mis-mappings;
   - the fallback is the facade architecture above.
2. **WinUI regressions from UWP work.** Every shared change ships to WinUI users. Mitigation: the full WinUI suites run
   on every UWP merge, and the `.Uwp.cs`/`.WinUI.cs` split keeps divergence out of shared files.
3. **Classic project conversion.** Non-SDK projects carry years of tooling: `project.json` in very old apps,
   `packages.config`, explicit item lists, `Properties\AssemblyInfo.cs`, PRI resources, and conditional platform
   configurations (x86/x64/ARM). Mitigation: a converter test per corpus project. Unsupported shapes fail with an
   actionable message rather than a half conversion.
4. **Third-party UWP binaries.** Real apps depend on the Windows Community Toolkit, Win2D, Telerik and similar. Those
   binaries are compiled against `Windows.winmd` and cannot load here. The census must measure how often the corpus
   uses them. Supporting the Community Toolkit's controls from source (MIT) may be a phase of its own. Win2D (Direct2D)
   is out of scope.
5. **Default styles licence.** The in-box UWP styles are under the Windows SDK licence, so they cannot be copied.
   Expect documented visual differences in apps that do not use `XamlControlsResources`. Gate on layout, state and
   colour.
6. **App-model semantics that GTK cannot reproduce.** Prelaunch, suspension without termination, and the single
   `CoreWindow` per thread can be emulated only approximately. Document each difference in `docs/uwp/` rather than
   faking it.
7. **WinUI 2 projection availability.** Whether a .NET projection of WinUI 2 exists for conformance, or the `.winmd`
   must be read directly, is unverified. Phase 0 settles it.
8. **Demand.** UWP is in maintenance mode. The value of this layer is moving existing UWP line-of-business apps to Linux
   and macOS without a rewrite to WinUI 3. Phase 0 should confirm there is at least one real app to carry through, as
   the CRM sample did for WPF and WinUI.

## First concrete steps

1. Phase 0 census and corpus. Generate the namespace map and the WinUI 2 keep-list from the real metadata.
2. Prototype the mapping task on a slice (`DependencyObject`, `FrameworkElement`, `Control`, `ContentControl`, `Button`,
   `TextBlock`, `StackPanel`, `Window`, `Application`, `Frame`, `Page`) compiled into a throwaway `Gtk4.Uwp.Xaml`.
   Count the compile errors and decide mapping vs facades.
3. Move the `Windows.*` types out of `Gtk4.WinUI.Xaml` into `Gtk4.WinRT.Platform` (WinUI suites green).
4. Run the classic Blank App template through a minimal converter path to size the non-SDK rewrite.
5. Review this plan, and settle the architecture decision before the shared-source split touches WinUI.

## Follow-ups

- Real `x:DeferLoadStrategy`/`x:Load` deferral: a `FindName`/`UnloadObject` hook in `Gtk4.Uwp.Xaml`, after which the markup
  generator can emit a deferred element detached or collapsed until it is realized (today it is created eagerly and visible).

## Progress (living)

### Wave 1: phase 0 and phase 1 (2026-12-07)

Four lanes ran in parallel and were merged into `uwp/wave1`, which an integration step then finished.

| Lane | What it did |
|---|---|
| `p0-census` | `tools/WinUICensus --framework Uwp` (classic project reader, XAML glue, third-party binary census), the census [`docs/uwp/census.md`](../uwp/census.md) / [`census.json`](../uwp/census.json), the WinUI 2 keep list, [`phase0.md`](../uwp/phase0.md), the corpus submodules (Windows-universal-samples, the orders-database app, the Xaml Controls Gallery `winui2` branch). Reference captures were deferred. |
| `p1-core` | The namespace map generated from the real metadata, the token-based source rewriter and the `MapSourcesTask` MSBuild task (`tools/Gtk4.Uwp.BuildTasks`, `build/uwp/`), `Gtk4.Uwp.Xaml` compiled from the shared sources with the UWP `Window`, `CoreDispatcher`, `CoreWindow`, `Application.Suspending`, `Gtk4.Uwp.Conformance.Tests` (conformance, sealedness, purity, package independence, generated support matrix, known differences) and `Gtk4.Uwp.Tests` (real-GTK smoke tests). |
| `p1-markup` | `Gtk4Framework=Uwp` as an option set of the WinUI front end (`Windows.UI.Xaml` names, UWP `Main`, WinUI 2 by namespace, contract table for conditional XAML, `x:DeferLoadStrategy`/`x:Load`, GF004 hint), tested against the real UWP reference metadata ([`uwp/markup-compiler.md`](../uwp/markup-compiler.md)). |
| `p1-converter` | `--framework Uwp` of the project converter for SDK-style and classic projects (rewrite to SDK style, UWP-only package warnings `GTK4UWP101..106`, refusal of `project.json` / `packages.config`, sibling conversion) with the two Blank App fixtures. |
| integration | The `Gtk4.Uwp` package (props, targets, converter run, `Content`/`.resw` copy, `GTK4UWP001` scan with a UWP profile and the generated implemented-type list), the census gate and `unsupported-apis.md`, `Gtk4.UwpSample`, `UwpConversionBuildAndRunTests`, `scripts/uwp/hello-gate-linux.sh`, solution, filter and CI wiring, docs. |

**Deviation from the plan.** The plan moves the `Windows.*` types into a `Gtk4.WinRT.Platform` assembly. Wave 1 did not:
the `Windows.*` types (Foundation, Storage, ApplicationModel, UI.Core ...) are compiled into **both** `Gtk4.WinUI.Xaml` and
`Gtk4.Uwp.Xaml` from the same sources. An app references one of them, so the two copies never meet, and no WinUI
surface moved. `Gtk4.Uwp` never references `Gtk4.WinUI.Xaml` (`PackageIndependenceTests`). The move is still the clean
end state if a project ever needs both layers at once.

**Measured at the end of wave 1.**

- Support matrix (`docs/uwp/support-matrix.md`, 1,425 real types in scope): 965 implemented, 110 partial, 350 unsupported
  (the unsupported ones are mostly `Windows.UI.Xaml.Controls.Maps`, `Windows.ApplicationModel.Activation` contract types
  and `Windows.UI.Core` animation and preview types).
- Census (hand-written code): 246 UWP projects, 1,614 C# files, 1,035 XAML files, 1,923 framework types and 7,118
  members used; 332 distinct `Windows.UI.Xaml*` types, 287 of them with a WinUI 3 twin. The census gate has 35
  listed gaps (types and members), each with a reason in [`unsupported-apis.md`](../uwp/unsupported-apis.md).
- Conformance: 9 accepted known differences ([`known-differences.txt`](../uwp/known-differences.txt)).
- Gate: the Blank App (App, MainPage, assets, manifest, `.resw`) converts, builds and shows its page through
  `Window.Current` on Windows (SDK-style .NET 9 shape with `dotnet build`; classic shape under Visual Studio's MSBuild)
  and on Linux (.NET 9 shape in a container under Xvfb).

**Open gaps for wave 2**

1. **Classic projects and `dotnet build`.** A classic UWP project cannot be evaluated by `dotnet build` (it imports the
   Visual Studio Windows XAML targets), so the first build needs Visual Studio's MSBuild or the converter by hand; on Linux
   and macOS the classic shape needs the converter by hand. The converter could be offered as a `dotnet tool`.
2. **`CoreWindow` input** (`KeyDown`, `PointerPressed`, `GetKeyState`), `CoreApplication`/`CreateNewView`,
   `ApplicationView`, `DisplayInformation`, `Application.OnBackgroundActivated`/`RequiresPointerMode`: listed in the census gate.
3. **Services with no GTK equivalent yet:** background tasks, toast notifications, media capture, `DataWriter`,
   `CryptographicBuffer`, the WinRT XML DOM, known libraries.
4. **WinUI 2** (`Microsoft.UI.Xaml` 2.x: `NavigationView`, `TabView`, `InfoBar`, `NumberBox`, `XamlControlsResources`): the
   keep list exists, the package mapping (`Gtk4.Uwp.WinUI2`) does not.
5. **Third-party UWP packages** (Community Toolkit, Win2D, behaviors) are reported and removed by the conversion, not
   replaced.
6. **Reference captures** of the corpus from a real UWP build, and the pixel ratchet for UWP; the default-style licence
   question of the plan (risk 5) is unchanged.
7. **Real `x:DeferLoadStrategy`/`x:Load` deferral** (elements are created eagerly today), and the `Gtk4.WinRT.Platform`
   split, if it is wanted.
8. The census and the corpus compile with errors (`census.md`: 772 in the samples); the corpus pages are not yet compiled
   in process by `Gtk4.Uwp.Tests` as the WinUI Gallery pages are.

### Wave 2: phases 2 to 5 (2026-12-07)

Seven lanes ran in parallel and were merged into `uwp/wave2` (order: `p3-services`, `p2-appmodel`, `p2-shell`,
`p3-controls`, `p4-winui2`, `tooling`, `p5-testing`); an integration step reconciled the generated files and ran the
full gate.

| Lane | What it did |
|---|---|
| `p2-appmodel` | `CoreWindow` input (key, pointer, character, cursor, key state), `CoreDispatcher` accelerator keys and `ProcessEvents`, `CoreApplication` (views, `CreateNewView`, events), `ApplicationViewSwitcher`, lifecycle (`EnteredBackground`, `Suspending` with deferrals, session end) and activation kinds. Secondary views are extra GTK toplevels on the one UI thread. [`app-model.md`](../uwp/app-model.md). |
| `p2-shell` | `ApplicationView`, title bars (`ApplicationViewTitleBar`, `CoreApplicationViewTitleBar` with a real drag region), `SystemNavigationManager` back button, `UISettings`, `DisplayInformation`, `Package.Current` from `Package.appxmanifest`. [`shell.md`](../uwp/shell.md). |
| `p3-controls` | `MediaElement` (over the `MediaPlayer` engine), `WebView` (script notify shim), reveal and acrylic brushes, the three invented-API differences removed, a reason required for every accepted difference. [`controls.md`](../uwp/controls.md). |
| `p3-services` | In `Gtk4.WinUI.Foundation` (so WinUI too): `DataWriter`, `CryptographicBuffer` and hash/HMAC, `Windows.Data.Xml.Dom`, `Windows.Data.Json`, `StorageLibrary`, toast/tile/badge notifications. |
| `p4-winui2` | `Gtk4.Uwp.WinUI2`: the 231 public types of Microsoft.UI.Xaml 2.8.7 compiled from the shared sources in a "keep" mode of the map. [`winui2.md`](../uwp/winui2.md). |
| `p5-testing` | `Gtk4.Uwp.Testing` (driver compiled from the WinUI one through the name mapping), its tests, corpus pages and sample projects compiled in process, `scripts/uwp/measure-corpus.*`, [`samples-coverage.md`](../uwp/samples-coverage.md), [`fidelity.md`](../uwp/fidelity.md). |
| `tooling` | The converter as the .NET tool `Gtk4.ProjectConverter` (`gtk4-convert`), real `x:Load`/`x:DeferLoadStrategy` deferral, the classic Blank App converted without Visual Studio (Windows integration test, Linux gate phase). |
| integration | Merges (conflicts in the accepted-difference helper, the solution, the unsupported list and the index), `AcrylicBackgroundSource` defined once (the shared source), every generated file regenerated, `Gtk4.Uwp.WinUI2` and the tool packed in the CI scripts and added to the cross-platform filter, docs and CLAUDE.md. |

**Measured at the end of wave 2.**

- UWP support matrix ([`support-matrix.md`](../uwp/support-matrix.md), 1,425 real types): 1,084 implemented, 34 partial,
  307 unsupported (wave 1: 965 / 110 / 350).
- WinUI 2 ([`winui2-support-matrix.md`](../uwp/winui2-support-matrix.md), 231 public types of the 2.8.7 winmd): 215
  implemented, 6 partial, 10 unsupported. `WinUI2ConformanceTests` (surface, sealedness, exact type set) have no accepted
  differences.
- Census gate: 11 entries left in the `census-unsupported` block (wave 1: 35): device enumeration (3), background tasks (3),
  media capture (3), `StorageFile.FolderRelativeId`, `ApplicationView.GetApplicationViewIdForWindow`.
- Conformance: 5 accepted known differences ([`known-differences.txt`](../uwp/known-differences.txt)), each with a
  reason (wave 1: 9, the three invented APIs are fixed).
- Corpus ([`samples-coverage.md`](../uwp/samples-coverage.md), measured by the testing lane before the merge): 29 projects,
  28 converted, 7 built and ran headless. Its missing-symbol list predates the merge (`StorageLibrary`, `ApplicationView`,
  `WebView`, `App.RequiresPointerMode` are implemented now) and was not re-measured.
- Tests of the integrated branch: see the gate table in the integration report; every suite green on Windows (with
  `XF_GTK_REQUIRE_NATIVE=1` and `GTK4_REQUIRE_WEBVIEW=1`) and in a Linux container; two known flakes
  (`TextScrollingTests`, `WindowFrameGtkTests.An_inactive_caption_draws_the_glyphs_in_grey`) failed in one full
  PresentationFramework run and passed alone.

**Phase gates at the end of wave 2.**

| Phase | Gate | Status | Evidence |
|---|---|---|---|
| 2 | Template Studio UWP shell (navigation, settings, suspend/restore) on Windows, Linux and macOS | Not met | No shell app or test exists; `AppModelTests` and `UwpSmokeTests` cover `Suspending`, deferrals and `PreviousExecutionState` as separate units. macOS was not run. |
| 3 | Census top-100 corpus pages compile and render | Partial | 7 of 29 corpus projects build and run headless; no pixel ratchet ([`fidelity.md`](../uwp/fidelity.md)). |
| 4 | WinUI 2 Gallery pages of the census top 100 compile and render | Not met | `Gtk4.Uwp.WinUI2` builds and conforms to 2.8.7, but the ControlPages using the gallery's `ControlExample` (Expander, TeachingTip) are not compiled by `GallerySampleTests`; both types exist now and the pages were not re-attempted. |
| 5 | Testing driver, corpus measurement, article | Partial | `Gtk4.Uwp.Testing` and `measure-corpus` exist; `docs/article-uwp-to-gtk4.md` is not written. |

**Open gaps for wave 3 (phase 6, maturity)**

1. **Pristine Visual Studio templates.** The Blank App fixtures (classic and .NET 9) were run through the gate; the
   untouched templates generated by Visual Studio (classic and .NET 9) have not been.
2. **Reference captures and the UWP pixel ratchet** ([`fidelity.md`](../uwp/fidelity.md)): deferred twice; the UWP default
   styles are the WinUI 3 ones (the Windows SDK `generic.xaml` is not vendored).
3. **Corpus blockers** (measured before the merge, re-measure first): `Windows.Globalization.DateTimeFormatting`,
   `Windows.Storage.Compression`, `Windows.System.UserProfile`, `PopupMenu`, `SoftwareBitmap.CreateCopyFromBuffer`,
   `PointerPoint.PointerDevice`, template-root and template-`Name` gaps of the XAML front end; four sample tests were dropped
   for missing behaviour (context menu placeholder resource, `Pivot` icon conversion, `BodyRichTextBlockStyle`).
4. **App model limits.** One UI thread for every view (`Window.Current` in a secondary view relies on a heuristic);
   `Resuming` and `BackgroundActivated` are never raised; no background task host; `CoreApplication.Run`/`IFrameworkView`,
   restart and use counts are missing; `PreviousExecutionState` is read from a marker file and the manifest is not used to
   classify protocol and file activation.
5. **Shell and media limits.** A shown window does not shrink through `SetDefaultSize` on the Windows backend;
   `MediaElement` has no decoder on the Windows GTK runtime (sources end in `MediaFailed`) and polls markers; `WebView`
   lacks local stream URIs, `AddWebAllowedObject` and the permission events; reveal brushes are flat; acrylic is stored only.
6. **Services.** Symmetric and asymmetric crypto, XML document type nodes, `StorageLibrary.RequestAddFolderAsync` and the
   change tracker, tile and badge rendering (accepted and dropped), `JsonError`; device enumeration, background tasks,
   media capture have no portable mapping yet.
7. **WinUI 2.** `XamlControlsResources.Version` and compact resources are stored, not switching styles; `BackdropMaterial`
   is stored; `WebView2` and a few WinUI 3-only members are not part of the 2.8.7 compilation; the keep mode of the
   rewriter has no dedicated unit tests beyond the end-to-end builds and conformance.
8. **Third-party UWP packages** (Community Toolkit, Win2D, behaviors) are still reported and removed, not replaced.
9. The `Gtk4.WinRT.Platform` split remains optional.
10. **Phase 2 gate:** a Template Studio style UWP shell (navigation, settings, suspend/restore) as a test app, run on
    Windows, Linux and macOS (macOS has not been run for the UWP layer at all).
11. **Phase 4 gate:** compile and render the WinUI 2 Gallery `ControlExample` pages (Expander, TeachingTip), now that
    both types exist; they are the fourth dropped sample test next to the three listed in gap 3.
12. **Phase 5 article:** write `docs/article-uwp-to-gtk4.md` (walkthrough, platform coverage table) and link it from the
    docs index.

### Wave 3: phase 6 (2026-12-08)

Seven lanes ran in parallel and were merged into `uwp/wave3` (order: `w3-services`, `w3-corpus`, `w3-appmodel`,
`w3-winui2`, `w3-stability`, `w3-shellapp`, `w3-docs`); an integration step resolved the conflicts, regenerated the
generated files and ran the full gate. `main` had not moved since wave 2, so there was nothing to merge in from it.

| Lane | What it did |
|---|---|
| `w3-services` | In `Gtk4.WinUI.Foundation` (so WinUI too): `Windows.Security.Cryptography.Core` (AES CBC/ECB/GCM/CCM, DES/3DES, RSA PKCS1/OAEP/PSS, ECDSA, PBKDF2, key import and export), XML document type nodes and `XmlDomImplementation`, `JsonError`, `StorageLibrary` folders and change tracker, stored tile and badge updates. Algorithm names and blob layouts were written from the documentation and are round-trip tested, never compared with a Windows CNG. |
| `w3-corpus` | `DateTimeFormatting`, `Storage.Compression` (a private container format), `System.UserProfile` (read only), `PopupMenu`, `SoftwareBitmap.CreateCopyFromBuffer`, `PointerDevice`, `CoreApplicationView.TitleBar`; template-root, `x:Name`-in-template and `{x:Bind Name}` gaps of the front end; the context-menu, `Pivot` and focus-visuals sample tests re-enabled. Corpus re-measured. |
| `w3-appmodel` | Protocol and file activation classified by the manifest, `CoreApplication.Run(IFrameworkViewSource)`, window shrink on the Windows GTK backend, `WebView` local stream URIs and `AddWebAllowedObject`. |
| `w3-winui2` | `UseCompactResources`, `Version` and `ControlsResourcesVersion` switching corner radii, `BackdropMaterial` fill, keep-mode rewriter tests, and `WinUI2GalleryTests` (all 99 Xaml-Controls-Gallery pages compiled unmodified; outcomes recorded in [`winui2-gallery.txt`](../uwp/winui2-gallery.txt)). |
| `w3-stability` | Window leak accounting for the UWP suites, three wave-2 flake fixes (by reading the code, not reproduced), the `x:Load` review findings (scoped `x:Bind` entries, `ElementName` re-resolution, `UnloadObject`), converter tool fixes. |
| `w3-shellapp` | `Gtk4.UwpShellSample` (navigation shell, list/detail, settings with a persisted theme, back, suspend and restore) and 12 UI-driver tests; a Linux container script and annotated CI steps. |
| `w3-docs` | [`article-uwp-to-gtk4.md`](../article-uwp-to-gtk4.md), the `phase0.md` finding that no pristine UWP template can be generated here, and the docs index. |
| integration | Conflicts in `unsupported-apis.md`, `CorpusSample.cs` (the winui2 and corpus signatures combined) and the generator (`FieldAccess` plus the deferred-name registration); the Symbol-to-icon conversion existed twice and is defined once; the scanner rules for the now implemented crypto, `JsonError` and XML document-type types were removed; the `ElementName` registry test no longer depends on the state earlier tests leave in the process-wide registry; `.gitattributes` checks `*.sh` out with LF; every generated file was regenerated. |

**Measured at the end of wave 3.**

- UWP support matrix ([`support-matrix.md`](../uwp/support-matrix.md)): 1,084 implemented, 34 partial, 307 unsupported, the
  same as wave 2. The matrix scope is `Windows.UI.Xaml*`, `Windows.UI.Core` and activation; the wave's new APIs live in other
  `Windows.*` namespaces (the generated implemented-type list of the converter grew by 28 entries).
- WinUI 2 ([`winui2-support-matrix.md`](../uwp/winui2-support-matrix.md)): 215 implemented, 6 partial, 10 unsupported
  (unchanged). WinUI 2 Gallery ControlPages ([`winui2-gallery.txt`](../uwp/winui2-gallery.txt)): 54 of 99 compile, load and
  lay out (the lane measured 53; `EasingFunctionPage` loads after the merge). The failures are listed with their causes in
  [`winui2.md`](../uwp/winui2.md).
- Census gate: 11 entries left in the UWP `census-unsupported` block (unchanged: device enumeration, background tasks, media
  capture, `FolderRelativeId`, `GetApplicationViewIdForWindow`); the services and corpus lanes removed the entries they implemented from the
  WinUI block and the scanner.
- Conformance: 5 accepted known differences, each with a reason; WPF conformance has no drift.
- Corpus ([`samples-coverage.md`](../uwp/samples-coverage.md)): 196 projects measured, 195 converted, 22 built and ran headless (measured at the `w3-corpus` lane head `8cc3d362`, not re-measured at the integration head).
  The wave-2 figure (29 projects, 7 built) used a smaller denominator and is not comparable. Top blockers:
  `Windows.Devices.Enumeration` (17 projects), `Windows.Devices.Sensors` (14), `CaptureElement` (11), `Windows.Networking` (8),
  `Windows.Security.Credentials` (6).
- Tests (Windows, `XF_GTK_REQUIRE_NATIVE=1`, `GTK4_REQUIRE_WEBVIEW=1`, submodules `WPF-Samples*` and `samples/*` checked out):
  WindowsBase 326, MarkupCompiler 877 (+1 skipped), Wpf.ProjectConverter 266, WinUI.Foundation 580 (+1), Wpf.Conformance 3,
  Uwp.Conformance 68, WinUI.MarkupCompiler 270, Uwp.Tests 145 (+1 skipped; 129 with 17 skipped without the submodules),
  Uwp.Testing.Tests 36, WinUI.Tests 3,253 (+39), WinUI.Testing.Tests 54, Wpf.Testing.Tests 110 (+5), PresentationFramework.Tests
  7,574 (+5), WinUICensus.Tests 42, Integration.Tests (WPF, WinUI and UWP drop-in conversion) 5. Linux container (Ubuntu 24.04
  distro GTK, Xvfb): WinUI.Foundation 579, Uwp.Tests 129 (17 skipped), Uwp.Testing.Tests 36 (includes `ShellAppTests`),
  WinUI.Tests 3,189 passed and 102 skipped with the one `ElementName` registry failure fixed afterwards (not re-run on Linux), PresentationFramework.Tests 7,527 (31 skipped), and `scripts/uwp/hello-gate-linux.sh` passed
  (the .NET 9 style project and the classic project through `gtk4-convert`).
- Flakes met in the gate and handled: `TextScrollingTests.ScrollToEnd_right_after_AppendText...` (known, passed alone);
  `UniversalSamplesTests.XamlFocusVisuals_...` and `XamlCloudFontIntegration_...` failed in one full `Gtk4.Uwp.Tests` run
  (the first with the corpus checked out) and passed alone. Verification reproduced it (with `ShellTests.UISettings_ColorValuesChanged_...`): `ThemeResources` still refreshed closed or never-shown windows of earlier tests on an application theme change, whose `StaticResource`s then failed to resolve. Fixed by `ThemeResources.Forget` on window close and `ForgetAll` when `Application.Start` ends; three full runs with the corpus then passed;
  `ElementName_registry_stays_bounded_without_x_Load` failed twice in a full run for a real reason (test order, see
  integration above) and is fixed. One `Gtk4.WinUI.Tests` run ended "passed" with 1,480 tests instead of 3,292 and was not
  reproduced; the repeat ran all 3,292.

**Phase gates at the end of wave 3.**

| Phase | Gate | Status | Evidence |
|---|---|---|---|
| 2 | Template Studio UWP shell (navigation, settings, suspend/restore) on Windows, Linux and macOS | Partial | `Gtk4.UwpShellSample` and its 12 `ShellAppTests` pass on Windows and in the Linux container. The macOS step is wired in `test-macos.sh` and has not been run (no Mac). Navigation, back and relaunch are driven through UI Automation and the layer's own paths, not real input; a relaunch is in process. |
| 3 | Census top-100 corpus pages compile and render | Partial | 22 of 196 corpus projects build and run; the dropped sample tests are back; no pixel ratchet ([`fidelity.md`](../uwp/fidelity.md)). |
| 4 | WinUI 2 Gallery pages of the census top 100 compile and render | Partial | 54 of 99 ControlPages compile and load unmodified, including Expander and TeachingTip; the other 45 fail on missing UWP members, `InkCanvas`/`InkToolbar`, missing styles and 5 unanalysed load failures. |
| 5 | Testing driver, corpus measurement, article | Met | `Gtk4.Uwp.Testing`, `measure-corpus`, [`article-uwp-to-gtk4.md`](../article-uwp-to-gtk4.md). The article's coverage table comes from the CI scripts, not from a fresh run. |
| 6 | Maturity: census gate, pixel ratchet, corpus, stability, real-app trials | Partial | Census gate met (11 listed entries); corpus measured; leak accounting in both GTK UWP suites (0 leaks on Linux; two hidden toplevels on Windows untraced); the pixel ratchet and real-app trials are not met. |

**Open gaps for wave 4**

1. **Pristine Visual Studio templates** cannot be generated here (no `dotnet new` UWP template; they come from the Visual Studio
   UWP workload); the fixtures in `Gtk4.Integration.Tests/Resources` remain the stand-ins. See [`phase0.md`](../uwp/phase0.md).
2. **Reference captures and the UWP pixel ratchet**: still deferred; the UWP default styles are the WinUI 3 ones.
3. **Corpus blockers**: device enumeration and sensors, `CaptureElement`, `Windows.Networking`, `Security.Credentials`,
   `Storage.AccessCache`, media playback items; `IAsyncActionWithProgress<T>` does not exist in the Foundation.
4. **WinUI 2 Gallery**: 45 pages (missing `VirtualKey` letters and modifiers, `InkCanvas`, `InkToolbar`, `ValidationError`, `{Binding}`
   on attached properties, `AccentButtonStyle` and the reveal styles). The compact and old-style resource values are approximations.
5. **App model**: `Resuming`, `BackgroundActivated`, `RequestRestartAsync`, use counts and `RunWithActivationFactories` are
   missing; `WebView.PermissionRequested` is missing; local stream resolution is eager and `AddWebAllowedObject` calls are
   asynchronous; the window shrink fix is Windows only; the WebKitGTK and WKWebView local-stream paths were not run.
6. **Services**: algorithm names, blob layouts and the null-IV rule were never compared with a Windows runtime; RC2/RC4, DSA, SP800
   KDFs, certificates and `PersistedKeyProvider` throw; the library folder list is not persisted; the change tracker records
   nothing; `DateTimeFormatter` is Gregorian only; `Compression` is not interoperable with Windows; tile and badge rendering is
   still absent.
7. **Stability**: the three wave-2 flake fixes are not confirmed against a reproduced failure; two
   hidden toplevels in `Gtk4.Uwp.Tests` on Windows are untraced; the leak check ignores the last test of a run.
8. **macOS** has not been run for the UWP layer at all (CI steps are wired for the suites and the shell app).
9. **Third-party UWP packages** (Community Toolkit, Win2D, behaviors) are still reported and removed, not replaced; the
   `Gtk4.WinRT.Platform` split remains optional.
