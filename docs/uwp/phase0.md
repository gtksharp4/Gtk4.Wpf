# UWP on GTK 4: phase 0 results

Phase 0 of [`docs/plans/uwp-on-gtk4.md`](../plans/uwp-on-gtk4.md): versions, corpus, census, WinUI 2 metadata. The measured
tables are [`census.md`](census.md) and [`census.json`](census.json); the WinUI 2 type list is
[`winui2-keep-list.txt`](winui2-keep-list.txt).

## Pinned versions

| Item | Pin | Notes |
|---|---|---|
| UWP XAML reference | `Microsoft.Windows.SDK.NET.Ref` 10.0.26100.87 | `Microsoft.Windows.UI.Xaml.dll`, `Microsoft.Windows.SDK.NET.dll` (assembly 10.0.26100.86) and `WinRT.Runtime.dll` under `lib/net9.0`; already a `PackageDownload` of `Gtk4.WinUI.Foundation.Tests` (`RealSdkNetRefVersion`) |
| Highest `UniversalApiContract` | 19.0 | assembly version of `winmd/Windows.Foundation.UniversalApiContract.winmd` in the same package; 91 contract `.winmd` files in all |
| WinUI 2 | `Microsoft.UI.Xaml` 2.8.7 | latest 2.8 patch on nuget.org (2.8.7-prerelease also exists); the older 2.8.2 to 2.8.6 are not used |
| WinUI 3 (same-name map) | Windows App SDK 2.7.0 | the version the WinUI layer conforms to |

### What the WinUI 2 package ships

* `lib/uap10.0/Microsoft.UI.Xaml.winmd` (286 KB), `Microsoft.UI.Xaml.xml` docs and `Themes/Generic.xaml`: the
  authoritative public surface.
* `lib/net8.0-windows10.0.22621.0/Microsoft.UI.Xaml.Projection.dll` (+ `.xml`): a **.NET projection** of the same winmd, which
  Roslyn compiles against (the census does) and `MetadataLoadContext` can read.
* `tools/AppX/*/Microsoft.UI.Xaml.2.8.appx` framework packages, native `build/native` targets; none is needed for metadata.

### Can `MetadataLoadContext` read the `.winmd`? Yes (spike)

Verified by `WinUI2PackageTests` (`tools/WinUICensus.Tests`, which restores `Microsoft.UI.Xaml` 2.8.7 as a `PackageDownload`, so it runs in CI;
`Committed_keep_list_equals_the_public_types_of_the_winmd` also fails when `winui2-keep-list.txt` goes stale):

* `MetadataLoadContext` loads `Microsoft.UI.Xaml.winmd` directly (core assembly = the runtime's `System.Private.CoreLib`)
  and enumerates 626 types (public and non-public, including `ABI`-style helpers) without error. The winmd references
  `mscorlib` 255.255.255.255 and the `Windows.*` winmds; type enumeration does not resolve them, but member signatures that
  mention a `Windows.*` type would, so conformance needs the Windows SDK winmds (the `winmd/` folder of the SDK package) or the
  .NET projection as the second metadata set.
* `System.Reflection.Metadata` reads it as plain ECMA-335: **231 public top-level types**. That list, sorted ordinally, is
  `winui2-keep-list.txt`. Everything in it is a `Microsoft.UI.Xaml.*` full name; the WinUI 2 compilation keeps those names
  (they do not map to `Windows.UI.Xaml`).
* Recommendation for the conformance suite (phase 2): use the **.NET projection** for member signatures (it is ordinary
  managed metadata, like the UWP `Microsoft.Windows.UI.Xaml.dll`) and the winmd only for the public-type keep list.

## Corpus (submodules, `update = none`)

Checked out locally under `samples/` for the census; CI's recursive checkout leaves them out
(`git submodule update --init --checkout samples/<name>` to fetch them).

| Path | Repository | Pinned commit | Notes |
|---|---|---|---|
| `samples/Windows-universal-samples` | microsoft/Windows-universal-samples | `4eb2fcb499c5bc549e918920cfd2b64396a650d9` (main) | 244 UWP C# projects counted (the stale `archived/` folder and the `SharedContent/Templates` project template are excluded) |
| `samples/Xaml-Controls-Gallery` | microsoft/Xaml-Controls-Gallery (the repository now redirects to microsoft/WinUI-Gallery), branch `winui2` | `820a8e971adbf88ee587b805a9c9d5bc29c01a73` (2023-10-18) | the UWP + WinUI 2 era of the gallery: one classic project `WinUIGallery.csproj` (`AppUIBasics`, 151 C# files, 124 XAML files, `TargetPlatformVersion` 10.0.18362) |
| `samples/Windows-appsample-customers-orders-database` | microsoft/Windows-appsample-customers-orders-database | `40894c4f8659a958e2a23fdd1c3f0bf51a21b0b8` (2022-04-20) | **not master**: master was migrated to WinUI 3 on 2022-04-28; this is the last UWP commit. `Contoso.App` (UWP, WCT `DataGrid`, WinUI 2, EF Core Sqlite, Microsoft.Graph) |

`Windows Template Studio` UWP templates and the VS "Blank App (Universal Windows)" template were not part of phase 0.
The Blank App was the first integration target and runs through the gate in the shape of the repository fixtures
(wave 1). Whether the pristine Visual Studio templates can be used as gate fixtures was checked in wave 3:

- **No `dotnet new` template exists for UWP.** `dotnet new list` offers WinUI 3 templates only; `dotnet new search uwp`
  finds third-party packages (Uno, Xamarin.Forms and hobby templates), none of them Microsoft's Blank App, so none is a
  pristine fixture. Both UWP shapes (classic, and the .NET 9 `UseUwp` one) come from Visual Studio's "Blank App" project
  template, not from the SDK.
- **The classic template ships with Visual Studio's "Universal Windows Platform development" workload**, which is not
  installed on the build machine; Template Studio is a Visual Studio extension from its marketplace.

What would be needed to add them as gate fixtures: on a machine with that workload, create the Blank App in both shapes,
copy the generated project folders (project file, `App.xaml*`, `MainPage.xaml*`, `Assets/`, `Properties/`,
`Package.appxmanifest`) into `Gtk4.Integration.Tests/Resources/` next to `UwpNet9`, and add one case each to
`UwpConversionBuildAndRunTests` that adds the `Gtk4.Uwp` reference, converts, builds and runs with
`GTK4_WINUI_SMOKE=1`. The fixtures are Microsoft template output, so check their licence terms before committing them.
Until then the gate runs the repository's Blank App fixtures, which are the template's code in the converter's output
shape.

## Census

`tools/WinUICensus --framework Uwp --manifest tools/WinUICensus/corpus-uwp.json --corpus-root samples --out docs/uwp --keep-list docs/uwp/winui2-keep-list.txt`

How it works (and differs from the WinUI mode): classic UWP projects are not built (they need the Visual Studio Windows XAML
targets and a restore of `Microsoft.NETCore.UniversalWindowsPlatform`). The tool reads each `*.csproj` with
`TargetPlatformIdentifier=UAP`, takes the explicit `Compile` and `Page` items (also from imported `.projitems`, wildcards
included), `DefineConstants`, and the dependencies (`PackageReference`, `Reference`, `packages.config`, `project.json`), and
compiles the C# with Roslyn against `Microsoft.Windows.UI.Xaml.dll` + `Microsoft.Windows.SDK.NET.dll` + `WinRT.Runtime.dll` +
the WinUI 2 projection + the .NET runtime. The XAML compiler's output is stood in for by a generated partial class per
`x:Class` (an `InitializeComponent` stub and one typed field per `x:Name`), so named elements bind.

Headline (hand-written code), from `census.md`:

* 246 UWP projects, 1,614 unique C# files, 1,035 unique XAML files.
* 1,923 distinct framework types (UWP XAML, WinRT projection, WinUI 2) and 7,118 members used.
* 332 distinct `Windows.UI.Xaml*` types are used; 287 (86 %) have a same-named `Microsoft.UI.Xaml*` type in Windows App SDK 2.7.0,
  45 do not. Those 45 account for 215 of 8,788 uses (2.4 %). The top ones are `WindowVisibilityChangedEventHandler`,
  `MediaElementState`, `MediaElement`, `CaptureElement`, `AudioCategory`, `Controls.Maps.*`, `WebView`, `InkToolbar`.
* XAML: 187 distinct `Windows.UI.Xaml*` element types (236 element types in all, the rest being WinUI 2 `Microsoft.UI.Xaml*` types), 16 without a WinUI 3
  counterpart; `StaticResource` (3,253 uses), `ThemeResource` (1,590), `Binding` (388) and `x:Bind` (962, in 20 projects).
* The most used framework members: `Page.OnNavigatedTo`, `TextBlock.Text`, `CoreDispatcherPriority.Normal`,
  `CoreDispatcher.RunAsync` (108 projects), `Control.IsEnabled`, `DependencyObject.Dispatcher`, `Window.Current`.
  The UWP-specific `Window.Current` and `CoreDispatcher` are therefore a required part of the layer, not a
  corner: 71 and 108 projects, counted over each sample's own code; the shared harness of the Windows-universal-samples
  (`SharedContent/cs/App.xaml.cs`, which every sample's `App` uses to set `Window.Current.Content`) is one more project, so the real
  figure for `Window.Current` is larger than 71.
* Namespaces outside the planned surface by projects (the namespaces `Gtk4.WinUI.Foundation` and the shared `Windows.*` files
  already implement, such as `Windows.Storage`, `Windows.Storage.Streams`, `Windows.System` and `Windows.Storage.Pickers`, are in scope
  and not listed): `Windows.ApplicationModel.Background` 43, `Windows.Devices.Enumeration` 42, `Windows.Devices.Sensors` 27,
  `Windows.Media.MediaProperties` 21, `Windows.Data.Xml.Dom` 20, `Windows.Security.Cryptography` 20, `Windows.Media.Capture` 18.

Project properties are evaluated before the items are read (`$(SharedContentDir)`, `GetDirectoryNameOfFileAbove`), so the shared
harness (`App.xaml.cs`, `MainPage.xaml(.cs)`, `Styles.xaml`, `DeviceHelpers.cs`) is compiled into each sample and binds. A file outside a
project's directory is counted once, under the pseudo-project `<source>/(shared files)`, not once per sample.

Known limits of the census (also in the tool README): no source generators run; the XAML glue declares named fields only
(no `x:Bind` or `x:Load` members); third-party types and `WindowsRuntimeSystemExtensions` (`AsTask`, `AsAsyncAction`) do not
bind, so 1,072 compile errors remain in 48 projects (`CS0246` 579, `CS0103` 359, `CS0234` 58, `CS0115` 32, `CS1061` 28); members are counted by name.
The corpus is first-party Microsoft samples: it is a good measure of the platform surface and a poor measure of line-of-business
usage patterns.

### Third-party UWP binaries

Of the 246 projects (dependency in the project file, packages.config or project.json, or the namespace used in C# or XAML):

| Family | Projects |
|---|---|
| Win2D (`Win2D.uwp`, `Microsoft.Graphics.Canvas`) | 3 |
| WinUI 2 (`Microsoft.UI.Xaml`) | 2 (the XAML Controls Gallery and Contoso) |
| SharpDX | 2 |
| Windows Community Toolkit (`Microsoft.Toolkit.Uwp*`) | 1 (Contoso: `DataGrid`) |
| NotificationsExtensions | 2 |
| EF Core, Microsoft.Graph, XAML Behaviors, ColorCode.UWP | 1 each |
| CommunityToolkit.*, Telerik | 0 |

Read this as a lower bound: Microsoft's own samples avoid third-party controls. The two projects that are closest to a real
app (Gallery, Contoso) both use WinUI 2 and one uses the Community Toolkit, so **WinUI 2 controls are a hard requirement
(the plan's WinUI 2 compilation) and the Toolkit (`Microsoft.Toolkit.Uwp.UI.Controls`) is the first third-party binary to
decide on in phase 6**: a UWP app that references it needs either a rebuilt UWP-namespace package or a shim.

## Reference captures: deferred

`tools/WinUIReferenceCapture` renders real apps on a separate desktop with `PrintWindow` and UI Automation, without focus or
synthetic input. That does not carry over to UWP:

* A UWP app is not launched as an exe on a chosen desktop. It needs a registered AppX package (Developer Mode and
  `Add-AppxPackage`, or a deploy from Visual Studio) and is activated through the shell on the interactive desktop; the process
  cannot be started on `STARTUPINFO.lpDesktop`. Its window, and the activation, can take the foreground of the user's
  desktop, which the repository rules forbid. This machine has Visual Studio 18 Enterprise with the Windows XAML targets
  (`MSBuild/Microsoft/WindowsXaml/v18.0`) and Windows SDK 10.0.26100, but no UWP workload was found by `vswhere` and no
  `Microsoft.NETCore.UniversalWindowsPlatform` package is in the NuGet cache; building and registering a UWP package would
  also install software and change machine state.
* The existing WinUI 3 captures (`docs/winui/reference`) already cover the Fluent control rendering the UWP layer shares for
  WinUI 2 controls. UWP system controls differ (the OS-theme templates of `Windows.UI.Xaml`, `Microsoft.UI.Xaml` 2.8 controls
  look like WinUI 3), so a UWP pixel ratchet has less to hold on to than the WinUI one.

Decision: no UWP captures in phase 0. Reconsider in phase 5 if a machine with Developer Mode and the UWP workload is available,
using an unpackaged launch only if one exists; the fallback is to ratchet against the WinUI 3 captures for the 287 same-named
types and to document the remaining differences.

## Demand

No real UWP line-of-business app is available on this machine or in the corpus (the CRM sample is WPF and WinUI). The plan's
risk 8 stays open: the Gallery (UWP + WinUI 2) and Contoso (UWP + WCT) are the closest candidates and are the phase 3 and 4
targets.

## Follow-ups for the other lanes

* The conformance suite should read `Microsoft.Windows.UI.Xaml.dll` the way `SurfaceContext.cs` reads the WinUI assemblies,
  and WinUI 2 from the .NET projection.
* The 45 types without a WinUI 3 counterpart are the `.Uwp.cs` partial list for the XAML framework; the 16 XAML element types of
  the same kind are the markup compiler's UWP-only element list.
* `CoreDispatcher`, `CoreWindow`, `Window.Current` and `ApplicationView` (in `Windows.UI.Core` and `Windows.UI.ViewManagement`)
  are in 76 (`Window.Current`) to 111 (`CoreDispatcher`) projects while `CoreWindow` (13) and `ApplicationView` (14) are rarer; budget them in phase 3 with the Page/Frame navigation types.
