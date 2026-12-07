# WinUI on GTK 4, phase 0: SDK, corpus, API census, Windows reference

Phase 0 of `docs/plans/winui3-on-gtk4.md`. Everything here was produced on Windows 11 (26300), .NET SDK 10.0.404,
100% display scale, Light theme. Reproduction commands are exact.

## 1. SDK version

**Microsoft.WindowsAppSDK 2.7.0** (nuget.org lists it as published 2026-11-17). 2.7.1 is experimental only.
It still exposes the WinUI 3 `Microsoft.UI.Xaml` API, as `Microsoft.WinUI.dll` in
`Microsoft.WindowsAppSDK.WinUI 2.7.0`, `lib/net6.0-windows10.0.17763.0`.

Why this version:

1. It is what `dotnet new winui` resolves today. The installed template package is
   `Microsoft.WindowsAppSDK.WinUI.CSharp.Templates 0.0.8-alpha`; it pins `Microsoft.WindowsAppSDK 2.7.0`,
   `Microsoft.Windows.SDK.BuildTools 10.0.28000.3231`, `Microsoft.Windows.SDK.BuildTools.WinApp 0.8.0` (Packaged) or
   `Microsoft.Windows.SDK.BuildTools.MSIX 1.7.261201100` (Unpackaged). TFM `net10.0-windows10.0.26100.0`,
   `TargetPlatformMinVersion 10.0.17763.0`.
2. The 2.7.0 runtime (`Microsoft.WindowsAppRuntime.2 2.7.0.0`) is installed on the build machine.
3. Verified: `dotnet new winui -n HelloRef -tfm net10.0 --packaging Unpackaged` restores and
   `dotnet build -p:Platform=x64` succeeds with 0 warnings and 0 errors.
4. The real projection metadata (signatures, enum values, `ContentProperty` attributes) was dumped with a
   `MetadataLoadContext` tool and is the conformance reference for the layer.

Metadata used by the census (NuGet cache, `~/.nuget/packages`):

| Assembly | Package and path |
|---|---|
| `Microsoft.WinUI.dll` | `microsoft.windowsappsdk.winui/2.7.0/lib/net6.0-windows10.0.17763.0` |
| `Microsoft.InteractiveExperiences.Projection.dll` (Dispatching, Windowing, Colors, MicaKind) | `microsoft.windowsappsdk.interactiveexperiences/2.7.0/lib/net6.0-windows10.0.18362.0` |
| `Microsoft.Windows.*.Projection.dll` | `microsoft.windowsappsdk.foundation/2.7.0` and the other `microsoft.windowsappsdk.*` 2.7.0 packages |
| `Microsoft.Windows.SDK.NET.dll`, `WinRT.Runtime.dll` | `microsoft.windows.sdk.net.ref/10.0.26100.87/lib/net9.0` |

Caveat: 1.x-era apps (`net8.0-windows10.0.19041.0`) are also converter inputs. Their API differences (for example
`TitleBar` exists only from 1.7) show up in the census only through the corpus projects that pin older SDKs.

## 2. Corpus

The plan's Windows-universal-samples are UWP, so `WindowsAppSDK-Samples` replaces them. The `dotnet new` templates
replace Template Studio. The private-app slot is open (ask the user later).

Pinned revisions and checkout (Windows needs `core.longpaths`; a plain shallow clone of WindowsAppSDK-Samples
fails to check out some files without it):

```powershell
git init WinUI-Gallery; cd WinUI-Gallery; git config core.longpaths true
git remote add origin https://github.com/microsoft/WinUI-Gallery
git fetch --depth 1 origin 6da9e3ab57e4bdfd00082d47b151ac96b5d7ce9a; git checkout FETCH_HEAD
# same for https://github.com/microsoft/WindowsAppSDK-Samples at 87e6982b5fad443a2918430b6802456efda7926b
```

Templates (package 0.0.8-alpha):

```powershell
foreach ($t in 'winui','winui-navview','winui-mvvm','winui-tabview') {
  dotnet new $t -n Tpl_$($t -replace '-','_') -o Tpl_$($t -replace '-','_') -tfm net10.0 --packaging Unpackaged --no-update-check }
```

Build environment: the corpus root is mapped to a short drive (`subst W: <dir>`, the XAML compiler fails above 260
characters), and `<root>\corpus\global.json` pins SDK 10.0.100 (`rollForward latestFeature`) so a preview SDK is not
used. `-p:RestoreAdditionalProjectSources=https://api.nuget.org/v3/index.json` is added where the project's own
`nuget.config` clears nuget.org. `tools/WinUICensus/corpus.json` holds the argument list of every project.

| Project (name in census) | Repository, revision | Builds with the real SDK on Windows | Command (after `dotnet build <csproj>`) |
|---|---|---|---|
| `WinUI-Gallery` (`WinUIGallery/WinUIGallery.csproj`) | WinUI-Gallery @ 6da9e3a | yes, 0 errors; pins Windows App SDK 2.6.6-experimental | `-c Release -p:Platform=x64 -p:Packaged=false -p:EnableDynamicPlatformResolution=true -p:SamplesTargetFrameworkMoniker=net10.0-windows10.0.26100.0 -p:WindowsSdkTargetPlatformVersion=10.0.26100.0` |
| WASDK-Samples: `Windowing`, `Input`, `FocusVisualsSample`, `CustomMediaTransportControls`, `PrintingSample`, `PhotoEditor`, `DeploymentManagerSample`, `SelfContainedDeployment` (cs2/cs-winui-unpackaged), `winui_desktop_packaged_app`, `CsWinUiDesktopActivation`, `TestOAuthCSharp`, `WindowsMLSample`, `CameraCaptureUI`, `FilePickersAppSinglePackaged` | WindowsAppSDK-Samples @ 87e6982 | yes, all 14 build (exit 0) | `-c Release -p:Platform=x64 -p:RestoreAdditionalProjectSources=https://api.nuget.org/v3/index.json` |
| WASDK-Samples: `CsUnpackagedAppNotifications` | WindowsAppSDK-Samples @ 87e6982 | **no**: targets `net8.0-windows10.0.19041.0`, the XAML compiler and cswinrt need the Windows SDK 10.0.19041.0 `Platform.xml`, which is not installed here (only 26100); overriding `TargetFramework` to 26100 did not help | same |
| `template-winui`, `template-winui-navview`, `template-winui-mvvm`, `template-winui-tabview` | template package 0.0.8-alpha | yes, 0 errors (Windows App SDK 2.7.0) | `-c Release -p:Platform=x64` |

The 14 samples are the WinUI projects under `Samples/` whose paths are in `tools/WinUICensus/corpus.json`; the
other sample folders were not taken: they are C++, WinForms, WPF or console projects, or WinUI projects that were
not chosen for this first pass (SceneGraph, Widgets, Islands, Mica, the WindowsAIFoundry WinUI app and its extension
projects, class libraries). The corpus can grow by adding entries to `corpus.json`.

Not covered: the private-app slot, and 1.x-era projects beyond `CsUnpackagedAppNotifications` (the samples pin 2.3
to 2.4, Gallery 2.6.6-experimental).

## 3. API census

Produced by `tools/WinUICensus` (README there), reproducible with:

```powershell
dotnet build tools/WinUICensus -c Release
dotnet tools/WinUICensus/bin/Release/net10.0/WinUICensus.dll --manifest tools/WinUICensus/corpus.json `
    --corpus-root W:\ --logs W:\logs --out docs/winui --build
```

Outputs: `census.json` (every row, per-project counts) and `census.md` (ranked: top 100 types, top 200 members,
XAML features, types not in the 2.7.0 metadata, generated-only plumbing, out-of-scope Windows.* list).

Scope: 19 projects compiled (the 20th, `CsUnpackagedAppNotifications`, did not build), 296 XAML files, 821 types
and 2874 members from the framework assemblies (647 types and 1949 members used by hand-written code; overrides such as `Application.OnLaunched` and interface
implementations such as `IValueConverter.Convert` are counted, kind `method (override)` or `(implements)`).
Source-generator output (CsWin32, System.Text.Json, CommunityToolkit.Mvvm) is not run, which leaves 0 to 74
compile errors per project (listed in `census.md`); this undercounts uses inside that generated code only.

### What hand-written code uses (excerpt, ranked by projects, then uses)

Types used by all 19 projects: `Window`, `Application`, `LaunchActivatedEventArgs`; by 14: `RoutedEventArgs`, `Page`;
by 12 to 13: `WinRT.Interop.WindowNative`, `Frame`, `NavigationEventArgs`; by 8 to 9: `NavigationView(Item)`, `Grid`.
Frequently used members (projects, uses): `Window.Activate` (19, 39), `Frame.Navigate` (13, 58),
`WindowNative.GetWindowHandle` (12, 16), `Window.AppWindow` (10, 120), `ContentControl.Content` (9, 117),
`FrameworkElement.Tag` (9, 114), `Window.Title` (9, 14), `TextBlock.Text` (8, 263), `ToggleButton.IsChecked`
(8, 225), `DispatcherQueue.TryEnqueue` (8, 27), `Page.OnNavigatedTo` (8, 21), `AppWindow.SetIcon` (8, 20),
`Frame.GoBack` (8, 14), `Panel.Children` (7, 41), `UIElement.XamlRoot` (5, 54), `Window.ExtendsContentIntoTitleBar`
and `Window.SetTitleBar` (6).

Against the phase-1 contract: the contract covers `Application`, `Window`, `Frame`/`Page` navigation, `Grid`,
`StackPanel`, `TextBlock`, `Button`, `AppWindow`, `DispatcherQueue`. Common usage it does not cover and phase 2+
should rank next: `WinRT.Interop.WindowNative`/`WindowId` interop (12 projects), `NavigationView` (8 projects, 719 uses),
`ToggleButton`/`CheckBox`/`RadioButton`, `ContentDialog`, `Image`/`BitmapImage`, `FrameworkElement.Tag`,
`UIElement.XamlRoot`, `ElementTheme`, `Colors`, `Storyboard`/`VisualState`, `Setter`/`Style`/`ControlTemplate`.

### XAML features

Element types: 202 distinct, top by projects: `ResourceDictionary`, `Window`, `Application`, `XamlControlsResources`
(20 each), `TextBlock` (18), `Grid` (18), `StackPanel` (17), `Page` (15), `RowDefinition`, `Setter`, `Button`,
`Style`, `Frame` (13-14), `ScrollViewer`, the `VisualState` and keyframe animation family (11).

Markup extensions: `StaticResource` 721 uses in 16 projects, `ThemeResource` 1062 in 14, `TemplateBinding` 155 in 11,
**`x:Bind` 831 in 6**, `Binding` 80 in 5. `x:` directives: `x:Name` (20 projects), `x:Class` (20), `x:Key` (12),
`x:DataType` (3, with `x:Bind`), `x:FieldModifier` (2), `x:Load` (2), `x:DeferLoadStrategy` (2), `x:Phase` (1),
`x:DefaultBindMode` (1), `x:Uid` (1). `x:Bind`, `x:Load` and `x:Phase` were build errors in phase 1 by contract; `x:Bind` (as a markup extension on a property
or event) is implemented since, `x:Phase`, `x:DefaultBindMode` and `x:DataType` are accepted, and `x:Load` and
`x:DeferLoadStrategy="Lazy"` defer the element (placeholder, `FindName`, bound `x:Load`; see
[`../uwp/markup-compiler.md`](../uwp/markup-compiler.md)). Any other value of the two attributes is a build error.

`ThemeResource` keys: 289 distinct; 236 are defined by `Microsoft.WinUI`'s `generic.xaml`, 43 by the apps, 10 unresolved
(`SystemColorHighlightColor` and similar system colours).

### Windows.* namespaces outside the phase-1 contract

Used from at least one project; the first are used by many: `Windows.Foundation.Metadata` (19 projects, 53 uses; `ApiInformation.IsApiContractPresent`, `DefaultOverload` and `WebHostHidden` attributes in generated code), `Windows.Storage` (6, 128), `Windows.Storage.Streams` (4, 54),
`Windows.Media.Core` (3), `Windows.System` (2, 90, mostly `VirtualKey` and `VirtualKeyModifiers`, plus `Launcher`), `Windows.Graphics.Imaging` (2, 77),
`Windows.Storage.FileProperties` (2), `Windows.Media.Playback` (2), `Windows.Graphics.Printing` (1, 191),
`Windows.ApplicationModel.DataTransfer` (1, 145), `Windows.UI.StartScreen`, `Windows.Globalization(.NumberFormatting)`,
`Windows.Media.Capture(.Frames)`, `Windows.UI.Core`, `Windows.Devices.Geolocation`, `Windows.Devices.Input`,
`Windows.Storage.Search`, `Windows.Storage.Pickers`, `Windows.UI.Input.Inking`, `Windows.UI.ViewManagement`,
`Windows.ApplicationModel.Contacts`. Full list in `census.md`. All are stub or "not supported" candidates per the plan's
non-goals; `Windows.Storage` (`StorageFile`, `ApplicationData`) is the only family used widely enough to justify a small
real implementation.

## 4. Windows reference capture

Images and per-image size, scale, theme and SDK: `docs/winui/reference/README.md`. Tool: `tools/WinUIReferenceCapture`.

Subject: the exact hello-world gate app (template files byte for byte plus the MainPage edit), Unpackaged,
`WindowsAppSDKSelfContained=true`, Release x64, Windows App SDK 2.7.0:

```powershell
dotnet new winui -n HelloWinUI -o HelloWinUI -tfm net10.0 --packaging Unpackaged --no-update-check
# edit MainPage.xaml (replace <Grid /> with the StackPanel of the gate) and MainPage.xaml.cs (handler), add
# <WindowsAppSDKSelfContained>true</WindowsAppSDKSelfContained> to the csproj, then:
dotnet build HelloWinUI -c Release -p:Platform=x64
tools/WinUIReferenceCapture/capture-all.sh <HelloWinUI.exe> <WinUIGallery.exe> <out dir>
```

### The method, and the one it replaced

First attempt (rejected, as the brief prescribes a stop on any focus change): start the exe with
`STARTUPINFO SW_SHOWNOACTIVATE` on the user's desktop, move it with `SetWindowPos(SWP_NOACTIVATE)`, `PrintWindow`.
Evidence: during that run the foreground sampler recorded the foreground window going from the user's browser to
`WinUIDesktopWin32WindowClass` "HelloWinUI" (the launched process) at 2026-12-02T09:11:54Z. `Window.Activate()` took the
foreground in spite of `SW_SHOWNOACTIVATE`. That was one brief focus change on the user's desktop; the run was stopped
and the method changed, and no further capture was ever run on the user's desktop.

Method used for every committed image (a variant of the Task Scheduler idea that needs no scheduler and cannot reach
the user's desktop at all): the app runs on a **separate desktop** (`CreateDesktopW`, `STARTUPINFO.lpDesktop`). A window on
another desktop cannot become the foreground window of the user's desktop and is never visible. `PrintWindow(
PW_RENDERFULLCONTENT)` renders it, `SetWindowPos(HWND_BOTTOM, SWP_NOACTIVATE)` sizes it, and UI Automation patterns
(`InvokePattern`, `SelectionItemPattern`) navigate and click: no `SendInput`, no `SetForegroundWindow`, no synthetic
mouse or keyboard.

### Verified no-focus evidence

`GetForegroundWindow` on the user's desktop is sampled at start, after launch, after window found, after sizing, before
and after capture, at the end, and every 100 ms in between, and logged in `reference/evidence/*.json`. In all 7 committed
runs `appTookForeground` is `false` (no sample belongs to the launched process) and `separateDesktop` is `true`.
Some runs show `foregroundChangedByOtherProcesses: true`: other windows (for example GTK test windows opened by
other agents working on this machine at the time) took the foreground; none is the app under capture. The tool exits with
code 4 if a window of the launched app ever is the foreground window. Titles of other programs' windows are redacted in
the logs.

`hello-world-clicked.png` is produced without input: `InvokePattern.Invoke` on the button (AutomationId `ClickButton`).

## 5. Gaps and deviations

* `.gitignore` now excepts the three tool folders (bin and obj stay ignored), so new files there are tracked.
* `CsUnpackagedAppNotifications` and the private-app slot are missing from the census; the sample cannot build without
  the Windows SDK 10.0.19041.0 platform.
* Reference screenshots do not cover the whole corpus. Captured: the hello-world gate app and five WinUI Gallery pages.
  Missing: all 14 WindowsAppSDK-Samples projects, the four `dotnet new` templates (`winui`, `winui-navview`,
  `winui-mvvm`, `winui-tabview`) and `CsUnpackagedAppNotifications` (does not build). Reason: the phase-0 effort went
  into the census and the gate app; the capture tool takes one `--exe` per image and the samples need per-app
  UI Automation steps. The phase-0 gate "reference screenshots of each sample" is therefore only met for the hello
  app (the phase-1 gate subject) and the Gallery pages; later phases capture each sample when they first target it.
* Generator output is not part of the census (see section 3); `Microsoft.Windows.*` runtime projections that the samples
  pin at 2.3 to 2.4 are resolved against 2.7.0 metadata, and 40 types used by hand-written code (Gallery's experimental
  `Tabular`, `Charts` and ink types, ML types) are not in 2.7.0.
* The Gallery reference images come from Windows App SDK 2.6.6-experimental, not 2.7.0.
* The tool folders are Windows-only for the capture tool; the census tool itself is cross-platform but the corpus build
  needs Windows.

See also: [census.md](census.md), [unsupported-apis.md](unsupported-apis.md), [fidelity.md](fidelity.md),
[reference/README.md](reference/README.md), [samples-coverage.md](samples-coverage.md), the plan
[winui3-on-gtk4.md](../plans/winui3-on-gtk4.md) and the [documentation index](../ReadMe.md).
