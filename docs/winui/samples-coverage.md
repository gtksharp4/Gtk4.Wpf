# WinUI corpus coverage

The WinUI counterpart of [`docs/samples-coverage.md`](../samples-coverage.md): the census corpus converted, built and
run, unmodified, through the `Gtk4.WinUI` package. It is the backlog for the next rounds. Per-project results are in
[`samples-coverage.json`](samples-coverage.json).

Measured 2026-12-03 on `winui/m1-corpus` at `26af4782dd48a697fa7ada9784a6a3c5bc91b965` (main `ced84284c` plus the
fixes listed under "Fixed in this round"). Package: `Gtk4.WinUI 1.0.0.26337` from a pinned snapshot of the repo feed.

## Corpus and method

- **20 projects**, the list in `tools/WinUICensus/corpus.json`: the census compiled 19 of them; the 20th,
  `CsUnpackagedAppNotifications`, needs Windows SDK 19041 for the real build and is measured here too.
  - `WinUI-Gallery` @ `6da9e3a` and `WindowsAppSDK-Samples` @ `87e6982`: git submodules under `samples/`
    (`git submodule update --init --checkout samples/WinUI-Gallery samples/WindowsAppSDK-Samples`; `git config core.longpaths true`
    on Windows).
  - Four `dotnet new` templates (`winui`, `winui-navview`, `winui-mvvm`, `winui-tabview`, package 0.0.8-alpha). Not pinned in
    git; `dotnet new` runs only on Windows.
- **Per project**: copy to a short path (`C:\wc\<n>`), add the `Gtk4.WinUI` package reference (with a `PackageVersion` under
  central package management), run the two-build conversion (build 1 converts and stops with exit 10, build 2
  compiles), then run the output with `GTK4_WINUI_SMOKE=1`.
- **Private package cache** (`NUGET_PACKAGES`) and a per-run snapshot of the feed: a repacked layer keeps its version, so a shared cache would
  shadow fresh builds. The developer's cache is a read-only feed for third-party packages only (source mapping keeps `Gtk4.*`
  on the repo feed).
- **No focus stolen**: on Windows a GDK window cannot be hidden, so the default run mode executes the Windows-built output
  under Xvfb inside a Linux container (`gtk4winui-smoke` image, `GDK_BACKEND=x11`); nothing appears on the desktop.
  `-RunMode Local` maps real windows. `GTK4_WINUI_SMOKE=1`: once the first window is mapped and laid out the app prints
  one `GTK4-WINUI-SMOKE title=... names=... texts=...` line and exits (`GTK4-WINUI-SMOKE timeout`, exit 3 after 20 s);
  `GTK4_WINUI_SMOKE_SNAPSHOT=<png>` also saves the window rendered offscreen.
- **Commands**: `scripts/winui/measure-corpus.ps1 [-Pack] [-Only name,...] [-RunMode Docker|Local|None]` (Windows) and
  `scripts/winui/measure-corpus.sh [--docker] [name ...]` (Linux; templates need `TEMPLATES_DIR`). `-Pack` builds the seven
  packages in the order that works (converter first: the package's `tools/` glob is read at evaluation; `Gtk4.PresentationFramework` last:
  building `Gtk4.WinUI` deletes its package).
- **Reading the numbers**: the XAML compiler stops at the first error of each file and the C# compiler lists everything, so
  the first wall of a project hides the walls behind it. The API-demand table below counts what the batch saw; "behind
  the wall" rows come from compiling the pages one by one in process (see "In-process sample tests").

## Headline

**20 of 20 projects convert, 5 build, 4 run** (smoke line with the window tree): the four templates.

| | Before this round | After |
|---|---|---|
| Converted | 20/20 | 20/20 |
| Built | 2/20 (`template-winui`, `template-winui-mvvm`) | 5/20 (+ `template-winui-navview`, `template-winui-tabview`, `SelfContainedDeployment`) |
| Smoke-run | `template-winui-mvvm` crashed at startup (`TitleTextBlockStyle` missing); the other run was not measurable (harness fault, fixed) | 4/20: all four templates |

The only built non-template, `SelfContainedDeployment`, crashes (the same on Linux: `scripts/winui/measure-corpus.sh --docker` converts and builds it natively there and hits the same call) at its first Win32 call
(`DllNotFoundException: USER32.dll`: its `MainWindow` calls CsWin32 P/Invokes). On Windows it would go on to the next wall: the project's `Styles.xaml` dictionary (table row 1).

| Project | Converted | Built | Smoke run | First wall |
|---|---|---|---|---|
| WinUI-Gallery | yes | no | not-run | NU1202: Package ColorCode.WinUI 2.0.15 is not compatible with net10.0 (.NETCoreApp,Version=v10.0). Package ColorCode.WinUI 2.0.15 supports: ... |
| WASDK-Samples-Windowing | yes | no | not-run | XAML: The property 'InputScope' was not found on 'TextBox'. (line 34) (WindowBasicsPage.xaml) |
| WASDK-Samples-Input | yes | no | not-run | XAML: The property 'AllowFocusOnInteraction' was not found on 'StackPanel'. (line 12) (KeyboardShortcutManager.xaml) |
| WASDK-Samples-FocusVisualsSample | yes | no | not-run | XAML: 'BorderBrush' on 'Grid' is not a dependency property and cannot be bound. (line 32) (Scenarios\CustomFocusVisualsPage.xaml) |
| WASDK-Samples-CustomMediaTransportControls | yes | no | not-run | XAML: The type 'MediaPlayerElement' was not found in Microsoft.UI.Xaml, Microsoft.UI.Xaml.Controls, Primitives, Microsoft.UI.Xaml.Media, Mic... |
| WASDK-Samples-PrintingSample | yes | no | not-run | XAML: The type 'RichTextBlockOverflow' was not found in Microsoft.UI.Xaml, Microsoft.UI.Xaml.Controls, Primitives, Microsoft.UI.Xaml.Media, ... |
| WASDK-Samples-PhotoEditor | yes | no | not-run | NETSDK1022: Duplicate 'Page' items were included. The .NET SDK includes 'Page' items from your project directory by default. You can either ... |
| WASDK-Samples-DeploymentManagerSample | yes | no | not-run | CS0234: The type or namespace name 'WindowsAppRuntime' does not exist in the namespace 'Microsoft.Windows.ApplicationModel' (are you missing... |
| WASDK-Samples-SelfContainedDeployment | yes | yes | crash | Unhandled exception. System.DllNotFoundException: Unable to load shared library 'USER32.dll' or one of its dependencies. In order to help di... |
| WASDK-Samples-winui_desktop_packaged_app | yes | no | not-run | NU1201: Project ClassLibrary is not compatible with net10.0 (.NETCoreApp,Version=v10.0). Project ClassLibrary supports: net8.0-windows10.0.1... |
| WASDK-Samples-CsWinUiDesktopActivation | yes | no | not-run | CS0234: The type or namespace name 'AppLifecycle' does not exist in the namespace 'Microsoft.Windows' (are you missing an assembly reference... |
| WASDK-Samples-CsUnpackagedAppNotifications | yes | no | not-run | CS0234: The type or namespace name 'AppLifecycle' does not exist in the namespace 'Microsoft.Windows' (are you missing an assembly reference... |
| WASDK-Samples-TestOAuthCSharp | yes | no | not-run | CS0234: The type or namespace name 'WindowsRuntime' does not exist in the namespace 'System.Runtime.InteropServices' (are you missing an ass... |
| WASDK-Samples-WindowsMLSample | yes | no | not-run | CS0234: The type or namespace name 'Media' does not exist in the namespace 'Microsoft.UI.Xaml' (are you missing an assembly reference?) (Sam... |
| WASDK-Samples-CameraCaptureUI | yes | no | not-run | XAML: The type 'MediaPlayerElement' was not found in Microsoft.UI.Xaml, Microsoft.UI.Xaml.Controls, Primitives, Microsoft.UI.Xaml.Media, Mic... |
| WASDK-Samples-FilePickersAppSinglePackaged | yes | no | not-run | XAML: 'BorderBrush' is not a property of 'StackPanel'. (line 19) (App.xaml) |
| template-winui | yes | yes | smoke | none |
| template-winui-navview | yes | yes | smoke | none |
| template-winui-mvvm | yes | yes | smoke | none |
| template-winui-tabview | yes | yes | smoke | none |

## Corpus round 1 of maturity wave 2 (branch `winui/m2-corpus`)

Measured 2026-12-03 at `b28aae99f` (package `Gtk4.WinUI 1.0.0.26337`, same method). **20 of 20 convert, 6 build, 5 run**
(was 5 and 4): `WASDK-Samples-FilePickersAppSinglePackaged` is new (builds, smoke run shows its window tree). Every other
project moved to a later wall: the first wall of none of them is `ResourceDictionary Source=` any more.

| Project | First wall before | First wall now |
|---|---|---|
| WinUI-Gallery | NU1202 `ColorCode.WinUI` (restore) | XAML: `TabularControlsResources` (`Microsoft.UI.Xaml.Controls.Tabular`), then 188 XAML errors (row 6 types: `SplitButton`, `ItemsRepeater`, ...) |
| Windowing | `TextBox.InputScope` | `ListBox` |
| Input | `StackPanel.AllowFocusOnInteraction` | `UIElement.RenderTransformOrigin` on `Ellipse` (no render transforms yet) |
| FocusVisualsSample | `Grid.BorderBrush` | `Control.IsTemplateFocusTarget` (attached) |
| PrintingSample | `RichTextBlockOverflow` | the same |
| PhotoEditor | NETSDK1022 (`Microsoft.Graphics.Win2D`) | `Thumb` (after conditional XAML and the Win2D package were handled) |
| FilePickersAppSinglePackaged | `StackPanel.BorderBrush`, then the JSON text value, then `System.Runtime.InteropServices.WindowsRuntime` | **builds and runs** |
| WindowsMLSample | CS0246 `Application` (no TargetFramework) | CS0234 `Microsoft.ML` / `Windows.AI` (ONNX runtime packages: not a layer gap) |
| winui_desktop_packaged_app | NU1201 (ProjectReference) | CS0234 `Microsoft.Windows.ApplicationModel.Resources` in `ClassLibrary` (the sibling is now converted) |
| TestOAuthCSharp | `System.Runtime.InteropServices.WindowsRuntime` | `Microsoft.Security.Authentication.OAuth` (still `Microsoft.Windows.AppLifecycle`) |
| CustomMediaTransportControls, CameraCaptureUI | `MediaPlayerElement` | the same |
| DeploymentManager, CsWinUiDesktopActivation, CsUnpackagedAppNotifications | Windows App SDK namespaces | the same (documented unsupported) |
| SelfContainedDeployment | built, crash `USER32.dll` | built; its `Styles.xaml` now loads, the crash is the same CsWin32 call |

What was done, each with failing-first tests:

| Item | Change |
|---|---|
| 1 `ResourceDictionary Source=` | The markup compiler compiles every XAML dictionary some `Source` refers to (`ms-appx:///` and relative paths, resolved against the file) into a class registered through `AssemblyMetadata`, and merges it. `ResourceDictionary.Source` set in code loads the same class at run time. An unresolvable `Source` (not a Page of the project, another scheme, outside the project) is a build error; `ms-appx:///Microsoft.UI.Xaml/...` framework dictionaries (`DensityStyles/Compact.xaml`) are noted, not merged. |
| 2 converter | A WinUI project with no `TargetFramework` gets `net10.0`; a sibling that references the Windows App SDK package (no `UseWinUI`) is converted like a `UseWinUI` one; third-party WinUI library packages (`CommunityToolkit.WinUI.*`, `Microsoft.Xaml.Behaviors.WinUI.*`, `Microsoft.Graphics.Win2D`, `ColorCode.WinUI`, `WinUIEx`, `Microsoft.Windows.AI.MachineLearning`) are removed with an explaining comment and their namespaces are `GTK4WINUI001` (decision: report, do not stub: they bind the real Windows App SDK). `Gtk4.WinUI.targets` declares the empty `System.Runtime.InteropServices.WindowsRuntime` namespace so the templates' unused using compiles. |
| 3 panel borders | `BorderBrush`, `BorderThickness`, `CornerRadius` on `Grid` and `StackPanel` (painted as inset shadows and a radius, the layout reserves the thickness like padding). Known limit, as for `Padding`: an explicit size on a `StackPanel` with padding or a border is the border-box size of the GTK widget, so the content box is smaller by the inset. |
| 4 next blockers | Conditional XAML (`IsApiContractPresent`, `IsTypePresent`, `IsPropertyPresent` and their `Not` forms; the Universal contract is reported present up to 19), text values with leading white space and a brace are literal (`Text=' { "a": 1 } '`), `TextBox.InputScope` (stored), `FrameworkElement.AllowFocusOnInteraction` (the widget's focus-on-click) and `AllowFocusWhenDisabled` (stored), `AutomationProperties.HeadingLevel`, `ContentPresenter.TextWrapping` and `Paragraph.TextIndent` (stored). |
| Row 6 re-check | `AutomationProperties.LiveSetting` exists (round 1); `HeadingLevel` was missing and is added. |

In-process sample tests added: `DictionarySourceSampleTests` (SelfContainedDeployment `App.xaml` merging `Styles.xaml`
through `Source`, and `Source` set in code) and `FilePickersSampleTests` (the newly building project: `App.xaml` style with
a panel border, the literal JSON text, the System.Text.Json source generator run in process).

## Since this measurement

Not re-measured. Later commits implemented `UIElement.RenderTransformOrigin` (9cc2ec44e; the Input sample's first wall in
the round-1 table above), value-type object elements, `RadialGradientBrush` stops as children and property elements of
project-declared controls (9cc2ec44e), and generic.xaml `Default*Style` keys, a real HWND from `WindowNative`, window
`Width`/`Height` changes, an untemplated `UserControl` stretch and `ContentPresenter` fallback content (013f33fa5).
`RenderTransform` itself and the Windows App SDK namespaces are still unsupported ([unsupported-apis.md](unsupported-apis.md);
per-type status in [support-matrix.md](support-matrix.md)).

## API-demand table (round 1 of wave 1; rows 1, 3, 5 and part of 6 are done, see above)

What stops the most projects, ranked. "Direct" = the first wall in the batch above; "behind a wall" = found by compiling
the pages one by one in process or by reading the build logs.

| # | Missing | Projects | Where it bites | Notes |
|---|---|---|---|---|
| 1 | `<ResourceDictionary Source="ms-appx:///X.xaml">` (XAML dictionaries of the project) | **9** of 16 source projects: Gallery (2 files), Windowing, Input, FocusVisuals, Printing, DeploymentManager, SelfContainedDeployment, CsUnpackagedAppNotifications, CameraCaptureUI | runtime: `Cannot find a Resource with the Name/Key ...` when the first page loads | **Not a build error**: `ResourceDictionary.Source` is only stored, the dictionary file is never compiled or loaded. Hides behind the build wall in every one of those projects. Design: the markup compiler emits a class per dictionary file (root `ResourceDictionary` without `x:Class`) and registers it by project-relative path; the `Source` setter merges it. |
| 2 | Windows App SDK non-UI namespaces: `Microsoft.Windows.AppLifecycle` (3), `Microsoft.Windows.ApplicationModel.WindowsAppRuntime` (DeploymentManager; used by 11 projects' generated `App` code per the census), `Microsoft.Windows.AppNotifications`, `Microsoft.Security.Authentication.OAuth`, `Microsoft.UI.Xaml.Printing`/`Windows.Graphics.Printing`, `System.Runtime.InteropServices.WindowsRuntime` (3: OAuth, Windowing, Printing) | 6 direct | build (CS0234/CS0246) | Listed as unsupported in `unsupported-apis.md`; the `GTK4WINUI001` check reports the namespaces before the compiler does. `AppLifecycle` (activation, instancing) is the first one worth a real implementation. |
| 3 | Panel border and padding: `Grid`/`StackPanel` `BorderBrush`, `BorderThickness`, `CornerRadius` (and `{TemplateBinding BorderBrush}` on a Grid) | FocusVisuals, FilePickers; Gallery pages (5 `Grid.BorderBrush`) | XAML compile | `Grid.Padding` was added this round; the border needs a peer that draws it (a `Border` wrapper around the panel or an `OnRender` override). |
| 4 | `MediaPlayerElement` (and `MediaTransportControls`) | CustomMediaTransportControls, CameraCaptureUI | XAML compile | Needs a media backend decision (GStreamer through GTK 4's `GtkMediaFile`). |
| 5 | Converter gaps: a csproj without `<TargetFramework>` (WindowsML: the framework comes from the SDK, the converted project then compiles against no layer assembly: `CS0246: Application`), a `ProjectReference` to a `net8.0-windows` class library (`NU1201`, winui_desktop_packaged_app), WinUI libraries from NuGet that pull the Windows App SDK targets back in (`Microsoft.Graphics.Win2D` -> `NETSDK1022`, PhotoEditor) or ship Windows-only assets (`ColorCode.WinUI` -> `NU1202`, Gallery) | 4 | restore/build | Converter work: insert `net10.0` when missing, convert referenced projects, list known WinUI-library packages as unsupported (GTK4WINUI001-style). |
| 6 | Smaller members: `TextBox.InputScope` (Windowing), `FrameworkElement.AllowFocusOnInteraction` (Input), `UIElement.RenderTransformOrigin` on `Ellipse` (Input), `AutomationProperties.LiveSetting`/`HeadingLevel` (Input; 3 Gallery pages), `ListBox` (Windowing), `RelativePanel`, `RichTextBlockOverflow` + `RichTextBlock.OverflowContentTarget` (Printing), `NavigationView.IsTitleBarAutoPaddingEnabled`, `SplitButton`, `FlyoutPresenter`, `ItemsRepeater`, `ItemContainer`, `WrapGrid`, `CommandBarFlyout`, `XamlUICommand`, `SystemBackdropElement`, `TabView.ExternalTornOutTabsDropped` (Gallery) | 1 each | XAML compile | Each is one wall in front of the next; cheapest first: the three `Automation`/`UIElement` properties. |
| 7 | Windows-only P/Invoke in app code (`CsWin32`: `Windows.Win32.*`, `USER32.dll`) | SelfContainedDeployment (runs into it), Windowing | run (the container) / build (no source generator) | App code, not a layer gap; the user32 calls work only on Windows. A Windows-hosted run (`-RunMode Local`) is needed to see the wall behind it. |

Gallery behind its restore wall (pages compiled one by one with their code-behind, 187 pages; the Gallery's own
`ControlExample`, `SampleCodePresenter`, `ItemsPageBase` controls are not part of that compile, so their 130-odd
property and content-property errors are an artefact of the isolation, not layer gaps): 13 compile, the rest
split between those controls and the members of table row 3 and 6.

## Crash causes

| Project | Crash | Cause | Layer or app |
|---|---|---|---|
| SelfContainedDeployment | `DllNotFoundException: USER32.dll` in `MainWindow..ctor` | CsWin32 P/Invoke (`GetDpiForWindow`, `SetWindowPos`, ...) on the Linux container | app (Windows-only code) |
| (fixed) template-winui-mvvm | `XamlParseException: Cannot find a Resource ... TitleTextBlockStyle` | the generic.xaml text styles were missing | layer, fixed |
| (fixed) template-winui-navview | `NullReferenceException` in `NavView_SelectionChanged` during `InitializeComponent` | a declared `IsSelected` item raised `SelectionChanged` before the page had built its `Frame` | layer, fixed |

No hang and no native abort remain in the corpus.

## Fixed in this round

Each with failing-first tests; the corpus counts above are after them.

| Fix | Unblocked |
|---|---|
| `Grid RowDefinitions="*,Auto"` / `ColumnDefinitions` attributes (the WinUI 1.6+ shorthand) | 6 projects' first wall (every `SettingsPage`/`MainPage`) |
| Enum object elements (`<ElementTheme>Light</ElementTheme>`) | 4 projects' `SettingsPage` |
| `TitleTextBlockStyle`, `BodyTextBlockStyle`, ... (12 keyed styles of generic.xaml, in `XamlControlsResources` and found by an `Application` without it) | `template-winui-mvvm`; every page using the type ramp |
| `Control.FontFamily`, `Control.UseSystemFocusVisuals` | FocusVisuals, Printing |
| `Grid.Padding` (track-based, composes with row/column spacing) | `template-winui-navview`, `template-winui-tabview` |
| `x:Double` resources were boxed as `int` (`(double)` cast fails later) | Gallery `SamplePage3` and every `x:Double` resource with an integer value |
| `NavigationView`: a declared selection raises `SelectionChanged` once loaded | `template-winui-navview` run |

## In-process sample tests

`Gtk4.WinUI.Tests/Samples/`: the corpus pages are compiled unmodified (markup compiler, then Roslyn against the real layer
runtime) and shown in a real window inside an `Application`; they skip when the submodule is absent.

- `PrintingSampleTests` (WindowsAppSDK-Samples `Printing/cs-winui`): `MainWindow` and `PreviewUnavailable` (4 tests).
- `GallerySampleTests` (WinUI-Gallery): `TemperatureConverterControl` (a `{x:Bind HasText(InputTextBox.Text)}` function
  binding, typing, a click), `SampleSettingsPage`, `SamplePage3` (2*,*,* grid with row spans), `TabContentSampleControl`
  (`{Binding}` and `x:Bind ControlToggle.IsOn`), `ContentDialogContent` (6 tests).

Other pages that need project siblings (a `ControlExample`, `SampleConfig`, `MainPage`) or a dictionary of row 1 stay out
until those exist.

## Next rounds (ordered)

1. ~~`ResourceDictionary.Source` (table row 1)~~: done in wave 2 round 1.
2. ~~Converter: `net10.0` when missing, referenced projects, WinUI-library packages~~: done in wave 2 round 1.
3. ~~`Panel` border (`BorderBrush`, `BorderThickness`, `CornerRadius` on `Grid`/`StackPanel`)~~: done in wave 2 round 1.
4. `Microsoft.Windows.AppLifecycle` (activation/instancing: 3 projects).
5. The row 6 members, cheapest first; re-measure after each batch (`measure-corpus.ps1`), the walls behind the first one only
   show up then.
6. A Windows-hosted run of the built projects (`-RunMode Local`) for the walls behind Win32 calls.
7. Gallery: its own controls compiled project-wide, once it restores (`ColorCode.WinUI`).

## Reproducing

```powershell
git submodule update --init --checkout samples/WinUI-Gallery samples/WindowsAppSDK-Samples
pwsh scripts/winui/measure-corpus.ps1 -Pack                    # all 20, packs the layer first, runs under Xvfb in Docker
pwsh scripts/winui/measure-corpus.ps1 -Only template-winui     # one project
```

```bash
scripts/winui/measure-corpus.sh --docker WASDK-Samples-SelfContainedDeployment    # Linux counterpart (templates: TEMPLATES_DIR)
```

See also: [unsupported-apis.md](unsupported-apis.md), [support-matrix.md](support-matrix.md), [census.md](census.md),
[fidelity.md](fidelity.md), [phase0.md](phase0.md), the plan [winui3-on-gtk4.md](../plans/winui3-on-gtk4.md) and the
[documentation index](../ReadMe.md).
