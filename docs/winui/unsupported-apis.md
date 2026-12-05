# WinRT APIs Gtk4.WinUI does not implement

Gtk4.WinUI runs a WinUI 3 app on GTK 4 on Windows, Linux and macOS. The `Windows.*` and
`Microsoft.Windows.*` namespaces are WinRT projections of Windows-only services, so only the part the corpus census
([census.md](census.md)) showed apps using is implemented. Everything else fails to compile with a bare
"namespace does not exist". To say so up front, the `Gtk4.WinUI` package scans the project's C# sources before
compilation and reports each reference to a known-unsupported namespace or type as diagnostic `GTK4WINUI001`:

```
Program.cs(2,7): warning GTK4WINUI001: 'Windows.Devices.Geolocation' is not supported by Gtk4.WinUI: device APIs
(Bluetooth, geolocation, sensors, USB) have no portable GTK equivalent. See docs/winui/unsupported-apis.md.
```

The check is a text scan (`using` directives, aliases, `global using`, and fully qualified names, comments
skipped), run by `Gtk4.Wpf.ProjectConverter --check-unsupported-apis &lt;project.csproj&gt;` from the
`Gtk4WinUICheckUnsupportedApis` target of `Gtk4.WinUI.targets` before `CoreCompile`. It does not see types reached
through `var` or other namespaces, and it does not honour `#if`, so a reference in an inactive block is reported
too. A namespace that is not listed here is not promised to work: the conformance suite checks what is implemented.

| MSBuild property | Effect |
|---|---|
| `Gtk4WinUIUnsupportedApiSeverity` | `warning` (default), `error` (the build fails) or `none` |
| `SkipGtk4WinUIUnsupportedApiCheck=true` | Skips the scan |

The check is skipped in design-time builds. The rule list lives in `UnsupportedWinRtScanner.Rules`; a test fails when
a rule is missing from the table below.

## Implemented (phase 6)

| Namespace | What works |
|---|---|
| `Windows.Foundation` | `IAsyncAction`, `IAsyncOperation<T>` (awaitable through `WindowsRuntimeSystemExtensions`: `GetAwaiter`, `AsTask`, `AsAsyncAction`, `AsAsyncOperation`), `AsyncStatus`, handlers |
| `Windows.Storage` | `StorageFile`, `StorageFolder`, `IStorageItem`/`IStorageFile`/`IStorageFolder`, `FileIO`, `PathIO`, `ApplicationData` (local, roaming, temporary, local cache folders; `LocalSettings`/`RoamingSettings` with containers), `KnownFolders` (documents, pictures, music, videos), collision options, `ms-appx:///` and `ms-appdata:///` URIs |
| `Windows.Storage.Streams` | `IRandomAccessStream`, `InMemoryRandomAccessStream`, `UnicodeEncoding`; `AsStream`, `AsRandomAccessStream`, `OpenStreamForReadAsync` in `System.IO` |
| `Windows.Storage.Pickers` | `FileOpenPicker`, `FileSavePicker`, `FolderPicker` over `Gtk.FileDialog`; the owner is given with `WinRT.Interop.InitializeWithWindow` |
| `Microsoft.Windows.Storage.Pickers` | the Windows App SDK pickers (`new FileOpenPicker(windowId)`, `PickFileResult`) |
| `Windows.ApplicationModel` | `Package.Current` (identity derived from the entry assembly), `PackageId`, `PackageVersion` |
| `Windows.ApplicationModel.DataTransfer` | `Clipboard`, `DataPackage`, `DataPackageView`, `StandardDataFormats` (text, HTML, RTF, URI, custom formats) |
| `Windows.System` | `Launcher` (URI, file, folder over `Gtk.UriLauncher`/`Gtk.FileLauncher`), `LauncherOptions` (accepted, ignored) |
| `Microsoft.UI.Xaml.Automation` | `AutomationProperties` `Name`, `AutomationId`, `HelpText`, `LabeledBy`, `AccessibilityView`, `LiveSetting`; `Automation.Peers` (`AutomationPeer`, `FrameworkElementAutomationPeer` and the stock control peers) and the common `Automation.Provider` patterns, served to the UI Automation tree |
| `Windows.ApplicationModel.Resources`, `Microsoft.Windows.ApplicationModel.Resources` | `ResourceLoader` over the application's `.resw` files |
| `Windows.ApplicationModel.Activation` | `ActivationKind`, `ApplicationExecutionState`, `IActivatedEventArgs`, `ILaunchActivatedEventArgs`, `IProtocolActivatedEventArgs`, `IFileActivatedEventArgs`, `IStartupTaskActivatedEventArgs`, `LaunchActivatedEventArgs`, `ProtocolActivatedEventArgs`, `FileActivatedEventArgs` |
| `Microsoft.Windows.AppLifecycle` | `AppInstance` (single-instance key through a per-user lock file, `Launch` and `Protocol` activation redirection over a named pipe, `Activated`; `Restart` restarts nothing and answers `Other`), `AppActivationArguments`, `ExtendedActivationKind` |
| `Microsoft.Windows.ApplicationModel.WindowsAppRuntime` | `DeploymentManager`, `DeploymentResult`, `DeploymentStatus`, `DeploymentInitializeOptions`: `GetStatus` and `Initialize` answer `DeploymentStatus.Ok`, because the layer needs no Windows App Runtime install |
| `Windows.Foundation.Metadata` | `ApiInformation` (reflection over the layer; contracts answered up to `UniversalApiContract` 7.0 and `FoundationContract` 3.0) |
| `Windows.Graphics.Imaging` | `BitmapDecoder` (PNG, JPEG, GIF, BMP, TIFF: frames, `GetPixelDataAsync`, `GetSoftwareBitmapAsync`, `BitmapTransform` of scale, flip, rotation and crop), `BitmapEncoder` (the same formats, several frames for GIF and TIFF, transcoding), `SoftwareBitmap` (Bgra8, Rgba8, Gray8; no `IBuffer` members), `PixelDataProvider`, `BitmapFrame`, `BitmapCodecInformation`, the pixel, alpha, flip, rotation, interpolation, colour and EXIF enums. EXIF orientation and colour management are not applied |
| `Windows.Storage.Streams` (references) | `RandomAccessStreamReference` from a file, a stream or a `file:`, `ms-appx:`, `ms-appdata:`, `http:` or `https:` URI; `DataPackage.SetBitmap`, `SetStorageItems` and `DataPackageView.GetBitmapAsync`, `GetStorageItemsAsync` (in-process); `Clipboard.IsHistoryEnabled` and `IsRoamingEnabled` answer false |
| `Windows.Foundation.Collections` | `ValueSet` (values limited to WinRT value types, as the real one), `PropertySet`, `IPropertySet`, `IObservableMap<K, V>`, `IObservableVector<T>` |
| `Windows.Globalization` | `Language` (tag, display and native names, ISO 639-2 `AbbreviatedName`, `Script`, `LayoutDirection`), `ApplicationLanguages` (`Languages`, `ManifestLanguages`, in-memory `PrimaryLanguageOverride`, which also starts the `ResourceLoader` lookup), `CalendarIdentifiers`, `ClockIdentifiers`, `DayOfWeek` |
| `Windows.ApplicationModel.Core` | `AppRestartFailureReason` |
| `Windows.Globalization.NumberFormatting` | `INumberFormatter`, `INumberFormatter2`, `INumberParser`, `DecimalFormatter` |
| `Windows.UI.Core` | `CorePhysicalKeyStatus` |

Some namespaces are implemented in part: `Windows.Graphics.Imaging`, `Windows.Globalization`, `Windows.UI.Core`, `Windows.ApplicationModel.Resources`,
`Windows.ApplicationModel.Core`, `Microsoft.Windows.ApplicationModel.Resources`, `Microsoft.Windows.AppLifecycle` and
`Windows.Foundation.Metadata`. The scanner does not report a `using` of such a namespace, nor a use of an implemented
type in it (`UnsupportedWinRtScanner.ImplementedTypes`); it reports a qualified use of any other type below it.

Differences from Windows that apps can see:

- `ApplicationData.Current` and `Package.Current` work without MSIX packaging (on Windows they throw for an
  unpackaged app). Data lives in `<local application data>/Packages/<name>_<publisher id>/`.
- `Clipboard.GetContent` returns what this process put on the clipboard (GTK 4 reads the clipboard asynchronously),
  and `ContentChanged` reports only this process's changes.
- Input and output stream interfaces carry no `ReadAsync`/`WriteAsync` (no `IBuffer`); use `AsStream()`.
- `StandardDataFormats` string values and the `(2)` suffix of `GenerateUniqueName` follow the Windows behaviour as
  documented; they are not checked against the Windows runtime.
- Completion handlers and `await` continuations run on the thread pool when the caller has no synchronisation context.

## Not implemented

| Namespace or type | Why |
|---|---|
| `Windows.Devices` | device APIs (Bluetooth, geolocation, sensors, USB) have no portable GTK equivalent |
| `Windows.Media` | media capture, playback and speech APIs are not implemented |
| `Windows.Networking` | WinRT sockets, connectivity and push notifications are not implemented; use System.Net |
| `Windows.Security` | WinRT credentials and cryptography are not implemented; use System.Security |
| `Windows.Web` | WinRT web and HTTP clients are not implemented; use System.Net.Http |
| `Windows.Data` | WinRT JSON and XML DOM types are not implemented; use System.Text.Json and System.Xml |
| `Windows.Globalization` | WinRT globalization types other than `Language`, `ApplicationLanguages`, the identifiers, `DayOfWeek` and the number formatters of `NumberFormatting` are not implemented; use System.Globalization |
| `Windows.Gaming` | gaming and gamepad APIs are not implemented |
| `Windows.Services` | Windows services (maps, store) are not implemented |
| `Windows.Perception` | mixed reality APIs are not implemented |
| `Windows.Management` | Windows management APIs are not implemented |
| `Windows.Graphics.Imaging` | thumbnails, bitmap properties, `BitmapBuffer`, `IBuffer`-based members, HEIF, WebP, JPEG XR and ICO are not implemented; `BitmapDecoder`, `BitmapEncoder` and `SoftwareBitmap` are |
| `Windows.Graphics.Printing` | printing is not implemented |
| `Windows.Graphics.Capture` | screen capture is not implemented |
| `Windows.Graphics.Display` | display information is not implemented |
| `Windows.Foundation.Metadata` | the metadata attributes are not implemented; ApiInformation is |
| `Windows.Foundation.Diagnostics` | WinRT diagnostics are not implemented |
| `Windows.ApplicationModel.Background` | background tasks are not implemented |
| `Windows.ApplicationModel.Contacts` | contacts are not implemented |
| `Windows.ApplicationModel.Email` | email is not implemented |
| `Windows.ApplicationModel.Calls` | calls are not implemented |
| `Windows.ApplicationModel.Chat` | chat is not implemented |
| `Windows.ApplicationModel.Appointments` | appointments are not implemented |
| `Windows.ApplicationModel.Store` | the Microsoft Store APIs are not implemented |
| `Windows.ApplicationModel.Resources` | the resource managers (`.Core`, `.Management`) are not implemented; ResourceLoader is |
| `Windows.ApplicationModel.Core` | CoreApplication is not implemented (AppRestartFailureReason is); use Microsoft.UI.Xaml.Application |
| `Windows.ApplicationModel.AppService` | app services are not implemented |
| `Windows.ApplicationModel.ExtendedExecution` | extended execution is not implemented |
| `Windows.ApplicationModel.UserActivities` | user activities are not implemented |
| `Windows.ApplicationModel.DataTransfer.ShareTarget` | sharing is not implemented |
| `Windows.ApplicationModel.DataTransfer.DragDrop` | WinRT drag and drop is not implemented |
| `Windows.ApplicationModel.DataTransfer.DataTransferManager` | the share contract is not implemented |
| `Windows.Storage.AccessCache` | StorageApplicationPermissions are not implemented: paths stay valid, no token is needed |
| `Windows.Storage.Search` | storage queries are not implemented; enumerate with GetFilesAsync |
| `Windows.Storage.Compression` | storage compression is not implemented; use System.IO.Compression |
| `Windows.Storage.Provider` | cloud file providers are not implemented |
| `Windows.Storage.Streams.DataReader` | DataReader needs IBuffer, which is not implemented; use StreamReader over AsStream() |
| `Windows.Storage.Streams.DataWriter` | DataWriter needs IBuffer, which is not implemented; use StreamWriter over AsStream() |
| `Windows.Storage.Streams.Buffer` | IBuffer is not implemented; use byte arrays |
| `Windows.Storage.Streams.IBuffer` | IBuffer is not implemented; use byte arrays |
| `Windows.Storage.FileProperties.StorageItemThumbnail` | thumbnails are not implemented |
| `Windows.System.Threading` | ThreadPool and ThreadPoolTimer are not implemented; use System.Threading |
| `Windows.System.Power` | power state APIs are not implemented |
| `Windows.System.Profile` | system profile APIs are not implemented |
| `Windows.System.UserProfile` | user profile APIs are not implemented |
| `Windows.System.RemoteSystems` | remote systems are not implemented |
| `Windows.System.Diagnostics` | process diagnostics are not implemented; use System.Diagnostics |
| `Windows.System.Display` | display requests are not implemented |
| `Windows.UI.Notifications` | toast and tile notifications are not implemented |
| `Windows.UI.StartScreen` | jump lists and tiles are not implemented |
| `Windows.UI.Popups` | MessageDialog is not implemented; use Microsoft.UI.Xaml.Controls.ContentDialog |
| `Windows.UI.Core` | CoreWindow and CoreDispatcher are not implemented (CorePhysicalKeyStatus is); use DispatcherQueue |
| `Windows.UI.Composition` | the UWP composition layer is not implemented |
| `Windows.UI.Input` | UWP input types are not implemented; use Microsoft.UI.Input |
| `Windows.UI.ViewManagement` | UISettings and ApplicationView are not implemented |
| `Windows.UI.WebUI` | WebUI is not implemented |
| `Windows.UI.Xaml` | this is UWP XAML; WinUI 3 uses Microsoft.UI.Xaml |
| `Microsoft.Windows.AppLifecycle` | ActivationRegistrationManager is not implemented; AppInstance is |
| `Microsoft.Windows.AppNotifications` | app notifications are not implemented |
| `Microsoft.Windows.PushNotifications` | push notifications are not implemented |
| `Microsoft.Windows.BadgeNotifications` | badge notifications are not implemented |
| `Microsoft.Windows.Management.Deployment` | package deployment is not implemented |
| `Microsoft.Windows.Media.Capture` | media capture is not implemented |
| `Microsoft.Windows.Security.AccessControl` | access control is not implemented |
| `Microsoft.Windows.System.Power` | power state APIs are not implemented |
| `Microsoft.Windows.ApplicationModel.DynamicDependency` | dynamic dependencies are not implemented |
| `Microsoft.Windows.ApplicationModel.Background` | background tasks are not implemented |
| `Microsoft.Windows.ApplicationModel.Resources` | the Windows App SDK resource manager is not implemented; ResourceLoader is |
| `CommunityToolkit.WinUI` | the Windows Community Toolkit for WinUI binds the real Windows App SDK; its package is removed by the conversion |
| `Microsoft.Xaml.Interactivity` | the WinUI XAML Behaviors package binds the real Windows App SDK; its package is removed by the conversion |
| `Microsoft.Xaml.Interactions` | the WinUI XAML Behaviors package binds the real Windows App SDK; its package is removed by the conversion |
| `Microsoft.Graphics.Canvas` | Win2D binds Direct2D and the real Windows App SDK; its package is removed by the conversion |

## Census items not implemented

[census.md](census.md) ranks the real API by corpus use. The block below is read by
`CensusCompletenessTests` (Gtk4.WinUI.Foundation.Tests): every one of the top 100 types, and every member of those
types with at least 3 hand-written uses, is implemented or named here with a reason. A name is a census entry
(`Namespace.Type` or `Namespace.Type.Member`), or `Namespace.Type.*` for all members of a type. A listed item that
gets implemented fails the test until it is removed, and an entry that is not in the census fails it too.
Format: `name | reason`, one per line.

```census-unsupported
Windows.Media.Core.MediaSource | media playback is not implemented: MediaPlayerElement needs a GTK media backend (GtkMediaFile), and the GTK runtime of the Windows build has none that decodes a file (the WPF MediaElement tests skip for it), so playback cannot be verified
Microsoft.UI.Xaml.Hosting.ElementCompositionPreview | the Composition visual layer is not implemented
Microsoft.UI.Composition.Visual | the Composition visual layer is not implemented
Microsoft.UI.Xaml.UIElement.Translation | the Composition property system is not implemented
Microsoft.UI.Xaml.UIElement.StartAnimation | Composition animations are not implemented
Microsoft.UI.Xaml.Controls.ListViewBase.PrepareConnectedAnimation | connected animations are not implemented
Microsoft.UI.Xaml.Controls.ListViewBase.TryStartConnectedAnimationAsync | connected animations are not implemented
Microsoft.UI.Xaml.FrameworkElement.SetThemeResourceBinding | theme-resource bindings in code are not implemented
Microsoft.UI.Xaml.Window.Width | not a member of the real Window: the census resolved the Gallery's own extension; use AppWindow.Resize
Microsoft.UI.Xaml.Window.Height | not a member of the real Window: the census resolved the Gallery's own extension; use AppWindow.Resize
Microsoft.UI.Xaml.Window.Compositor | the Composition layer is not implemented
Microsoft.UI.Xaml.Controls.AnimatedVisualPlayer | plays an IAnimatedVisual, whose composition tree relies on expression animations and CompositionPropertySet, which are not implemented
Microsoft.UI.Xaml.Controls.IAnimatedVisual | RootVisual is a Composition Visual tree built with expression animations and CompositionPropertySet, which are not implemented
Microsoft.UI.Xaml.Controls.IAnimatedVisualSource | TryCreateAnimatedVisual builds a composition tree with expression animations and CompositionPropertySet, which are not implemented
Microsoft.UI.Xaml.Controls.IAnimatedVisualSource2 | TryCreateAnimatedVisual builds a composition tree with expression animations and CompositionPropertySet, which are not implemented
Microsoft.UI.Xaml.Controls.InkCanvas | ink input and rendering (Windows.UI.Input.Inking, InkPresenter) have no GTK counterpart; a canvas that cannot draw would hide that
Microsoft.UI.Xaml.Controls.InkToolbar | needs an InkCanvas and the Windows.UI.Input.Inking pen model
Microsoft.UI.Xaml.Controls.InkToolbarTool | part of the ink toolbar, which needs an InkCanvas
Microsoft.UI.Xaml.Controls.InkToolbarButtonFlyoutPlacement | part of the ink toolbar, which needs an InkCanvas
Microsoft.UI.Xaml.Controls.InkToolbarInitialControls | part of the ink toolbar, which needs an InkCanvas
Microsoft.UI.Xaml.Controls.InkToolbarBallpointPenButton | part of the ink toolbar, which needs an InkCanvas
Microsoft.UI.Xaml.Controls.InkToolbarEraserButton | part of the ink toolbar, which needs an InkCanvas
Microsoft.UI.Xaml.Controls.InkToolbarHighlighterButton | part of the ink toolbar, which needs an InkCanvas
Microsoft.UI.Xaml.Controls.InkToolbarPenButton | part of the ink toolbar, which needs an InkCanvas
Microsoft.UI.Xaml.Controls.InkToolbarPencilButton | part of the ink toolbar, which needs an InkCanvas
Microsoft.UI.Xaml.Controls.InkToolbarToolButton | part of the ink toolbar, which needs an InkCanvas
Microsoft.UI.Xaml.Controls.MapControl | needs a map service (Bing Maps tiles and a service token); there is no portable equivalent
Microsoft.UI.Text.TextConstants | the undefined and auto values are sentinels of the Windows rich edit engine that the metadata does not state
Microsoft.UI.Text.ITextRange.CharacterFormat | the RichEditBox holds plain text: there are no character formats
Microsoft.UI.Text.ITextRange.ParagraphFormat | the RichEditBox holds plain text: there are no paragraph formats
Microsoft.UI.Text.RichEditTextDocument.GetMathML | the RichEditBox does not render or edit math
Microsoft.UI.Text.RichEditTextDocument.SetMathML | the RichEditBox does not render or edit math
```

See also: [support-matrix.md](support-matrix.md) (per-type status), [census.md](census.md),
[samples-coverage.md](samples-coverage.md), the plan [winui3-on-gtk4.md](../plans/winui3-on-gtk4.md) and the
[documentation index](../ReadMe.md).
