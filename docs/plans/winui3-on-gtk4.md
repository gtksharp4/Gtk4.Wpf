# Plan: extend Gtk4.Wpf to run unmodified WinUI 3 applications

Status: phases 0 and 1 implemented (census, runtime, converter, markup compiler and package; the unmodified `dotnet new winui` template converts, builds and runs on Windows and Linux). Waves 1 and 2 are merged: most of phases 2 to 6 exists, with the open gaps listed in Progress; wave 3 (Fluent templates, the remaining controls, motion and markup gaps) is next. Claims about WinUI 3 beyond the 2.7.0 metadata are from knowledge of the Windows App SDK.

## Goal and non-goals

Goal: an unmodified WinUI 3 (Windows App SDK, `Microsoft.UI.Xaml`) application - its C# code and its XAML - runs on
the existing GTK 4 engine on Windows, Linux and macOS, with only the project file rewritten, exactly as Gtk4.Wpf does
for WPF.

Non-goals: WinRT projection of the whole Windows SDK, UWP (`Windows.UI.Xaml`), C++/WinRT apps, packaged-app (MSIX)
identity, Windows-only APIs (Windows.Storage pickers with OS UI, notifications, background tasks). These get stubs or
a documented "not supported" exception, not emulation.

## Why this is feasible, and where it is not WPF

Feasible because the layer's core idea (reimplement the framework types under their real namespaces and compile the
untouched XAML through a System.Xaml-free markup compiler) is framework-neutral. The WPF layer already owns a
property system, routed events, binding engine, layout, templating and a GTK renderer.

Not a rename of WPF, because WinUI 3 differs structurally:

| Area | WPF (done) | WinUI 3 (to do) |
|---|---|---|
| Namespaces | `System.Windows.*` | `Microsoft.UI.Xaml.*`, `Windows.UI.Xaml`-style value types now in `Microsoft.UI`, `Windows.Foundation` |
| Property system | `DependencyObject` (WindowsBase) | `DependencyObject`, `DependencyProperty.Register(name, type, owner, PropertyMetadata)`, no `FrameworkPropertyMetadata`, no value-source/coercion API, `RegisterAttached` |
| Window | `Window` is a `ContentControl` | `Window` is NOT a `UIElement`/`DependencyObject`; `Window.Content`, `AppWindow`, `Closed`, no `DataContext`, no `Resources` on the window |
| Triggers | Style/Template `Trigger`, `DataTrigger`, `EventTrigger` | none: `VisualStateManager` (`VisualState`, `Setter`, `AdaptiveTrigger`, `StateTrigger`) |
| Resources | `StaticResource` / `DynamicResource` | `StaticResource` / `ThemeResource` (theme dictionaries Light/Dark/HighContrast), `x:Key` lookup rules differ |
| Binding | `Binding`, `MultiBinding`, `StringFormat`, converters `Convert(object, Type, object, CultureInfo)` | `Binding` (no MultiBinding, no StringFormat), `IValueConverter.Convert(object, Type, object, string language)`, compiled `{x:Bind}` (code-generated, default OneTime, function binding), `x:Load`, `x:Phase` |
| Threading | `Dispatcher` | `DispatcherQueue` (`TryEnqueue`), `DispatcherQueueTimer` |
| Layout/visuals | `Visual`, adorners, `OnRender`, `DrawingContext` | no OnRender; `Microsoft.UI.Composition` (`Visual`, `Compositor`, brushes, animations) for custom visuals; `UIElement.Shadow`, `Translation`, `ThemeShadow` |
| Controls | large classic set | different set and templates (Fluent): `NavigationView`, `InfoBar`, `TeachingTip`, `NumberBox`, `ColorPicker`, `CalendarView`, `ItemsRepeater`, `ListView/GridView`, `ContentDialog`, `Flyout`, `CommandBar`, `TabView`, `TreeView` (own item model), `Frame`/`Page` navigation; no `DataGrid` (Community Toolkit), no `Menu` (uses `MenuBar`) |
| Input | WPF routed events with Preview/tunnel | bubbling routed events only, no tunneling; `PointerRoutedEventArgs`, `Pointer*`, `ManipulationDelta`, `KeyboardAccelerator`, `FocusManager` |
| Markup | WPF XAML 2006 | same `http://schemas.microsoft.com/winfx/2006/xaml/presentation` URI, but `x:Bind`, `x:DefaultBindMode`, `xmlns:muxc`, `<Application.Resources><XamlControlsResources/>`, `Page`/`App.xaml` generated entry (`App.OnLaunched`, no `StartupUri`), `x:Uid` localization |
| Startup | `Application.Run()` from generated Main | `Application.Start(p => new App())` generated `Program.Main`; `OnLaunched(LaunchActivatedEventArgs)` creates the window |

The XAML namespace URI is shared with WPF, so the markup compiler cannot pick the framework from the xmlns alone.
Selecting the framework must come from the project (see phase 1).

## Architecture decision

Recommendation: a separate framework layer beside the WPF one, sharing the engine below it, not a second
mode inside `Gtk4.PresentationFramework`.

Reason: type identity is the product. WPF `System.Windows.Controls.Button` and WinUI `Microsoft.UI.Xaml.Controls.Button`
have different base classes (WinUI `Control` has `DefaultStyleKey`, `OnApplyTemplate`; no `Focusable`, `IsTabStop`
semantics differ), different events and different property metadata, so one class cannot be both. Aliasing would
corrupt both APIs.

Proposed split (names follow the existing `Gtk4.*` prefix):

1. `Gtk4.Wpf.Core` (new, extracted): the parts with no WPF semantics - GTK application/loop host, text and font
   shaping, ClearType-style raster (`WpfTextRaster`/`WpfTextBackdrop`), brush-to-CSS (`BrushCss`), image loading,
   `ElementCssStyle`-style per-widget CSS providers, input controller plumbing, screenshot/snapshot support.
   Extraction is incremental (type-forward or `InternalsVisibleTo` first), driven by what WinUI actually needs.
2. `Gtk4.WinUI.Foundation` (new, netstandard2.0 like WindowsBase): `Windows.Foundation` (`Point`, `Size`, `Rect`,
   `IAsyncOperation` as `Task` wrappers, `TypedEventHandler`), `Microsoft.UI` colors, `Windows.UI.Text`, property
   engine `DependencyObject`/`DependencyProperty` with WinUI semantics (reuse the WPF engine's internals behind a
   different public surface), `DispatcherQueue`.
3. `Gtk4.WinUI` (new, net10.0): `Microsoft.UI.Xaml` + `Microsoft.UI.Xaml.Controls/Media/Input/Data/Navigation/
   Documents/Automation/Shapes`, the Fluent default styles, `VisualStateManager`, `{x:Bind}` runtime, rendered on
   GtkSharp 4 using the shared core.
4. `Gtk4.MarkupCompiler` gains a WinUI front end (same System.Xaml-free approach): resolves types via the WinUI
   `XmlnsDefinition`, supports `x:Bind`, `ThemeResource`, `VisualStateManager`, `x:Load`, `x:Uid`, generated `App`
   entry.
5. `Gtk4.WinUI.ProjectConverter` or a mode in the existing converter: strip `UseWinUI`, `WindowsAppSDK` /
   `Microsoft.WindowsAppSDK` and `Microsoft.Windows.SDK.BuildTools` references, collapse `net*-windows10.0.*` to
   `net10.0`, drop MSIX/`WindowsPackageType` properties, add `Gtk4.WinUI`. Same one-time, idempotent, exit-code-10
   contract as the WPF converter.
6. `Gtk4.WinUI` NuGet drop-in package with build props/targets (as `Gtk4.Wpf`).
7. `Gtk4.WinUI.Testing`: the existing UI test driver generalised (locators, waits, UI Automation actions) over the
   WinUI tree; most of it should move to the shared core.

Rejected alternatives: (a) one assembly exposing both namespaces (type clashes, doubled test matrix); (b) wrapping
real WinUI (needs WinRT/Windows, defeats the purpose); (c) Uno Platform as the engine (a different project with a
Skia/GTK head; adopting it would replace this layer's value, and is the benchmark to compare against, see risks).

## Phases

Each phase ends with a measurable gate; commit at each milestone.

### Phase 0 - Scope and reference (1-2 weeks)

- Pick the Windows App SDK version to emulate (1.5 or later; record the exact one) and the sample corpus:
  Microsoft `WinUI-Gallery`, `Windows-universal-samples` (WinUI 3 parts), a small private app, the Template Studio
  default app. Corpus = the acceptance tests, as WPF-Samples is for WPF.
- Produce an API usage census: compile the corpus against the real SDK metadata and list the types/members used, with
  counts. This ranks work by actual usage instead of by API size.
- Decide the Windows reference capture method (real WinUI 3 build + UI Automation + PrintWindow, as already done for
  WPF CRM) so fidelity can be measured pixel-wise. No synthetic input on the developer machine.
- Gate: census document, corpus builds on Windows, reference screenshots of each sample.

### Phase 1 - Foundation and build pipeline (3-4 weeks)

- Extract `Gtk4.Wpf.Core` as far as needed; keep the WPF suites green at every step (full WPF PresentationFramework
  suite is the regression gate).
- `Gtk4.WinUI.Foundation`: property engine surface, `DispatcherQueue`, value types, `Windows.Foundation` basics.
- Project converter WinUI mode and the `Gtk4.WinUI` package skeleton; framework selection in the markup compiler by a
  project property (`Gtk4Framework=WinUI`) set by the converter, since the xmlns is ambiguous.
- Markup compiler: parse WinUI XAML subset (namespaces, elements, attributes, property elements, `StaticResource`,
  `Binding`), generate `InitializeComponent`, generated `Program.Main` + `Application.Start`.
- Gate: a "Hello World" WinUI 3 app (Window with a Button and TextBlock, `App.OnLaunched`) converts, builds and runs on
  Windows and Linux; compiler unit tests as for WPF.

### Phase 2 - Core elements, layout, input, rendering (6-8 weeks)

- `UIElement`/`FrameworkElement`/`Control`/`ContentControl`/`Panel`: `Grid`, `StackPanel`, `Canvas`, `Border`,
  `ScrollViewer`, `Viewbox`, `RelativePanel`, `VariableSizedWrapGrid`; WinUI measure/arrange (layout rounding is on by
  default in WinUI; verify and match).
- Input: pointer events (`PointerPressed/Moved/Released/Entered/Exited/CaptureLost`), tapped/double-tapped/right-tapped,
  keyboard, `KeyboardAccelerator`, focus (`FocusManager`, `XYFocusKeyboardNavigation` as a later item), no tunneling.
- `Window` (non-UIElement), `AppWindow` basics (title, size, move, presenter state), `Window.Activated`, `Closed`,
  `SystemBackdrop`/Mica as no-op or flat fallback (document).
- Visuals: brushes, shapes, `Image`, `TextBlock`/`RichTextBlock` (reuse text stack), `Microsoft.UI.Composition` subset
  limited to what the corpus uses (implicit animations and `Visual.Opacity/Offset/Scale` first).
- Resources and styling: `ResourceDictionary` with theme dictionaries, `ThemeResource`, `ElementTheme`/
  `RequestedTheme`, `Application.Current.Resources`, `XamlControlsResources` merged by default; Fluent brushes
  (`SystemAccentColor`, `ControlFillColorDefaultBrush`, ...) as data from the published generic.xaml values.
- Gate: layout and input unit tests (no GTK) plus real-window tests; Gallery "Basic Input" and "Layout" pages render
  within an agreed pixel tolerance of the reference.

### Phase 3 - Styling model: VisualStateManager and templates (4-6 weeks)

- `ControlTemplate`, `ContentPresenter`, `ItemsPresenter`, `TemplateBinding` (WinUI `TemplateBinding` is one-way
  compile-time-ish; match), `{ThemeResource}` re-evaluation on theme change, `VisualStateManager` with
  `VisualStateGroup`, `Storyboard`/`ObjectAnimationUsingKeyFrames` setters, `AdaptiveTrigger`, `StateTrigger`,
  `Setter` value syntax in `VisualState`.
- Pointer-over/pressed/disabled/focus states fed from real input (the same gap just found for WPF hover: states must
  come from enter/leave/press tracking, not only from GTK CSS pseudo-classes).
- Default Fluent control styles written as WinUI-style XAML resources and compiled by our own compiler, so templates
  behave as in WinUI instead of being hard-coded CSS. Start with: Button, ToggleButton, CheckBox, RadioButton,
  TextBox, PasswordBox, ComboBox, Slider, ProgressBar/Ring, ToggleSwitch, HyperlinkButton, ScrollBar.
- Gate: control visual-state tests (state -> template parts), Gallery "Basic Input" pixel comparison.

### Phase 4 - Data binding and x:Bind (4-5 weeks)

- Runtime `Binding` (WinUI semantics: no `MultiBinding`, `RelativeSource` Self/TemplatedParent only, `ElementName`,
  `UpdateSourceTrigger`, `FallbackValue`, `TargetNullValue`), `IValueConverter` with `string language`, `INotifyPropertyChanged`,
  `INotifyCollectionChanged`, `ICollectionView` limited as in WinUI (`CollectionViewSource`).
- `{x:Bind}`: compile-time code generation in the markup compiler (typed property paths, function binding, `Mode`
  default OneTime, `x:DefaultBindMode`, `Bindings.Update()`, `x:Phase`, `DataTemplate x:DataType`). This is the single
  biggest compiler item and the part with no WPF precedent.
- `x:Load`/`x:DeferLoadStrategy`, `x:Uid` with `.resw` resources (needs a resw loader and `ResourceLoader`).
- Gate: binding tests ported from WinUI behavior, a MVVM sample (CommunityToolkit.Mvvm works unchanged - it is plain
  .NET) with `x:Bind` runs.

### Phase 5 - Items, navigation and the Fluent control set (8-12 weeks, parallelisable by control)

Order by corpus usage from the phase 0 census; expected order:

1. `ListView`/`GridView`/`ItemsControl`/`ItemsRepeater` (virtualisation via `ItemsStackPanel`), `ItemsPresenter`,
   selection modes, `ListViewItem` visual states.
2. `NavigationView` (the signature WinUI shell; pane display modes, adaptive width), `Frame`/`Page` navigation,
   `NavigationCacheMode`, back stack.
3. `ContentDialog`, `Flyout`/`MenuFlyout`/`CommandBar`, `Popup`, `ToolTip`, `TeachingTip`, `InfoBar`.
4. `TabView`, `TreeView` (WinUI item model), `Pivot`, `Expander`, `SplitView`, `NumberBox`, `AutoSuggestBox`,
   `CalendarView/CalendarDatePicker/DatePicker/TimePicker`, `ColorPicker`, `RatingControl`, `ScrollViewer` snap points.
5. Animations: `Storyboard`, `DoubleAnimation`, easing, connected animations (stub), `EntranceThemeTransition` and
   other theme transitions (basic only).
6. Selection/hover/pressed/focus visuals matching Fluent (rounded corners, accent colors, focus visual 2 px, reveal
   effects dropped in WinUI 3 so not needed).
- Gate per control: unit tests plus a Gallery page screenshot within tolerance; a control is "done" only with
  visual-state coverage.

### Phase 6 - Platform services and the long tail (ongoing)

- `Windows.Storage` (file/folder as plain IO; pickers via GTK file chooser), `ApplicationData` local settings,
  `Clipboard`, `DataTransfer`, drag and drop, `Launcher`, `Windows.System`, `ResourceLoader`, `AppWindow.TitleBar`
  customisation, `ExtendsContentIntoTitleBar`.
- Accessibility: map to the existing UI Automation layer (`AutomationProperties`, peers).
- Unsupported-API policy: unknown WinRT types fail at compile time with a clear message from the converter's
  analyser (preferred) rather than at runtime.

## Cross-cutting work

- Testing: keep the xUnit v3 / real-GTK-widget approach; new suites `Gtk4.WinUI.Tests`, `Gtk4.WinUI.MarkupCompiler.Tests`.
  Fidelity tests against reference captures as done for CRM. Full suite is the pre-merge gate; targeted batches in
  between, as the repo already does.
- CI: add the WinUI suites to `.github/workflows/build-and-test.yml` per OS; the macOS job keeps its existing
  non-gating status.
- Packaging: same strong-name key and versioning; `Gtk4.WinUI` package id; keep `Gtk4.Wpf` and `Gtk4.WinUI`
  installable side by side but not in the same project.
- Docs: a support matrix (type -> status), an "unsupported WinRT API" list, and a migration note per sample.

## Progress (living)

- **Phases 0 and 1 programme (three lanes run as three parallel workflows: a census, b runtime, c build tooling; each
  implement → Opus review → fix; merged b, c, a into `main` with no conflicts).**
- **Contract decisions:**
  - **SDK:** Microsoft.WindowsAppSDK 2.7.0 (latest stable; what `dotnet new winui` resolves with template package
    0.0.8-alpha, TFM net10.0-windows10.0.26100.0). The real `Microsoft.WinUI.dll` metadata of 2.7.0 is the conformance
    reference. 1.x apps (net8.0-windows10.0.19041.0, net6/net7) stay converter inputs.
  - **Assemblies:** `Gtk4.WinUI.Foundation` (netstandard2.0, no GTK: property system, `DispatcherQueue`, `Windows.*`
    value types), `Gtk4.WinUI.Xaml` (net10.0: `Microsoft.UI.Xaml.*` on internal WPF peers reached through
    `InternalsVisibleTo`; no public signature may mention WindowsBase, PresentationFramework or GtkSharp types, enforced
    by a purity test), `Gtk4.WinUI` (drop-in meta-package, no code), plus the WinUI front end inside
    `Gtk4.MarkupCompiler` and a WinUI mode in `Gtk4.Wpf.ProjectConverter`. No `Gtk4.Wpf.Core` extraction in phase 1.
  - **Framework selection:** the XAML namespace URI is shared with WPF, so the MSBuild property `Gtk4Framework` selects
    the generator (empty or WPF: unchanged; WinUI: new front end; anything else: GF002). The `Gtk4.WinUI` package props
    default it to WinUI; the converter does not write it into the csproj (a deliberate departure from "set by the
    converter"). In WinUI mode a fixed ordered `Microsoft.UI.Xaml.*` namespace list is used and `[XmlnsDefinition]` is
    ignored.
  - **Gate app:** the unmodified `dotnet new winui` template (a Window with MicaBackdrop, Grid, TitleBar, Frame
    navigating to a Page), wider than the plan's Window + Button + TextBlock.
- **Lane a - phase 0 census (merged):** `tools/WinUICensus` (binlog Csc replay, Roslyn symbol counts, XAML scan; 20
  tests) and `tools/WinUIReferenceCapture` (separate desktop, UI Automation, no focus). Result: 19 projects compiled
  (WinUI-Gallery @ 6da9e3a, 14 WindowsAppSDK-Samples @ 87e6982, 4 templates), 296 XAML files, 821 framework types,
  2874 members. Report: [docs/winui/phase0.md](../winui/phase0.md), [census.md](../winui/census.md),
  `docs/winui/census.json`, reference screenshots in `docs/winui/reference`.
  - **Review fixes:** WA-1 (census.json indented again, suite green), WA-2 (overrides and interface implementations of
    framework members are counted, for example `Application.OnLaunched`), WA-3 (missing reference images recorded as a
    gap), WA-4 (capture tool defaults to a separate desktop; `--user-desktop-unsafe` is explicit), WA-5 (`.gitignore`
    excepts the tool folders).
  - **Findings:** `x:Bind` is the dominant binding form (831 uses in 6 projects against 80 `Binding` uses in 5);
    `TemplateBinding` 155 uses in 11 projects; beyond the phase-1 contract hand-written code most often uses
    `WinRT.Interop.WindowNative` (12 projects), `NavigationView` (8 projects), `ToggleButton`/`CheckBox`/`RadioButton`,
    `ContentDialog`, `Image`/`BitmapImage`, `FrameworkElement.Tag`, `UIElement.XamlRoot`, `ElementTheme`, `Colors`,
    `Storyboard`/`VisualState`, `Setter`/`Style`/`ControlTemplate`. `Windows.Storage` is the only out-of-scope
    `Windows.*` family used widely enough to justify a small implementation. Total uses include generated code
    (WA-6: `NavigationView` has 31 hand-written uses of 719).
  - **Gaps:** no reference images for the 14 samples and 4 templates (only the hello app and 5 Gallery pages; the
    Gallery pages are from 2.6.6-experimental, which it pins); source-generator output is not run (8 projects have
    compile errors); no 1.x-era project is in the census (CsUnpackagedAppNotifications needs the Windows SDK
    10.0.19041.0 Platform.xml); the private-app slot is open; the hello background grey is not a pixel reference.
    One early capture with `SW_SHOWNOACTIVATE` on the user desktop took the foreground once; the method was replaced.
- **Lane b - runtime (merged):** `Gtk4.WinUI.Foundation` and `Gtk4.WinUI.Xaml`, with `InternalsVisibleTo` lines as the
  only change to WindowsBase and PresentationFramework. Covers `Application.Start` with the GLib loop, `Window`,
  `Frame`/`Page`, `Grid`, `StackPanel`, `Button`, `TextBlock`, `TitleBar`, resources, `XamlBindingHelper.ConvertValue`,
  OneTime/OneWay `Binding`, `AppWindow`, and the `GTK4_WINUI_SMOKE` / `GTK4_WINUI_SMOKE_SNAPSHOT` contract. A
  MetadataLoadContext conformance test against the 2.7.0 metadata caught 12 members that differed from the real
  projection (fixed).
  - **Review fixes:** WB-1 (`DispatcherQueue` captured at construction), WB-2 (`Application.UnhandledException` sees
    dispatcher exceptions), WB-3 (a `DataContext` binding resolves against the parent), WB-4 (`DataContext` inherited
    at the API level), WB-5 (a leading-slash image path is app-relative).
  - **Gaps:** `StackPanel.Padding`, `Grid.RowSpacing`/`ColumnSpacing` stored but not rendered; MicaBackdrop and
    `ExtendsContentIntoTitleBar` are no-ops (the native decoration stays, so the title strip is duplicated, a phase-2
    item); `AppWindow.Position` is always (0,0); TwoWay binding throws `NotSupportedException` naming phase 4; PresentationFramework layout
    invalidation needed two workarounds; open nits WB-6..WB-12 (peer defaults not pushed, `TryEnqueue` after loop end,
    `Exit()` before the loop, spacing of collapsed children, one-way `[ContentProperty]` check, solution folder
    placement, `Frame.Navigated` order).
- **Lane c - build tooling (merged):** the WinUI front end `WinUIXamlCodeGenerator` (goldens, Roslyn-compiled behaviour
  tests, task dispatch, GF002/GF003), converter `--framework WinUI`, the `Gtk4.WinUI` package (props, convert and
  content-copy targets), `Gtk4.WinUISample`, the Windows end-to-end test in `Gtk4.Integration.Tests` and
  `scripts/winui/hello-gate-linux.sh`.
  - **Review fixes:** WC-1 (rebased onto lane b, solution entries unified), WC-2 (Linux gate reports PARTIAL, exit 4,
    when the first build does not convert; `EnableWindowsTargeting` documented in `Gtk4.WinUI/README.md`), WC-3 (the
    package also ships an empty netstandard2.0 group so net6/net7 1.x apps restore it), WC-4 (the integration test
    uses a private `NUGET_PACKAGES` instead of purging the global folder), WC-5 (tests generate the template against
    the real Foundation/Xaml assemblies), WC-6 (a root `x:Name` sets `Name`), WC-7 (GF003 hint only when
    `Gtk4Framework` is empty).
  - **Gaps:** `x:Bind`, `x:Load`, `x:Phase`, `x:DeferLoadStrategy`, conditional XAML and types declared in the project
    itself (`local:`) are build errors in phase 1; `ThemeResource` is treated as `StaticResource`; the converter does not
    understand conditioned properties; the WPF converter suite now builds the WinUI projects (WC-11).
- **Integration (Windows):** the pristine template plus a `Gtk4.WinUI` reference converts on the first build (stops with
  the re-run message), builds with 0 warnings on the second and runs; `GTK4_WINUI_SMOKE=1` prints
  `GTK4-WINUI-SMOKE title="HelloWinUI" names=AppTitleBar,RootFrame,Greeting,ClickButton texts=Hello, WinUI on GTK!`
  and exits 0. The screenshot shows the native caption bar, the greeting and the button; the TitleBar renders as a small
  label plus a large empty bordered box (layout oddity, not fixed).
- **Integration (Linux):** Docker `mcr.microsoft.com/dotnet/sdk:10.0-noble` with libgtk-4 and Xvfb, through
  `scripts/winui/hello-gate-linux.sh` and `-p:EnableWindowsTargeting=true`: first build converted, second build 0
  warnings, the smoke line printed, "GATE PASSED" (rc 0). A Gtk-CRITICAL from `gtk_widget_set_accessible_role` (abstract
  role) is not fixed.
- **Gate results (phase 1 met on Windows and Linux):** `dotnet build Gtk4.Wpf.sln` 0 warnings, 0 errors. Windowsbase 326,
  MarkupCompiler 873 (1 skipped), WinUI.Foundation 45, WinUI.MarkupCompiler 90, WinUI.Tests 69, ProjectConverter 131,
  Wpf.Testing 110 (5 skipped), the WinUI integration test 1/1. PresentationFramework in batches: 7503 ran, 7498 passed,
  5 skipped, 0 failed (the single full run crashes the host locally, as known). One flake,
  `TextScrollingTests.ScrollToEnd_right_after_AppendText...`, passed on re-run. `WpfConversionBuildAndRunTests` hangs
  before and after this work (`DotnetCli.Run` waits unbounded on orphaned MSBuild nodes); it is not in CI. Follow-up:
  reuse the WinUI `BuildRunner` environment scrubbing and bounded wait in `DotnetCli`.
- **Known limits of this round:** no CI coverage (workflows and `Gtk4.Wpf.CrossPlatform.slnf` untouched); the template's
  `PublishTrimmed`/ReadyToRun stay after conversion (build and run only); stale same-version `Gtk4.*` packages in
  `~/.nuget/packages` can shadow fresh builds; the extract-versus-fork decision for `Gtk4.Wpf.Core` is deferred and
  needs the list of PresentationFramework internals lane b reached into; the Uno comparison (risk 4) and the private
  corpus app remain open for the phase-0 review.
- **Next (phase 2, ordered by the census):** `NavigationView`; the toggle controls (`ToggleButton`, `CheckBox`,
  `RadioButton`); `ContentDialog`, `Image`/`BitmapImage`, `XamlRoot`, `WindowNative` interop; `Style`/`Setter`/
  `ControlTemplate`/`VisualState`/`Storyboard` and `TemplateBinding`; `ThemeResource` and `ElementTheme`; user types in
  XAML (`local:`) and loose `ResourceDictionary` roots; `x:Bind` (the largest binding item, phase 3) and TwoWay
  binding; a GTK custom title bar for `TitleBar`; a small `Windows.Storage`.
- **Wave 1 (phases 2, 4 and 6; five parallel worktree lanes, each implement → Opus review → fix; merged into `main`
  in the order platform, layout, input, visuals, binding).** WinUI suites after the merge: Foundation 112,
  MarkupCompiler 115, WinUI 223 (from 45, 90 and 69). WPF gate unchanged: WindowsBase 326, MarkupCompiler 873
  (1 skipped), ProjectConverter 156, PresentationFramework 7481 passed and 9 skipped (one known flake,
  `TextScrollingTests`, passed on re-run). No lane changed PresentationFramework or WindowsBase.
  - **Layout (phase 2):**
    - **Done:** StackPanel `Padding`/`Spacing` rendered, with no spacing around collapsed children; Grid
      `RowSpacing`/`ColumnSpacing` via spacer tracks; Canvas; Border (sealed, `CornerRadius`, `Padding`); ScrollViewer
      (sealed; `ViewChanged` not routed from nested viewers; `ChangeView`); layout rounding on by default;
      `LayoutUpdated` with a null sender; `SizeChanged`, `Loaded`/`Unloaded`.
    - **Gaps:** `Viewbox` (the WPF peer does not scale), `RelativePanel`, `VariableSizedWrapGrid`; `MaxWidth`/`MaxHeight`
      on stretched elements; ScrollViewer zoom, snap points and inertia; `ActualOffset`/`ActualSize`; the
      `SetExtraMargin` leftovers in FrameworkElement.
  - **Input and window (phase 2):**
    - **Done:** pointer events with `PointerRoutedEventArgs`/`PointerPoint` and capture; `Tapped`/`DoubleTapped`/
      `RightTapped`; key events with `VirtualKey`, bubbling only; `KeyboardAccelerator`; focus (`Focus(FocusState)`,
      `FocusManager` Next/Previous).
    - **Done (window):** `Window` events; a GTK custom title bar for `ExtendsContentIntoTitleBar`/`SetTitleBar` (no more
      duplicated caption); `AppWindow` resize, move, presenters and `Closing`; flat `SystemBackdrop` fallbacks that
      follow the theme; `WindowNative.GetWindowHandle`.
    - **Gaps:**
      - Events: no routed-event statics, `AddHandler(handledEventsToo)`, `Holding`/`PointerCanceled` or key repeat
        (the engine `KeyEventArgs` has no `IsRepeat`).
      - Focus: spatial (XY) focus and `GettingFocus`/`LosingFocus`.
      - Window: the drag region is the whole caption strip; caption buttons have no Fluent states; `AppWindow.Position`
        only works on Windows.
  - **Visuals and theming (phase 2):**
    - **Done:** brushes; shapes; `Image`/`BitmapImage` (ms-appx, relative, file); TextBlock inlines; RichTextBlock;
      `FontIcon`/`SymbolIcon`; `ThemeDictionaries`/`MergedDictionaries`.
    - **Done (theming):** `{ThemeResource}` re-evaluated on theme change (`RequestedTheme` emitted last so handlers see
      the flip); `ElementTheme`/`RequestedTheme`/`ActualTheme`; `XamlControlsResources` with the Fluent colour and brush
      data (MIT attribution); text Foreground inherited from the themed window.
    - **Gaps:** `Source=` resource-dictionary files; `ThemeResource` in setters and dictionary entries; `Style`/`Setter`
      and the text styles; HighContrast selection; controls do not take theme colours yet; editing a brush in use does
      not repaint by itself; Composition left out (census: only `MicaKind`).
  - **Binding and markup (phase 4):**
    - **Done:** runtime TwoWay/OneWay/OneTime binding with `UpdateSourceTrigger`, `ElementName`, `RelativeSource`,
      indexers, converters (`string language`), `FallbackValue`/`TargetNullValue`; project types in XAML
      (`using:` xmlns).
    - **Done (x:Bind):** code generation with typed paths, OneTime default, OneWay/TwoWay tracking,
      `x:DefaultBindMode`, function bindings, `BindBack`, event binding and `Bindings.Update()`. Also `x:Uid` with
      `.resw` and both `ResourceLoader`s, and `x:Phase` accepted.
    - **Gaps:** `x:Load`/`x:DeferLoadStrategy` (still errors); `x:Bind` in `DataTemplate`/`x:DataType` (no
      DataTemplate yet); `CollectionViewSource`; LostFocus trigger (no TextBox); TemplatedParent (no templates);
      tracking through indexers; the converted-package path of an `x:Bind` app not run end to end.
  - **Platform services (phase 6):**
    - **Done:** `Windows.Storage` (`StorageFile`/`StorageFolder`, `FileIO`/`PathIO`, `ApplicationData` folders and
      settings) and the pickers over GTK file dialogs, both API families. Also `Clipboard`/`DataPackage` text,
      `Launcher`, `Package.Current`, `AutomationProperties` (Name, AutomationId, HelpText, LabeledBy).
    - **Done (unsupported APIs):** the `GTK4WINUI001` check of unsupported WinRT namespaces, run by the package targets;
      the list is in [docs/winui/unsupported-apis.md](../winui/unsupported-apis.md).
    - **Gaps:** pickers open unparented until the resolver is wired to window handles; the real GTK launch, dialog and
      clipboard paths are compile-checked only; no `IBuffer`/`DataReader` streams; `AccessibilityView` and automation
      peers; `DeploymentManager` listed as unsupported, not shimmed.
  - **Merge fixes:**
    - The window background now has one owner: a set `SystemBackdrop`, else the theme surface.
    - `Windows.UI`/`Windows.Foundation` references inside `Microsoft.UI.Xaml` code are `global::`-qualified, because
      the new `Microsoft.Windows.*` namespaces captured them.
    - The binding lane's attribute handling and the theming lane's attribute order are combined in the WinUI generator.
    - Duplicate `RealFoundationDir` removed.
    - `Net4x.CleanCache` (added to `Directory.Build.props` on `main`) was a dependency of every package; it is now
      `PrivateAssets="all"`.
  - **Next (wave 2):** phase 3 (`Style`/`Setter`, `ControlTemplate`/`ContentPresenter`/`TemplateBinding`,
    `VisualStateManager` fed from real input, Fluent default styles for the basic input controls), then phase 5
    (items controls and `DataTemplate`, which unblocks `x:Bind` in templates, `NavigationView`, dialogs and flyouts,
    the rest of the Fluent set, ordered by the census).
- **Wave 2 (phase 3 and most of phase 5; five lanes, same loop; merged by an Opus integration step).**
  - **Results:** WinUI suites now Foundation 112, MarkupCompiler 138, WinUI 487. WPF gate unchanged: WindowsBase 326,
    MarkupCompiler 876 (1 skipped), ProjectConverter 156, PresentationFramework 7498 passed and 9 skipped (the known
    `TextScrollingTests` flake passed on re-run). No lane changed PresentationFramework or WindowsBase.
  - **Styling engine (phase 3):**
    - `Style`/`Setter`/`BasedOn` and implicit styles, with a style layer under local values (bindings included).
    - `ControlTemplate`, template factories and `OnApplyTemplate`/`GetTemplateChild`, `ContentPresenter`
      (`ContentTemplate`/`Selector`), `TemplateBinding` and `RelativeSource TemplatedParent`.
    - `VisualStateManager` with per-group transitions, states fed by real pointer, press and enable tracking, and
      `StateTrigger`/`AdaptiveTrigger` on any root.
    - `Storyboard` with double, colour and point animations, key frames and easing; compiler support for all of
      these.
  - **Basic input controls:**
    - Toggle, check and radio buttons; `TextBox` (LostFocus trigger) and `PasswordBox`; `ComboBox`; `Slider`;
      progress bar and ring; `ToggleSwitch`; `HyperlinkButton`; `RepeatButton`; `NumberBox`; button commands;
      accelerator defaults.
    - The Fluent look comes from theme resources in separate files; it yields to style setters and visual-state
      values.
  - **Items:** `ItemsControl` with incremental collection changes, `DataTemplate` and selectors on the shared
    `FrameworkTemplate`, `ItemsPanelTemplate`, `ListView`/`GridView` selection modes and item click, `{x:Bind}` inside
    `DataTemplate` with `x:DataType` (closes the wave-1 gap).
  - **Navigation:** `NavigationView` (pane modes with adaptive thresholds, menu and footer items, settings, back,
    hierarchy), `Frame`/`Page` in the WinUI event order (closes WB-12) with back and forward stacks and cache modes,
    `SplitView`, `Expander`, `InfoBar`.
  - **Overlays:** `XamlRoot`, `Popup`, `ContentDialog` (`ShowAsync`, deferral, one at a time), `Flyout`/`MenuFlyout` and
    submenus, `ContextFlyout`, `CommandBar` with overflow, `ToolTip`.
  - **Merge:** styling's `FrameworkTemplate.TreeFactory` is the single template base; one `PresentContent` path for
    content, honouring `ContentTemplate`; template trees are logical children, so bindings, theme and focus reach
    template parts.
  - **Main gaps:**
    - Look and visual states: Fluent default `ControlTemplate`s for the stock controls (the look is still
      code-applied); item pointer and selection visuals.
    - Not yet implemented: `TabView`, `MenuBar`, `TeachingTip`, `AppBarToggleButton`, `ItemsRepeater`,
      `CollectionViewSource` and grouping; date and time pickers, `ColorPicker`, `AutoSuggestBox`, `TreeView`, `Pivot`.
    - Markup and styling: `x:Load`; `{x:Bind}` in `ControlTemplate`; `ThemeResource` resolved once in setters;
      transitions and theme animations.
    - Interaction: keyboard navigation and focus trapping in menus, dialogs and lists; virtualisation.

## Risks and open questions

1. Reuse vs rewrite: how much of `Gtk4.PresentationFramework` can be genuinely shared. Risk of a long extraction that
   destabilises WPF. Mitigation: extract only on demand; WPF suite green at each commit; decide at the end of phase 1
   whether to continue extracting or fork-and-diverge for the elements layer.
2. `x:Bind` and compiled-markup fidelity - needs full typed C# expression handling in the compiler; large and
   error-prone. Mitigation: build on Roslyn symbols available at compile time, start with property paths.
3. Fluent look: WinUI 3 templates are large and rely on Composition effects (acrylic, Mica, shadows, reveal). Expect
   documented visual differences (flat fallbacks); gate on layout, state and colour, not on effects.
4. Overlap and competition: Uno Platform already runs WinUI XAML on Skia/GTK. Before committing, decide the
   differentiator (WPF and WinUI from one GTK 4 engine, native GTK widgets, same converter workflow) and run the phase
   0 corpus through Uno once as a feasibility and effort benchmark.
5. Licensing of the reference material: default Fluent styles (generic.xaml) are MIT in the WinUI repo; copying them is
   permitted with attribution, but verify per file before vendoring.
6. WinRT surface creep: users' apps call `Windows.*` APIs freely. The census in phase 0 decides what is in scope; the
   rest must fail loudly at conversion time.
7. Threading model: WinUI is STA with a `DispatcherQueue`; the macOS main-thread constraint already handled for WPF
   applies unchanged.
8. Effort: rough total 6-9 person-months to a credible Gallery subset, more for parity. These figures are estimates,
   not measurements; the census in phase 0 should replace them.

## First concrete steps (next two weeks)

1. Phase 0 census tool and corpus selection; record the Windows App SDK version.
2. Prototype: hello-world WinUI window through a throwaway `Gtk4.WinUI` containing only `Window`, `Button`,
   `TextBlock`, `StackPanel`, `Application`, to prove the compiler framework-selection switch and the generated
   `Program.Main`.
3. Write the extraction list for `Gtk4.Wpf.Core` from the current `Gtk4.PresentationFramework` file inventory and decide
   share-vs-fork per area.
4. Review this plan, and settle the architecture decision (separate layer sharing a core) before any extraction.
