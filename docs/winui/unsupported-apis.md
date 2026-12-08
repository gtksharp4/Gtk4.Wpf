# WinRT APIs Gtk4.WinUI does not implement

Gtk4.WinUI runs a WinUI 3 app on GTK 4 on Windows, Linux and macOS. The `Windows.*` and
`Microsoft.Windows.*` namespaces are WinRT projections of Windows-only services, so only the part the corpus census
([census.md](census.md)) showed apps using is implemented. Everything else fails to compile with a bare
"namespace does not exist". To say so up front, the `Gtk4.WinUI` package scans the project's C# sources before
compilation and reports each reference to a known-unsupported namespace or type as diagnostic `GTK4WINUI001`:

```
Program.cs(2,7): warning GTK4WINUI001: 'Windows.Devices.Sensors' is not supported by Gtk4.WinUI: device APIs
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
| `Microsoft.UI.Xaml.Automation` | `AutomationProperties` (all of the projection: the descriptive, relation and landmark attributes too), the pattern identifier classes, `AutomationAnnotation`, the enums and exceptions; `Automation.Peers` (`AutomationPeer`, `FrameworkElementAutomationPeer` and the stock control peers) and the `Automation.Provider` interfaces, served to the UI Automation tree (see "Automation gaps") |
| `Windows.ApplicationModel.Resources`, `Microsoft.Windows.ApplicationModel.Resources` | `ResourceLoader` over the application's `.resw` files |
| `Windows.ApplicationModel.Activation` | `StartupTaskActivatedEventArgs`, `ActivationKind`, `ApplicationExecutionState`, `IActivatedEventArgs`, `ILaunchActivatedEventArgs`, `IProtocolActivatedEventArgs`, `IFileActivatedEventArgs`, `IStartupTaskActivatedEventArgs`, `LaunchActivatedEventArgs`, `ProtocolActivatedEventArgs`, `FileActivatedEventArgs` |
| `Microsoft.Windows.AppLifecycle` | `AppInstance`, `AppActivationArguments`, `ActivationRegistrationManager`; see "Platform services: documented gaps" for what differs |
| `Microsoft.Windows.ApplicationModel.WindowsAppRuntime` | `DeploymentManager`, `DeploymentResult`, `DeploymentStatus`, `DeploymentInitializeOptions`: `GetStatus` and `Initialize` answer `DeploymentStatus.Ok`, because the layer needs no Windows App Runtime install |
| `Windows.Foundation.Metadata` | `ApiInformation` (reflection over the layer; contracts answered up to `UniversalApiContract` 7.0 and `FoundationContract` 3.0) |
| `Windows.Graphics.Imaging` | `BitmapDecoder` (PNG, JPEG, GIF, BMP, TIFF: frames, `GetPixelDataAsync`, `GetSoftwareBitmapAsync`, `BitmapTransform` of scale, flip, rotation and crop), `BitmapEncoder` (the same formats, several frames for GIF and TIFF, transcoding), `SoftwareBitmap` (Bgra8, Rgba8, Gray8; `CopyToBuffer`, `CopyFromBuffer`), `PixelDataProvider`, `BitmapFrame`, `BitmapCodecInformation`, the pixel, alpha, flip, rotation, interpolation, colour and EXIF enums. EXIF orientation and colour management are not applied |
| `Windows.Storage.Streams` (buffers) | `IBuffer`, `Buffer` (`Length` and `Capacity`), `WindowsRuntimeBufferExtensions` (`AsBuffer`, `AsStream`, `ToArray`, `CopyTo`, `GetByte`, `IsSameData`), `FileIO` and `PathIO` `ReadBufferAsync`/`WriteBufferAsync` |
| `Windows.Storage.Search` | `QueryOptions`, `StorageFileQueryResult`, `IStorageQueryResultBase`, `CommonFileQuery`, `FolderDepth`, `IndexerOption`, `DateStackOption`, `SortEntry`; folder and item query results are not implemented |
| `Microsoft.UI.Xaml` (drag and drop) | `UIElement.CanDrag`, `AllowDrop`, `DragStarting`, `DragEnter`, `DragOver`, `DragLeave`, `Drop`, `DropCompleted`, `StartDragAsync`, `DataPackageView.Properties`; in-app only |
| `Windows.Storage.Streams` (references) | `RandomAccessStreamReference` from a file, a stream or a `file:`, `ms-appx:`, `ms-appdata:`, `http:` or `https:` URI; `DataPackage.SetBitmap`, `SetStorageItems` and `DataPackageView.GetBitmapAsync`, `GetStorageItemsAsync` (in-process); `Clipboard.IsHistoryEnabled` and `IsRoamingEnabled` answer false |
| `Windows.Foundation.Collections` | `ValueSet` (values limited to WinRT value types, as the real one), `PropertySet`, `IPropertySet`, `IObservableMap<K, V>`, `IObservableVector<T>` |
| `Windows.Globalization` | `Language` (tag, display and native names, ISO 639-2 `AbbreviatedName`, `Script`, `LayoutDirection`), `ApplicationLanguages` (`Languages`, `ManifestLanguages`, in-memory `PrimaryLanguageOverride`, which also starts the `ResourceLoader` lookup), `CalendarIdentifiers`, `ClockIdentifiers`, `DayOfWeek` |
| `Windows.ApplicationModel.Core` | `AppRestartFailureReason` |
| `Windows.Globalization.NumberFormatting` | `INumberFormatter`, `INumberFormatter2`, `INumberParser`, `DecimalFormatter` |
| `Windows.UI.Core` | `CorePhysicalKeyStatus`, `CoreInputDeviceTypes`, `CoreVirtualKeyStates`, `CoreCursor`, `CoreCursorType` |
| `Windows.Graphics.Printing`, `Windows.Graphics.Printing.OptionDetails`, `Microsoft.UI.Xaml.Printing` | `PrintManager` (`ShowPrintUIAsync` opens the GTK print dialog; `PrintManagerInterop`), `PrintTask`, `PrintTaskOptions`, `PrintTaskOptionDetails` with custom item-list, toggle and text options and the page range option, `PrintDocument` with `Paginate` and `AddPages`; a page prints as the raster of its element through `Gtk.PrintOperation`. No print preview |
| `Microsoft.Windows.AppNotifications`, `Microsoft.Windows.AppNotifications.Builder` | `AppNotificationBuilder` (toast XML), `AppNotificationManager` over `GNotification` where it reaches a desktop (Linux, macOS: title and body only); none on Windows, where `IsSupported()` is false and `Setting` is `Unsupported` |
| `Microsoft.Windows.BadgeNotifications` | `BadgeNotificationManager` records the badge; nothing is drawn |
| `Windows.Storage.Streams` (DataReader, DataWriter) | `DataWriter` (all `Write*` members, byte order, UTF-8 and UTF-16 strings, `StoreAsync`, `FlushAsync`, `DetachBuffer`, `DetachStream`) over the streams the layer creates; `DataReader` (`FromBuffer`, `LoadAsync`, all `Read*` members, byte order, UTF-8 and UTF-16 strings, `DetachBuffer`, `DetachStream`) over the streams the layer creates |
| `Windows.Storage` (thumbnails and image properties) | `StorageFile.GetThumbnailAsync` (a PNG `StorageItemThumbnail`: the image scaled down for PNG, JPEG, GIF, BMP and TIFF files, a generic drawn file icon of type `Icon` for any other file), `StorageItemContentProperties.GetImagePropertiesAsync` (`ImageProperties`: width and height from the file header; title, rating, keywords and date taken kept in the process; no EXIF), `CachedFileManager` and `FileUpdateStatus` (local files complete at once) |
| `Windows.Storage.Pickers` (`SuggestedSaveFile`) | `FileSavePicker.SuggestedSaveFile` gives the dialog its name and folder |
| `Microsoft.UI.Windowing` (displays) | `DisplayArea` (`Primary`, `FindAll`, `GetFromPoint`, `GetFromRect`, `GetFromWindowId`, `GetFromDisplayId`, `OuterBounds`; `WorkArea` equals `OuterBounds` and the first monitor is primary, as GTK 4 reports neither; logical pixels; `CreateWatcher` follows the monitor list), `CompactOverlayPresenter` (sizes the window to Small, Medium or Large and restores it; GTK cannot keep it on top) |
| `Windows.UI.Popups` | `MessageDialog` over `Gtk.AlertDialog` (up to three `UICommand`s, default and cancel index, `InitializeWithWindow`), `UICommand`, `IUICommand`, `UICommandSeparator`, `Placement` and `PopupMenu` (up to six commands as a `MenuFlyout` over the content of the current window at a point or next to a selection; dismissing the menu gives null) |
| `Windows.Globalization.DateTimeFormatting` | `DateTimeFormatter` (templates and field enums over the .NET culture data of the first language: field order and separators come from the long and short date patterns, so a combination without a culture pattern is joined with spaces; the calendar is always Gregorian, `NumeralSystem` is stored, the time zone abbreviation is the initials of the zone name) and the format enums |
| `Windows.Storage.Compression` | `Compressor`, `Decompressor`, `CompressAlgorithm`: every algorithm but the null one is Deflate (Xpress at the fastest level, the others at the optimal one), in a container of the layer (signature, algorithm byte), so a stream is read back by the `Decompressor` of this layer, not by Windows; the block size is ignored; works over the streams of this layer and `RandomAccessStream.CopyAsync` |
| `Windows.System.UserProfile` (implemented part) | `GlobalizationPreferences` (languages, region, currency, clock and week start from the current culture; the `TrySet` methods return false) and `UserInformation` (display name is the user name, principal name and domain on a domain-joined machine; first and last name, SIP address and account picture are empty or null; no account picture setters) |
| `Windows.Storage.Streams` (`RandomAccessStream`) | `CopyAsync` and `CopyAndCloseAsync` between the streams of this layer |
| `Windows.System.Threading` | `ThreadPool.RunAsync` with a real priority queue (High before Normal before Low), `WorkItemHandler`, cancellation before the start and through the status; `TimeSliced` is accepted and has no effect |
| `Windows.Globalization.NumberFormatting` (rounders) | `IncrementNumberRounder`, `SignificantDigitsNumberRounder`, `RoundingAlgorithm` (all eleven algorithms, rounded as decimals), `DecimalFormatter.NumberRounder` |
| `Windows.ApplicationModel.DataTransfer` (HTML) | `HtmlFormatHelper.CreateHtmlFormat` and `GetStaticFragment` (clipboard HTML 1.0, UTF-8 byte offsets) |
| `Windows.UI.ViewManagement`, `Windows.Devices.Input` | `AccessibilitySettings` (`HighContrast` from the GTK theme name or the contrast preference, `HighContrastChanged`), `KeyboardCapabilities`, `MouseCapabilities`, `TouchCapabilities` from the GDK seat (button count and wheels are assumed for a mouse, as GDK does not report them), `PenDevice` |
| `Windows.Devices.Geolocation`, `Windows.ApplicationModel.Contacts` | `Geopoint`, `BasicGeoposition`, `IGeoshape` (values only, no locator); `Contact` (names, notes and pictures; `PersonPicture.Contact` gives the initials when `Initials` and `DisplayName` give none) |
| `WinRT` | `CastExtensions.As<T>` (a managed cast; no COM) |
| `Windows.UI.StartScreen` | `JumpList` and `JumpListItem`: `IsSupported()` is false; `SaveAsync` and `LoadCurrentAsync` keep the list in memory for the process |
| `Windows.Media.Core`, `Windows.Media.Playback`, `Microsoft.UI.Xaml.Controls.MediaPlayerElement`, `MediaTransportControls` | `MediaSource` (URI, file, stream), `MediaPlayer` and `MediaPlayerElement` over `Gtk.MediaFile`; the Windows GTK runtime has no decoder, so there `MediaFailed` reports `SourceNotSupported` and the transport controls show play and seek disabled. `MediaTransportControls` (play and pause, seek, volume and mute, stop, skip, repeat, zoom, compact layout) follows the player; the engine cannot change the playback rate and the player has no playlist, so the fast buttons take `FastPlayFallbackBehaviour`, and the playback rate and track buttons stay disabled; there is no `ThumbnailRequested` preview and no ControlTemplate parts |
| `Microsoft.Windows.Storage` | `ApplicationData` (`GetDefault`, `GetForUnpackaged`) and `ApplicationDataContainer` |
| `Windows.Foundation` (memory) | `MemoryBuffer` (no COM byte access) |
| `Microsoft.UI.Input` | `InputKeyboardSource.GetKeyStateForCurrentThread` |
| `Microsoft.Windows.ApplicationModel.Resources` | `ResourceManager`, `ResourceMap`, `ResourceContext`, `ResourceCandidate` over the same `.resw` files |
| `Microsoft.Windows.Foundation` | `DecimalValue` (the OLE DECIMAL layout), `DecimalHelper` (conversions with the round-to-even and overflow rules of the Windows App SDK helper, locale parsing and formatting, arithmetic, `Round`, `Clamp`), `DecimalExtensions` |
| `Microsoft.Windows.Globalization` | `ApplicationLanguages` over the same state as `Windows.Globalization.ApplicationLanguages` |
| `Microsoft.Windows.System` | `EnvironmentManager` (process scope everywhere; user and machine scope through the Windows registry) |
| `Microsoft.Windows.System.Power` | `PowerManager` read from the OS (Windows `GetSystemPowerStatus` and the power overlay, Linux `/sys/class/power_supply` and the ACPI platform profile, macOS IOKit), with the changed events raised from a 2 s poll |
| `Microsoft.Windows.ApplicationModel.WindowsAppRuntime` (version) | `RuntimeInfo`, `ReleaseInfo` (2.7.0), `WindowsAppRuntimeVersion`, `RuntimeCompatibilityOptions` and `RuntimeCompatibilityChange` (`Apply` records the options and changes nothing) |
| `Microsoft.Windows.ApplicationModel.DynamicDependency` | `Bootstrap` (`Initialize`, `TryInitialize` and `Shutdown` succeed and load nothing), `PackageVersion`, the options and enums; `PackageDependency.Create` fails (no package manager) |
| `Microsoft.Windows.AppLifecycle` (registration) | `ActivationRegistrationManager`: protocol, file type and startup activation, written per user (registry keys on Windows, XDG desktop entries on Linux, a launch agent on macOS) |
| `Microsoft.Windows.Security.AccessControl` | `SecurityDescriptorHelpers` and `AppContainerNameAndAccess` (Windows only) |
| `Microsoft.Windows.Management.Deployment`, `Microsoft.Windows.PushNotifications`, `Microsoft.Windows.Media.Capture` | the shapes, with the documented failures listed under "Platform services: documented gaps" |
| `Microsoft.UI.Xaml.Controls.WebView2`, `Microsoft.Web.WebView2.Core` | `WebView2` with the `CoreWebView2` subset: navigation, scripts, web messages, history, settings, virtual host mapping and their events; `CoreWebView2Environment` and its options. Rendered inside the GTK window by Edge WebView2 on Windows, WebKitGTK 6.0 on Linux and WKWebView on macOS ([`webview2.md`](webview2.md)); where the engine is missing `EnsureCoreWebView2Async` fails with a `COMException` of HRESULT 0x80070002 and the element stays an empty placeholder. Not offered: cookies, downloads, printing, frames, host objects, web resource interception, permissions, profiles, dev tools window |

Some namespaces are implemented in part: `Windows.Graphics.Imaging`, `Windows.Globalization`, `Windows.UI.Core`, `Windows.ApplicationModel.Resources`,
`Windows.ApplicationModel.Core`, `Microsoft.Windows.ApplicationModel.Resources`, `Microsoft.Windows.AppLifecycle`,
`Windows.Graphics.Printing`, `Microsoft.Windows.AppNotifications`, `Microsoft.Windows.BadgeNotifications`,
`Windows.UI.StartScreen`, `Windows.Media.Core`, `Windows.Media.Playback`, `Windows.System.Threading`, `Windows.System.UserProfile`,
`Windows.Globalization.DateTimeFormatting`,
`Windows.ApplicationModel.Contacts`, `Windows.Devices.Geolocation`, `Windows.Devices.Input`, `Windows.Storage.Provider`,
`Windows.UI.ViewManagement` and
`Windows.Foundation.Metadata`. The scanner does not report a `using` of such a namespace, nor a use of an implemented
type in it (`UnsupportedWinRtScanner.ImplementedTypes`); it reports a qualified use of any other type below it.

Differences from Windows that apps can see:

- `ApplicationData.Current` and `Package.Current` work without MSIX packaging (on Windows they throw for an
  unpackaged app). Data lives in `<local application data>/Packages/<name>_<publisher id>/`.
- `Clipboard.GetContent` returns what this process put on the clipboard (GTK 4 reads the clipboard asynchronously),
  and `ContentChanged` reports only this process's changes.
- Input and output stream interfaces carry no `ReadAsync`/`WriteAsync`; use `AsStream()` (`DataReader` reads the streams the layer creates). `IBuffer` is only the `Buffer` of this layer and `AsBuffer`.
- `FrameworkElement.MeasureOverride` and `ArrangeOverride` take effect only on a class that derives directly from
  `Panel`; on a subclass of `Grid`, `StackPanel`, `Canvas`, a control or a plain `FrameworkElement` they are not called
  (a Debug trace says so once), and the value `ArrangeOverride` returns is ignored (the final size is used).
- Drag and drop works inside the app only (`CanDrag`, `AllowDrop`, `StartDragAsync`); `Windows.ApplicationModel.DataTransfer.DragDrop.Core` is not implemented.
- `StandardDataFormats` string values and the `(2)` suffix of `GenerateUniqueName` follow the Windows behaviour as
  documented; they are not checked against the Windows runtime.
- Completion handlers and `await` continuations run on the thread pool when the caller has no synchronisation context.

## Not implemented

| Namespace or type | Why |
|---|---|
| `Windows.Devices` | device APIs (Bluetooth, geolocation, sensors, USB) have no portable GTK equivalent; `Windows.Devices.Geolocation.Geopoint`, `BasicGeoposition` and the `Windows.Devices.Input` capabilities are implemented |
| `Windows.Media` | media capture and speech APIs are not implemented; `Windows.Media.Core.MediaSource` and `Windows.Media.Playback.MediaPlayer` are |
| `Windows.Networking` | WinRT sockets, connectivity and push notifications are not implemented; use System.Net |
| `Windows.Security.Credentials` | WinRT credentials and the credential locker are not implemented; use System.Security |
| `Windows.Security.Authentication` | WinRT web authentication and account providers are not implemented |
| `Windows.Security.Authorization` | app capability access is not implemented |
| `Windows.Security.EnterpriseData` | enterprise data protection is not implemented |
| `Windows.Security.ExchangeActiveSyncProvisioning` | device identity for Exchange ActiveSync is not implemented |
| `Windows.Security.DataProtection` | user data protection is not implemented |
| `Windows.Security.Cryptography.Certificates` | certificates are not implemented; use System.Security.Cryptography.X509Certificates |
| `Windows.Security.Cryptography.DataProtection` | DataProtectionProvider is not implemented; use System.Security.Cryptography |
| `Windows.Web` | WinRT web and HTTP clients are not implemented; use System.Net.Http |
| `Windows.Data.Html` | HtmlUtilities is not implemented |
| `Windows.Data.Pdf` | PDF rendering is not implemented |
| `Windows.Data.Text` | WinRT text segmentation and the Unicode character helpers are not implemented |
| `Windows.Data.Xml.Xsl` | XsltProcessor is not implemented; use System.Xml.Xsl |
| `Windows.Globalization` | WinRT globalization types other than `Language`, `ApplicationLanguages`, the identifiers, `DayOfWeek`, the number formatters of `NumberFormatting` and the `DateTimeFormatter` family are not implemented; use System.Globalization |
| `Windows.Gaming` | gaming and gamepad APIs are not implemented |
| `Windows.Services` | Windows services (maps, store) are not implemented |
| `Windows.Perception` | mixed reality APIs are not implemented |
| `Windows.Management` | Windows management APIs are not implemented |
| `Windows.Graphics.Imaging` | thumbnails, bitmap properties, `BitmapBuffer`, HEIF, WebP, JPEG XR and ICO are not implemented; `BitmapDecoder`, `BitmapEncoder` and `SoftwareBitmap` are |
| `Windows.Graphics.Printing` | the standard option details (copies, media size and so on) and print tickets are not implemented; `PrintManager`, `PrintTask`, `PrintTaskOptions` and the custom option details are |
| `Windows.Storage.Search` | the folder and item query results, content indexing and query change tracking are not implemented; `QueryOptions` and `StorageFileQueryResult` are |
| `Windows.ApplicationModel.DataTransfer.DragDrop.Core` | `CoreDragDropManager` and the core drag and drop interop are not implemented; use `UIElement.CanDrag`, `AllowDrop` and `StartDragAsync` |
| `Windows.Graphics.Capture` | screen capture is not implemented |
| `Windows.Graphics.Display` | display information is not implemented |
| `Windows.Foundation.Metadata` | the metadata attributes are not implemented; ApiInformation is |
| `Windows.Foundation.Diagnostics` | WinRT diagnostics are not implemented |
| `Windows.ApplicationModel.Background` | background tasks are not implemented |
| `Windows.ApplicationModel.Contacts` | the contact store, pickers and the contact list types are not implemented; `Contact` is, with its names and pictures |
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
| `Windows.ApplicationModel.DataTransfer.DataTransferManager` | the share contract is not implemented |
| `Windows.Storage.AccessCache` | StorageApplicationPermissions are not implemented: paths stay valid, no token is needed |
| `Windows.Storage.Provider` | cloud file providers are not implemented; `FileUpdateStatus` is |
| `Windows.System.Threading` | `ThreadPoolTimer` and the other timers are not implemented; `ThreadPool` is |
| `Windows.System.Power` | power state APIs are not implemented |
| `Windows.System.Profile` | system profile APIs are not implemented |
| `Windows.System.UserProfile` | only `GlobalizationPreferences` and `UserInformation` are implemented; the other user profile APIs are not |
| `Windows.System.RemoteSystems` | remote systems are not implemented |
| `Windows.System.Diagnostics` | process diagnostics are not implemented; use System.Diagnostics |
| `Windows.System.Display` | display requests are not implemented |
| `Windows.UI.Notifications.Management` | the user notification listener is not implemented |
| `Windows.UI.Notifications.Preview` | the toast occlusion preview is not implemented |
| `Windows.UI.Notifications.ToastCollection` | toast collections are not implemented |
| `Windows.UI.Notifications.ToastCollectionManager` | toast collections are not implemented |
| `Windows.UI.Notifications.ToastNotificationManagerForUser` | per-user notification managers are not implemented; use ToastNotificationManager |
| `Windows.UI.Notifications.TileFlyoutUpdater` | tile flyouts are not implemented |
| `Windows.UI.StartScreen` | secondary tiles are not implemented; `JumpList` is, and `JumpList.IsSupported()` is false |
| `Windows.UI.Core` | CoreWindow and CoreDispatcher are empty types, only so `Window.CoreWindow` and `Window.Dispatcher` (always null, as in WinUI 3) can be declared (CorePhysicalKeyStatus is implemented); use DispatcherQueue |
| `Windows.UI.Composition` | `CompositionObject`, `CompositionBrush`, `Visual`, `ContainerVisual` and `Compositor` are empty types with no public constructor, present only so `ICompositionSupportsSystemBackdrop` and the `ContentIsland`/`ChildSiteLink` system-visual members can be declared; the layer cannot create any of them |
| `Windows.UI.Input` | UWP input types are not implemented; use Microsoft.UI.Input |
| `Windows.UI.ViewManagement` | `UISettings` and `ApplicationView` are not implemented; `AccessibilitySettings` is |
| `Windows.UI.WebUI` | WebUI is not implemented |
| `Windows.UI.Xaml` | this is UWP XAML; WinUI 3 uses Microsoft.UI.Xaml |
| `Microsoft.Windows.AppLifecycle` | only part of the activation behaviour: only launch and protocol activations can be redirected between instances and `Restart` restarts nothing; see "Platform services: documented gaps" |
| `Microsoft.Windows.ApplicationModel.DynamicDependency` | `PackageDependency.Create`, `CreateForSystem`, `GetFromId`, `GetFromIdForSystem` and `Add` need the Windows package manager and throw ERROR_NOT_SUPPORTED (`Bootstrap` and the version and option types work) |
| `Microsoft.Windows.Security.AccessControl` | `SecurityDescriptorHelpers` builds app container security descriptors and is Windows only |
| `Microsoft.Windows.AppNotifications` | only part of the API is implemented (`NotificationInvoked` is never raised (no click activation on any OS); on Linux and macOS only title and body are shown, not buttons, inputs, images or progress updates; no standard toast background tasks) |
| `Microsoft.Windows.PushNotifications` | push notifications need the Windows Push Notification Service: `PushNotificationManager.IsSupported()` is false and `CreateChannelAsync` fails; see "Platform services: documented gaps" |
| `Microsoft.Windows.BadgeNotifications` | only part of the API is implemented: `BadgeNotificationManager` records the badge and has no visible effect |
| `Microsoft.Windows.Management.Deployment` | package deployment needs the Windows package manager: every operation fails with ERROR_NOT_SUPPORTED; see "Platform services: documented gaps" |
| `Microsoft.Windows.Media.Capture` | there is no camera capture dialog: `CameraCaptureUI.CaptureFileAsync` completes with null, as when the user cancels; see "Platform services: documented gaps" |
| `Microsoft.Windows.ApplicationModel.Background` | background tasks are not implemented |
| `Microsoft.Windows.ApplicationModel.Resources` | `ResourceLoader` and `ResourceManager` with `ResourceMap` of string resources are implemented; qualifiers, files and embedded data are not |
| `CommunityToolkit.WinUI` | the Windows Community Toolkit for WinUI binds the real Windows App SDK; its package is removed by the conversion |
| `Microsoft.Xaml.Interactivity` | the WinUI XAML Behaviors package binds the real Windows App SDK; its package is removed by the conversion |
| `Microsoft.Xaml.Interactions` | the WinUI XAML Behaviors package binds the real Windows App SDK; its package is removed by the conversion |
| `Microsoft.Graphics.Canvas` | Win2D binds Direct2D and the real Windows App SDK; its package is removed by the conversion |

## Data, interop and framework helpers: documented gaps

- `ICustomPropertyProvider` and `IBindableCustomPropertyImplementation`: a binding path step on such a source (and an
  indexer, by `int` or `string` key) is resolved through the provider first; a name the provider answers with null falls
  back to reflection. Nothing else in the layer (`x:Bind`, `Binding.Source` helpers) walks providers differently.
- `ISelectionInfo` on an `ItemsSource`: the list re-reads `GetSelectedRanges()` whenever its items change and passes each
  selection change to `SelectRange` and `DeselectRange` as maximal contiguous ranges. `IsSelected(int)` is never called by the
  layer. The source must be the `ItemsSource` itself (not wrapped in a `CollectionViewSource`).
- `IItemsRangeInfo` on an `ItemsSource`: `RangesChanged` is raised after scroll, resize, load and item changes with the items
  whose realized containers intersect the viewport; the tracked range is that range plus the same count on each side (WinUI
  sizes it by `ItemsStackPanel.CacheLength`). `Dispose` is called when the source is replaced; not when the list is unloaded.
- `IBindableObservableVector`: `VectorChanged` carrying an `IVectorChangedEventArgs` is applied item by item; any other
  argument re-reads the source.
- `CustomXamlResourceLoader`: `{CustomResource key}` calls `GetResource(key, objectType, propertyName, propertyType)` of
  `Current` at the time the markup is applied (compiled markup and `XamlReader.Load`). The type names are CLR full names.
  Compiled markup calls the protected `GetResource` through reflection (the app assembly cannot call a protected member of
  another assembly's class). The base `GetResource` throws a `XamlParseException`.
- `XamlBinaryWriter.Write` always throws `PlatformNotSupportedException` after checking its arguments: XBF is the binary
  format of the Windows XAML engine, and the layer compiles XAML to C#. `IXamlBindScopeDiagnostics`, `FullXamlMetadataProviderAttribute`,
  the `MUX*` attributes and the two animatable attributes are build-time markers; nothing reads them. `XamlOptionalChanges`
  stores the changes; the layer has no behaviour that depends on them.
- `Application.ResourceManagerRequested`: raised once, at the first `x:Uid` lookup after a handler exists (as in WinUI, the
  custom manager is the XAML framework's, so a `ResourceLoader` never sees it); the returned manager answers the `x:Uid`
  keys it has (asked as `Resources/{uid}/{property}` in `MainResourceMap`), the `.resw` files answer the rest.
  `Application.RequiresPointerMode` is not in the 2.7.0 projection (only the enum is), so it is not offered.
- `ConnectedAnimation.SetAnimationComponent`: the layer draws no default connected animation; the custom animation of a
  component (`OffsetX`, `OffsetY` on the visual `Offset`, `CrossFade` on `Opacity`, `Scale`) is started on the destination
  element's visual by `TryStart`. A group is started as given.
- `Frame.NavigateToType` with `FrameNavigationOptions`: the options override the stack recording and the transition for that
  navigation only.
- `SoftwareBitmapSource` takes `Bgra8` bitmaps with premultiplied or ignored alpha (a copy of the pixels at the call);
  `SurfaceImageSource` and `VirtualSurfaceImageSource` are transparent bitmaps of their pixel size (the Direct2D/Direct3D
  interop, `ISurfaceImageSourceNative`, is Windows-only COM and not part of the managed projection) and are not shown beyond
  8192 pixels a side or 64 MiB; `VirtualSurfaceImageSource` has no partial drawing. `XamlRenderingBackgroundTask` can be derived but its
  `OnRun` is never called by the layer (no background task host).
- `MediaTransportControls.ThumbnailRequested`: raised when the pointer enters the seek slider, once per entry (no position);
  the image the handler passes (directly or after a deferral) is shown in a popup above the slider until the pointer leaves.
- `SuspendingEventHandler`, `EnteredBackgroundEventHandler` and `LeavingBackgroundEventHandler` exist with their argument types
  (`Windows.ApplicationModel`); the 2.7.0 `Application` has no such events and the layer raises none.
  `MediaFailedRoutedEventArgs` is never raised by the layer's own media. `AppWindow.SetIcon(IconId)` and its taskbar and title bar
  variants are not offered (see `Win32Interop` below).

## Automation gaps

The engine's UI Automation tree is the in-process one of `Gtk4.PresentationFramework`; the WinUI layer answers it through
`WinUIPeerBridge` and `PatternBridge`.

- Patterns the bridge carries both ways between the peer and the engine tree: invoke, toggle, value, range value, selection,
  selection item, expand/collapse, scroll, scroll item, grid, grid item, table, table item, window, transform, text. The engine has
  no provider interface for dock, multiple view, item container, virtualized item, drag, drop target, styles, annotation,
  spreadsheet, spreadsheet item, transform 2, text edit, text child, synchronized input, custom navigation and object model: a
  peer that provides them serves them to WinUI callers (`GetPattern`, `Navigate`), the engine's tree does not list them.
- `ITransformProvider2`, `ITextProvider2` and `ITextRangeProvider2` of a custom peer reach the engine as their base interface
  (`ITransformProvider`, `ITextProvider`, `ITextRangeProvider`): zoom, the caret range, annotation ranges and the range context
  menu are served to WinUI callers only. `ITextRangeProvider.FindAttribute` and `GetAttributeValue` take the attribute ids of
  the engine's text pattern.
- A custom `ITableProvider` or `ITableItemProvider` is also the grid pattern for the engine tree, as in UI Automation: when the
  peer does not implement `IGridProvider` / `IGridItemProvider` too, the grid members answer 0 rows and columns, a span of 1,
  and `GetItem` throws `NotSupportedException`.
- The attributes `AutomationProperties` stores for which the engine's accessibility tree has no attribute (full description,
  landmark type, localized landmark type, culture, `IsPeripheral`, `IsDataValidForForm`, level, position and size in set,
  described-by, flows-to, flows-from, annotations, item type, localized control type, access key) are answered by the peer
  (`Get*Core`), raised as property-changed events when a client listens, and read by an in-process client through the peer's
  `GetPositionInSet`, `GetSizeOfSet` and `GetLevel`; the GTK accessibility tree does not show them. Level, position and size in
  set follow the attached property while it is greater than 0, and the engine's answer (-1) otherwise. `GetCulture` is the
  attached LCID, else the UI culture of the thread.
- `AutomationProperties.AutomationControlType` replaces the control type of the peer while it is not `Custom`.
- `AutomationPeer.ShowContextMenu` and `RaiseTextEditTextChangedEvent`: see the peer members below.
  `GetElementFromPoint` takes the coordinates `GetPeerFromPoint` takes. The text
  pattern is served for `TextBox`, `TextBlock` and `RichTextBlock`; the latter two use the engine's flat text provider
  (one range, no selection support while `IsTextSelectionEnabled` of the control is false), not the line layout WinUI's
  text adapter serves: lines and paragraphs split at line feeds only (soft wraps are ignored), the visible range is the
  whole text, `RangeFromPoint` returns the start, `GetAttributeValue` always answers not supported (no font name, size or
  weight) and `ScrollIntoView` does nothing; `PasswordBox` is a value only;
  `RichTextBlockOverflow` has no text pattern.
- `ElementNotEnabledException` and `ElementNotAvailableException` carry the engine's exception of the same name as inner
  exception when a pattern of the engine's tree throws it, and the other way for a custom provider that throws them.

## Text and typography fallbacks

Implemented types whose behaviour has a documented gap:

- `Typography` (attached properties): the values of a `TextBlock`, `RichTextBlock` or text element go to Pango `font_features`
  (OpenType tags). A font that lacks a feature draws the text unchanged, as in WinUI. They are not inherited by content of other
  elements, and `ContentPresenter`, `Control` and other hosts of text do not read them.
- `TextPointer`: `Offset` counts characters (a run its text, a line break, an `InlineUIContainer` and the gap between two
  paragraphs one each), not the symbols of the WinUI text tree, so an element start and its content start have the same
  offset. `ContentStart`, `ContentEnd`, `ElementStart` and `ElementEnd` of an element are null outside a text control.
  `GetCharacterRect` is all zero until the control is laid out.
- `TextBlock` / `RichTextBlock` selection (`Select`, `SelectAll`, `SelectedText`, `SelectionStart`, `SelectionEnd`,
  `SelectionChanged`, `CopySelectionToClipboard`): a model only. The engine draws no selection highlight and the user cannot select
  the text with the pointer. A change of the text drops the selection.
- Text members added by the text lane. Real behaviour: `CharacterSpacing` and `FontStretch` (on `TextBlock`, `RichTextBlock`
  and `TextElement`: Pango `letter_spacing` and `font_stretch` span attributes; a stretch needs a font that has a face of that
  width, and the spacing is a part of the font size), `TextReadingOrder` on `TextBlock`/`RichTextBlock` (`DetectFromContent`
  leaves the direction to the first strong character), `TextBlock.BaselineOffset` and `RichTextBlock.BaselineOffset` (0 until
  laid out), `TextHighlighters` on `TextBlock`, `IsTextTrimmed(Changed)` and `ContextMenuOpening` on both blocks,
  `TextBox` undo and redo (`CanUndo`, `CanRedo`, `Undo`, `Redo`, `ClearUndoRedoHistory`; an own history, Ctrl+Z, Ctrl+Y and
  Ctrl+Shift+Z are handled in PreviewKeyDown and a `Text` set from code clears the history), `CharacterCasing`,
  `GetRectFromCharacterIndex`, `SelectionHighlightColor` and `SelectionHighlightColorWhenNotFocused` on `TextBox` and
  `RichEditBox` (a CSS provider on the GTK text child), `Language` and `Run.FlowDirection`, `PasswordBox.SelectAll`, and the
  `RichEditTextRange` / `RichEditTextDocument` members (clipboard, `GetPoint`, `GetRect`, `GetRangeFromPoint`, undo, `ChangeCase`,
  `FormattedText` as a detached copy of the text and formats, `Link` stored per character and drawn underlined and blue, and
  `Gravity`, which only picks the run an empty range reads its character format from (Inward follows the start's forward gravity, Outward reads backward: a reading of the
  documentation, not checked against WinUI): ranges do not follow edits made through
  other ranges, so a gravity has no other effect; the box does not open a link on click), and the access keys of `TextElement`
  (they join the display mode of `UIElement.AccessKey`; a `Hyperlink` clicks, any other text element only raises `AccessKeyInvoked`).
  Two GTK limits: the position of a character in a single-line box is estimated when the text is scrolled (GTK does not
  expose the scroll offset; the caret is taken as at the right edge), and a multi-line box loses its selection when a
  single-line entry takes the focus (GTK, seen in the pixel tests), and on Linux (X11) so does a single-line box, so no
  unfocused selection is left to colour then.
- Stored only (no engine behaviour to drive): `IsColorFontEnabled`, `IsTextScaleFactorEnabled` (the layer has no text scale
  factor), `SelectionFlyout`, `SelectionHighlightColor` on `TextBlock`, `RichTextBlock` and `PasswordBox` (their selection is a
  model or has no colour hook), `IsSpellCheckEnabled`, `IsTextPredictionEnabled`, `PreventKeyboardDisplayOnProgrammaticFocus`,
  `InputScope`, `TextReadingOrder` on `TextBox`, `RichEditBox` and `PasswordBox`, `RichTextBlock.LineHeight` and `TextIndent`,
  `Block.LineHeight`, `Block.Margin`, `Block.TextAlignment`/`HorizontalTextAlignment`, `TextElement.AllowFocusOnInteraction`,
  `RichEditTextDocument.DefaultTabStop`, `AlignmentIncludesTrailingWhitespace`, `IgnoreTrailingCharacterSpacing`,
  `RichEditBox.ClipboardCopyFormat`. `Description` and `HeaderTemplate` of `TextBox`, `RichEditBox` and `PasswordBox` follow
  the `Header` convention: drawn only by a custom `ControlTemplate`. `ProofingMenuFlyout` is always null and
  `GetLinguisticAlternativesAsync` returns an empty list (no spell checker). The `KeyTip*` members of `TextElement` are stored
  only: the layer draws key tips for `UIElement` access keys, not for text elements.
- Not implemented: `RichEditTextRange.InsertImage` (the box holds no inline images) and `TextConstants` (its values are not
  in the metadata).
- `Hyperlink` focus (`Focus`, `FocusState`, `GotFocus`, `LostFocus`, `IsTabStop`): real, through the focus link of the GTK
  label that shows the links (Tab walks it in document order and GTK draws the focus rectangle). `Focus` steps that navigation to
  the link, so it needs a shown block; the events and `FocusState` follow Tab, `Focus` and the block losing focus (Tab is seen
  after the key, in an idle callback). `IsTabStop` false on every link of a block takes the block out of the Tab order, but one
  link among several cannot be skipped. `TabIndex` and `XYFocus*` are stored (links are visited in document order, and arrows do
  not move between links); `ElementSoundMode` is stored (no element sounds). `FocusManager.GetFocusedElement` and the
  `FocusManager` focus events report the text control, not the link (`Hyperlink.FocusState` reports the link). A rebuild of the
  inlines keeps a focused link focused without raising events.
- `TextHighlighterBase` is an empty `DependencyObject` subclass (the real `TextHighlighter` derives from `Object` in the
  projection). The `XamlRoot` setter of `TextElement` is used only while the element is in no text control.
- `ChangeCase` of a range maps the text to lower or upper case (invariant culture); `LetterCase` has no toggle value.
- `LineStackingStrategy`, `TextLineBounds` and `OpticalMarginAlignment` (on `TextBlock`, `RichTextBlock` and, for the first,
  `Block`): stored. A GTK label has no line-box or side-bearing control, so lines keep their natural boxes.
- `Hyperlink.UnderlineStyle`: stored; the GTK label draws the underline of a link itself.
- `Glyphs`: drawn by the WPF engine's Glyphs (Pango). `Indices`, `IsColorFontEnabled` and `ColorFontPaletteIndex` are stored and not
  applied; the font file of `FontUri` is not loaded (the default sans family is drawn when its family name cannot be read).
- `ColorPaletteResources`: each color is stored under its `System...Color` key together with the brushes the layer's built-in
  Fluent resources make from that color. Like WinUI, the Fluent control brushes (`ControlFillColorDefaultBrush`...) are not made
  from the palette, so only controls that use the `SystemControl...` brushes follow it.
- `Application.FocusVisualKind`, `Application.HighContrastAdjustment`, `UIElement.HighContrastAdjustment`,
  `UIElement.CompositeMode`: stored. The layer draws one kind of focus visual, does not recolor elements in a high contrast
  theme, and composites every element source-over (`MinBlend` needs the backdrop, which a GTK snapshot does not offer).

## Composition fallbacks

Implemented types whose behaviour has a documented gap (the type exists, so it is not in the lists above):

- `CompositionPath` / `CompositionPathGeometry`: only the geometries of `Microsoft.UI.Xaml.Media` (made by the layer)
  draw. A path over any other `IGeometrySource2D` (a custom source, a Win2D `CanvasGeometry`) is accepted and draws
  nothing, with no error.
- `ElementCompositionPreview.GetElementVisual`: `Offset` starts at zero and is a **delta** from the layout position,
  not the layout position as in WinUI; `Size` follows the element (updated on its size change) but layout does not
  write `Offset`, so an implicit `Offset` animation with `this.FinalValue` does not run when layout moves the element.
  `UIElement.Rotation` is the animation target `Rotation` (degrees) of the element's visual.
- `CompositionSurfaceBrush` / `CompositionMaskBrush` / `CompositionVisualSurface`: drawn by the Cairo renderer. Surfaces are
  `LoadedImageSurface`, `CompositionVisualSurface` and the drawing surfaces below; `SnapToPixels` rounds the placement of the image to whole
  pixels of the painted area. The first half of an interpolation mode names the filter that magnifies and the second the one
  that minifies (Nearest or bilinear); there are no mip maps, so the Mip part is ignored. A zero `SourceSize` of a visual surface takes the visual size and
  the source visual's own offset is left out.
- `DropShadow`, `LayerVisual`: the shadow is the alpha of its source blurred with a Gaussian of sigma `BlurRadius / 2` (three
  box passes) by the Cairo renderer, within the visual size plus the blur extent; the Z of `Offset` is stored. A `LayerVisual`
  casts the shadow of its children (`SourcePolicy` does not change that); its `Effect` is drawn (see "Composition effects, lights and surfaces").
  Only `DropShadow` is drawn by `SpriteVisual.Shadow`.
- `RectangleClip`, `CompositionGeometricClip`: drawn, with the transform properties of `CompositionClip` (matrix, scale,
  rotation about the centre point, offset less anchor; `AnchorPoint` is read in pixels, as for the gradient brushes and surface brushes; Windows may read it normalized to the size, which was not verified) applied to the clip shape. A geometric clip fills the non-zero rule
  and ignores the trim properties (they trim strokes only); a path geometry over an unreadable source
  clips everything.
- `RedirectVisual`: draws the source tree at its own origin (the source offset and anchor left out, as in a visual surface).
- `CompositionRadialGradientBrush`: a zero radius paints the last stop. The transform properties of the linear and radial
  gradient brushes move, scale and rotate the gradient in the painted area.
  `CompositionNineGridBrush`: parts are sampled bilinearly, so a pixel next to a part boundary blends with its neighbour.
- Natural motion: `BounceScalar/Vector2/Vector3NaturalMotionAnimation` use a constant `Acceleration` and `Restitution` (limited
  to 0.999) with this layer's defaults 9.8 and 0.8; the real defaults are not in the metadata. Spring and bounce run on
  `Vector3`, `Vector2` and `float` properties, not on a component of a vector for the Vector2 and Vector3 kinds.
- `PathKeyFrameAnimation`: paths blend only when both are made of the same figures and line, Bezier, quadratic Bezier or arc
  segments; otherwise the earlier path holds until the next key frame.
- `InitialValueExpressions`: applied only to key frame animations, when they start; an expression that fails to parse or
  evaluate, or that yields another type than the property, leaves the current value.
- `CompositionCommitBatch`: ends at the next tick of the animation clock. `CompositionCapabilities`: `AreEffectsSupported` is true,
  `AreEffectsFast` false (the effects run on the CPU) and `Changed` never fires. `CompositionApiInformation.ApiVersion` is 1 (the
  version number of the Windows compositor is not documented in the metadata).
- `XamlCompositionBrushBase.CompositionBrush`: painted by shapes and elements that draw their brush with Cairo (`Shape.Fill`,
  `Stroke`); `OnDisconnected` is never called and a change is shown at the next repaint.
- `ThemeShadow`: a drop shadow of the element's pixels sized by `Translation.Z`, not cast onto `Receivers`.
- Theme animations and transitions (`Microsoft.UI.Xaml.Media.Animation`): the 16 theme animations (`FadeIn`, `FadeOut`, `PopIn`,
  `PopOut`, `PointerDown`, `PointerUp`, `Reposition`, `DrillIn`, `DrillOut`, `SplitOpen`, `SplitClose`, `SwipeBack`, `SwipeHint`,
  `DragItem`, `DragOver`, `DropTargetItem`) move, scale and fade their targets with `UIElement.Translation`, `Scale` and an
  overlay on `Opacity`, with Fluent curves and round durations, not Microsoft's measured motion. `SplitOpen` and `SplitClose` cross-fade
  the two panes and slide the content (there is no element clip), and store `ClosedLength`, `OpenedLength` and `OffsetFromCenter`.
  The theme transitions run for: `Panel.ChildrenTransitions` and `ItemsControl.ItemContainerTransitions` (a child added to a loaded
  panel enters, a removed child leaves while it stays in the panel for the exit, a child moved by layout slides from its old place;
  `EntranceThemeTransition` also plays when the panel loads), `UIElement.Transitions` (enter transitions when the element loads,
  `RepositionThemeTransition` and `ReorderThemeTransition` when layout moves it, not for an element with its own `RenderTransform`),
  `ContentControl.ContentTransitions` and `ContentPresenter.ContentTransitions` (the new content element enters, not content a data
  template realises, and not in a templated `ContentControl` unless its presenter binds `ContentTransitions`), and
  `NavigationThemeTransition` on a `Frame` that has it in `ContentTransitions` (only the entering page is animated; a `Frame` without
  it swaps pages at once). `EntranceThemeTransition.IsStaggeringEnabled` delays each child a panel receives in one pass by 83 ms
  (up to 10 steps: the layer's step, WinUI does not document it) and holds it hidden until its turn; `CommonNavigationTransitionInfo.IsStaggeringEnabled`
  (and its `IsStaggerElement` attached property) is stored only. `ContentThemeTransition` and `PopupThemeTransition` default to
  offset 0, so they fade. `ContinuumNavigationTransitionInfo` plays the entrance.
- `CompositionGeometry` trim (`TrimStart`, `TrimEnd`, `TrimOffset`): trims the stroke of a shape to a window of the outline
  (fractions of the whole length, the figures one after the other, the window wrapping past the end); the fill is not
  trimmed (the metadata does not say whether Windows trims it). Trimming a closed figure leaves the cut ends with the cap,
  the join at the wrap is not stroked as one line.
- `Image.GetAlphaMask`, `Shape.GetAlphaMask` and `TextBlock.GetAlphaMask` return a `CompositionSurfaceBrush` over a snapshot of what the
  element draws
  (the bitmap of an `Image` stretched as its `Stretch`; the glyphs and own underline of a `TextBlock` at its last
  layout size, without embedded `InlineUIContainer` elements; the fill and stroke of a `Shape` at its last layout
  size, drawn scaled down above 4096 px on a side or 16 million pixels in all, as a bitmap larger than a drawing
  surface is); a later change of the element does not reach it. An `Image` without a bitmap (none yet, an
  SVG) gives a brush that paints nothing. `Shape.GeometryTransform` is the stretch matrix of the shape (identity for
  `Stretch.None` and for `Rectangle` and `Ellipse`).
- `RadialGradientBrush.InterpolationSpace`: Hsl and linear spaces are drawn as 16 sRGB sub-stops per segment.
- `CompositionTarget`: `Rendering` and `Rendered` come from the WPF layer's 16 ms frame callback; `SurfaceContentsLost` never fires.
- `Microsoft.UI.Content`: `XamlRoot.ContentIsland` follows the window (size, GTK scale factor, visibility, window and display ids; the layout direction is the window surface's, not the content's `FlowDirection`). `ContentIsland.GetByVisual` does not resolve the visual of an element in the window (element visuals are not parented to the island root); `ContentIsland.Create` and `ChildSiteLink` place a child island's root visual in the placement visual (size, transform, pointer hit testing, visibility from the link). `ContentIsland.RequestSize` is only recorded (`ContentSiteView.RequestedSize`); the window origin of `ContentCoordinateConverter` is `AppWindow.Position`. Site bridges (`DesktopChildSiteBridge`, `DesktopAttachedSiteBridge`, `DesktopPopupSiteBridge`) are `ChildSiteLink`s under the window island; their `WindowId`s never resolve through `AppWindow.GetFromWindowId`. `SystemBackdrop` on a `DesktopWindowXamlSource` is only stored, popups are clipped to their window, and `ContentSiteEnvironment` changes reach the island but nothing reads the OS settings. Content of a `DesktopWindowXamlSource` or `XamlIsland` is placed in the overlay of the parent window, so its elements get the parent window's `XamlRoot` (its `ContentIsland`, `Size` and `Changed`), not one of the hosting island. `IsHitTestVisibleWhenTransparent` and `SystemBackdrop` (a `Windows.UI.Composition` brush the layer cannot make) are kept and read back: the island root is hit tested as a whole and no backdrop material is drawn behind it. `GetAutomationHostProvider` returns what the island's `AutomationProviderRequested` handlers supply (the same object a site reads as `ChildSiteLink.AutomationProvider`). `CreateForSystemVisual`, `FindAllForSystemCompositor`, `GetBySystemVisual` and `ChildSiteLink.CreateForSystemVisual` take a `Windows.UI.Composition` visual or compositor, which the layer can declare (empty types with no public constructor) but never make: a null argument is an `ArgumentNullException`, a system visual would be a `PlatformNotSupportedException` (none can exist), `FindAllForSystemCompositor` finds no island and `GetBySystemVisual` gives null. Not implemented: `FrameworkView` and `FrameworkViewSource` (they need `CoreApplicationView` and `CoreWindow`, the UWP window model this layer has no counterpart for).
- `UIElement.Transform3D` (`CompositeTransform3D`, `PerspectiveTransform3D`): drawn as a CSS `matrix3d()` about the element's top-left corner (the centers are in pixels), after `RenderTransform`; a `Projection` on the same element is applied outside it. The order is scale, rotation X, Y, Z, translation about the center (WinUI does not document it). A `PerspectiveTransform3D` gives depth to the `CompositeTransform3D` of its descendants (nearest ancestor only, vanishing point at its center moved by `OffsetX/Y`; the element carrying it is drawn flat); a `Depth` of 0 or less, or no perspective ancestor, draws a parallel projection. A window on the Cairo renderer skips 3D nodes, so there the element is drawn with the flat map of the matrix (rotation and scale in the screen plane, no depth cue); hit testing follows the untransformed element. The vanishing point is computed from the managed layout (slots, margins, alignment), so it ignores a `RenderTransform` of the ancestors between the element and the perspective. Nested `CompositeTransform3D` elements are flattened per element: only the outermost one takes the perspective (GTK composes the matrices); the `RenderTransform` keeps its own `RenderTransformOrigin`.
- `Microsoft.UI.Composition.Scenes`: the whole model exists and `SceneVisual` is drawn by a software rasterizer (see `SceneRasterizer`). The camera, the light and the shading are this layer's, because Composition does not document them: y up, +z toward the viewer, a viewer 3 units from the plane z = 0, one unit is half the smaller side of the visual; one fixed directional light plus ambient (a Lambert term). Metallic, roughness, normal and occlusion inputs and factors are stored and not evaluated; there are no specular highlights, shadows or antialiasing; a triangle with a vertex at or behind the viewer is dropped; only triangle lists and strips are drawn (points, lines and an undefined topology are stored and not drawn; the topology defaults to undefined). Attributes are read in R32G32B32(A32)Float (Vertex, Normal), R32G32Float (TexCoord0/1), R32G32B32A32Float, R32G32B32Float or R8G8B8A8UIntNormalized (Color) and R16UInt or R32UInt (Index); another format is stored and ignored. `SceneSurfaceMaterialInput` reads `LoadedImageSurface` and `CompositionVisualSurface` pixels for the base color and the emissive input (the key of `UVMappings` is the input's name, `BaseColorInput` or `EmissiveInput`, and an input without an entry reads TexCoord0). A scene larger than 2048 px is rasterized at a reduced size and scaled.
- `UIElement.Rotation`, `Scale`, `CenterPoint`, `TransformMatrix`: the element's visual transform, composed after its
  `RenderTransform` (about `RenderTransformOrigin`); `RotationAxis` and the z parts are stored, the engine draws in 2D.
- `Microsoft.UI.Composition.Interactions`: `InteractionTracker` is a real state machine (idle, interacting, inertia, custom
  animation) on the animation clock, and its owner callbacks and `ValuesChanged` are raised synchronously (the real ones are
  asynchronous). Not in the metadata, so chosen here: `MinPosition`/`MaxPosition` start at zero and `MinScale`/`MaxScale` at 1;
  the decay rate is the part of the velocity lost per second (0.95 when null; nearer 1 stops sooner, as documented); input that ends always passes through inertia (even with no velocity); inertia ends below 2 px/s (2 %/s for the scale); custom animations are clamped to the ranges;
  `ManipulationRedirectionMode` starts at `CapableTouchpadOnly`, the source modes at `Disabled`, the rails off and every axis of
  `PointerWheelConfig` enabled; the `centerPoint` of `TryUpdateScale*` is a point of the content at scale 1 that stays under the
  viewport; a request that arrives in inertia or in a custom animation stops it (idle) unless it starts a motion; a second
  custom animation request does not raise `CustomAnimationStateEntered` again. Real WinUI redirects touch only; the layer redirects the left mouse button of `TryRedirectForManipulation` (engine has no touch), and the trackers start interacting and the element captures the mouse only after a 4 px move, and not at all when every source mode is disabled. Input of a `VisualInteractionSource` comes
  only from the engine's mouse events on the element of the visual (`ElementCompositionPreview.GetElementVisual`): a drag
  after `TryRedirectForManipulation`, the wheel (a notch carries 48 px by inertia, Shift scrolls X, Ctrl scales by 0.1 per
  notch about the pointer). The engine delivers no pinch or touch manipulation, and a touchpad is not told apart from a wheel,
  so `CapableTouchpadOnly` never feeds anything; chaining applies to the wheel only (Auto: the notch is left unhandled at the
  end of the range, Always: never handled, Never: always handled). A source of a visual that has no element takes no input.
  `InteractionTrackerInertiaMotion` is evaluated each frame as the axis position and ends with the natural decay;
  `InteractionTrackerInertiaNaturalMotion` ignores the animation's `InitialValue` and `InitialVelocity`.
  `IsPositionRoundingSuggested` is true while inertia is slower than 100 px/s and after it. `StartAnimation("Position")` on a
  tracker is not blocked (the real one rejects it): use `TryUpdatePositionWithAnimation`. `VisualInteractionSource.CreateFromIVisualElement` works for the layer's elements (`IVisualElement2`); another
  `IVisualElement` throws `ArgumentException`.
- Primitives (`Microsoft.UI.Xaml.Controls.Primitives`): `ScrollContentPresenter` wraps its content in an inner `ScrollViewer` (bars off; line 16, wheel 48, page = viewport; `ScrollOwner` and `SizesContentToTemplatedParent` are stored) and is not used by the layer's own templates (GTK scrolls natively). `PivotPanel` reports left-edge snap points. `SwapChainPanel` has no DirectX swap chain (a `Grid` with `CompositionScale*`); `SwapChainBackgroundPanel` is a plain `Grid`; `RevealListViewItemPresenter` draws as `ListViewItemPresenter` (no reveal). `AutoSuggestBoxHelper`/`ComboBoxHelper` `KeepInteriorCornersSquare` and `CommandBarFlyoutCommandBarAutomationProperties.ControlType` are stored only. `MapControl` and the `Map*` types are implemented over the Azure Maps web control ([`mapcontrol.md`](mapcontrol.md)). `TreeViewList` is a `ListView` of `TreeViewItem` rows that shows the nodes it is given (content, depth, expansion); it does not insert or remove the descendants of a node that expands, which in WinUI is the work of the `TreeView` view model, and the layer's `TreeView` draws its own rows and does not use it.
   `LoopingSelector`,
  `LoopingSelectorItem`, `LoopingSelectorPanel`, `TickBar`, `CalendarPanel`, `CarouselPanel`, `PivotHeaderPanel`,
  `PivotHeaderItem`, `InfoBarPanel`, `ColorSpectrum`, `ColorPickerSlider` have real layout and input but are approximations of
  the Microsoft templates' behaviour: `LoopingSelector` shows an odd number of rows and moves by tap, wheel and keys (no
  inertial scrolling); `TickBar` draws nothing in the layer (the layer's `Slider` is a native widget that hosts no template) unless
  the internal `Bind` connects it to a slider; `CalendarPanel` is a 7-column uniform grid; `CarouselPanel` is a vertical
  looping stack; `PivotHeaderPanel` places its items at their `Canvas.Left` and `Canvas.Top`. `ColorSpectrum` draws a
  256 px picture stretched to the control and keeps its marker inside the picture. The picture is drawn by `ColorPicker` and by a
  `ColorSpectrum` in a `ColorPicker` template, whose parts `ColorSpectrum`, `ThirdDimensionSlider` and `AlphaSlider` are synced.
- Text events: `TextBox.SelectionChanging` and `RichEditBox.SelectionChanging` are raised and can be cancelled. The
  `TextCompositionStarted/Changed/Ended` and `CandidateWindowBoundsChanged` events of `TextBox` and `RichEditBox` exist but are
  never raised (the layer has no IME integration). `TabView.TabDragStarting`, `TabDragCompleted`, `TabDroppedOutside`, `TabStripDragOver`,
  `TabStripDrop` and the `TreeView.DragItems` events exist but are never raised (no drag and drop between elements).
- Template settings: `AppBarButton`, `AppBarToggleButton`, `AppBar`, `MenuFlyoutPresenter`, `ToggleSwitch`, `ToolTip`,
  `NavigationViewItemPresenter` and `CommandBarFlyoutCommandBar` settings hold computed values where the layer can compute them
  (the compact-pane icon widths, the minimal AppBar height, the ToggleSwitch knob travel, the flyout width and height); the other
  members stay 0 (they describe animation distances and clip geometry of Microsoft templates).
- `LayoutInformation`: `GetLayoutSlot` and `GetAvailableSize` read the GTK allocation (widened by the margin) and the last measure
  constraint; `GetLayoutExceptionElement` returns null.

## Composition effects, lights and surfaces

All of it is drawn on the CPU by the Cairo renderer, over the area a brush or layer paints; none of it needs the GPU.

- **Effect graphs** (`Compositor.CreateEffectFactory`, `CompositionEffectFactory`, `CompositionEffectBrush`,
  `CompositionEffectSourceParameter`, `LayerVisual.Effect`). `Windows.Graphics.Effects.IGraphicsEffect` is the real
  interface; the effect classes come from Win2D (`Microsoft.Graphics.Canvas.Effects`), which the layer does not ship
  and whose package the project conversion removes (see `Microsoft.Graphics.Canvas` below and the `GTK4WINUI001` scan). The
  factory reads the graph by **type name and public properties**, so only classes an application defines itself with
  Win2D's names, namespace and shapes (the way the tests do) are recognised, besides `SceneLightingEffect` on its own; an
  unmodified app that uses Win2D's effect classes does not compile after the conversion. The recognised kinds are: `GaussianBlurEffect` (`BlurAmount` is the standard deviation; the edge of the area fades as against a
  transparent border), `ColorMatrixEffect` (`Matrix5x4` fields `M11`..`M54`, row vector, on the straight colour),
  `SaturationEffect` (0 is the luminance grey, 1 the source, values above 1 as 1), `OpacityEffect`, `TintEffect`,
  `BlendEffect` (modes Multiply, Screen, Darken, Lighten, ColorBurn, LinearBurn, ColorDodge, LinearDodge, Overlay, SoftLight,
  HardLight, LinearLight, VividLight, PinLight, HardMix, Hue, Saturation, Color, Luminosity, DarkerColor, LighterColor,
  Difference, Exclusion, Subtract, Division; not Dissolve: D2D draws it with an undocumented per-pixel generator, so
  its pattern cannot be reproduced), `CompositeEffect` (the Porter-Duff modes, Add, Copy;
  not MaskInvert), `ArithmeticCompositeEffect`, `ColorSourceEffect`, `GrayscaleEffect`, `SepiaEffect`,
  `LuminanceToAlphaEffect`, and `Microsoft.UI.Composition.Effects.SceneLightingEffect`. Any other effect, a blend mode
  outside that list or a graph that is cyclic or has a null input makes the factory report `EffectTooComplex` with
  `ExtendedError` set, and `CreateBrush` throws. `BorderMode` of `GaussianBlurEffect` is honoured (Hard
  extends the edge pixels before the blur; the default Soft fades into transparent) and ignored on the other effects; the
  other properties (`Optimization`, `AlphaMode`, `ClampOutput`, `BufferPrecision`, `CacheOutput`) are ignored; the graph is a snapshot taken when the factory
  is made. The effect is evaluated over an area up to 4096 by 4096 pixels (6 million in all); a bigger area paints nothing.
  Animatable properties are the ones named ("EffectName.Property") when the factory is made, animated on the brush or on its
  `Properties`; a value inserted into `Properties` wins over the brush's own. A source parameter without a brush is empty,
  except on `LayerVisual.Effect`, where the rendered children are the image of every such parameter.
- `CompositionBackdropBrush`: shows the pixels already drawn in the same visual tree (and the same opacity group) under the
  painted area. The window content and the host element under the tree are not behind it.
- **Lights** (`AmbientLight`, `DistantLight`, `PointLight`, `SpotLight`, `CompositionLight.Targets`,
  `ExclusionsFromTargets`, `IsEnabled`, `SceneLightingEffect`). A visual lit by at least one light shows its brush times the default light (ambient plus diffuse with `DiffuseAmount` 1, no
  specular; what no light reaches is black), as in Composition; this applies to the brush of a `SpriteVisual` up to the effect
  size cap above (a bigger sprite is drawn unlit), not to a backdrop brush, not to a layer visual's content and not to shapes.
  A brush whose effect graph contains a `SceneLightingEffect` shades itself instead: the effect yields, per pixel, the light that reaches a
  surface facing the viewer (or following the effect's `NormalMapSource`): ambient times `AmbientAmount`, plus diffuse (normal
  against the direction of the light) times `DiffuseAmount`, plus Blinn-Phong specular times `SpecularAmount` with exponent
  `SpecularShine`; both `ReflectanceModel`s shade as Blinn-Phong. A light applies to the targets and their descendants, the
  nearest listed visual up the tree deciding between target and exclusion. The metadata gives no defaults for some
  properties; the layer uses: distant and spot `Direction` (0, 0, -1), spot cone angles both pi (the angle from the direction,
  in radians), `MaxAttenuationCutoff` 0 meaning unlimited. A spot light steps between the inner colour, the outer colour and
  nothing, with no interpolation. `CoordinateSpace` is honoured by the sum of the offsets up the tree; rotation and scale of
  the visuals are not followed, and the `Direction` is not rotated.
- `XamlLight`: the light connects when its owner (the element whose `Lights` holds it) is loaded, or at once if it already is,
  and `OnConnected` / `OnDisconnected` run on load and unload of the owner and on removal from `UIElement.Lights`.
  `AddTargetElement` adds the element's visual to the `CompositionLight.Targets` of every connected light of that id whose
  owner is the element or one of its ancestors, so two panels that each hold a light of one id light only their own targets (a
  target added before a light connects applies on connection). The registries of targets hold elements and brushes weakly,
  and a light that disconnects drops its targets. Deviation from WinUI: the element is lit through its composition visual, so
  the light reaches visual trees hosted on it (`ElementCompositionPreview.SetElementChildVisual`) and not the elements drawn
  with GTK widgets, whereas WinUI lights the targeted element and its children. `AddTargetBrush` records the brush and
  lights nothing.
- **Drawing surfaces** (`CompositionDrawingSurface`, `CompositionVirtualDrawingSurface`, `CompositionMipmapSurface`,
  `CompositionGraphicsDevice`, `ICompositionSurfaceFacade`, `RenderingDeviceReplacedEventArgs`): Cairo images that a
  `CompositionSurfaceBrush` draws, 32 bits per pixel whatever `PixelFormat` and `AlphaMode` say. On Windows an application gets
  the device from `ICompositorInterop` or Win2D's `CanvasComposition` and draws with `BeginDraw`; none of that exists on GTK,
  so **no public API creates a device or puts pixels into a surface** (the layer's own code and tests do, internally) and a
  surface from the public API is empty. `Resize` keeps the overlapping content; a scroll leaves the pixels it exposes with
  their old value (the real ones are undefined); `Trim` of a virtual surface clears the content outside the rectangles; a mipmap
  surface halves down to 1 by 1 and a brush draws level 0. `CaptureAsync` draws the visual from its own top left corner
  without scaling and completes at once; `RenderingDeviceReplaced` never fires (there is no GPU device to lose). One Cairo image
  backs a surface, a virtual one included (Windows uses sparse tiles), so a size beyond 8192 pixels on a side or 16 million
  pixels in all throws `ArgumentOutOfRangeException` (also from `Resize`, `CreateMipmapSurface` and `CaptureAsync`); a brush
  reads the surface's image without a copy.
- **Projected shadows** (`CompositionProjectedShadow` and its caster and receiver types): the silhouette of each caster (its
  `Brush` alpha, else the rendered alpha of its visual) is projected onto the plane of each receiving `SpriteVisual` along the
  light (a shift for a distant light, a scale about the point under a point or spot light), blurred by the height times
  `BlurRadiusMultiplier` within `MinBlurRadius` and `MaxBlurRadius`, and drawn as black at half the light's intensity, clipped
  to the receiver. The height is the difference of the Z offsets up the tree; ambient lights, a light below the caster and a
  caster not above the receiver cast nothing. The real object has no property that attaches it to a visual, so any receiver
  listed in a live shadow shows it. Only the top three casters (`MaxRespectedCasters`, which the metadata does not give) are
  drawn; the multiplier and minimum default to 0 and the maximum to unlimited.
- `CompositorController`: changes apply when made, so `Commit` has nothing to submit and `EnsurePreviousCommitCompletedAsync`
  is complete; `CommitNeeded` fires once for the first change after the controller was made or after `Commit`.
  `Compositor.RequestCommitAsync` completes at once. `CompositionEngine`: the one engine is in process (`TrySetProcessEngine`
  accepts only `InProcess`; `GetForSystemEngine` throws `NotSupportedException`).
- `CompositionDebugSettings` / `CompositionDebugHeatMaps`: the heat maps are not drawn; the calls are accepted and ignored.

## Automation peers: documented gaps

The control peers of `Microsoft.UI.Xaml.Automation.Peers` exist for every control the layer has that has a peer type in 2.7.0 (the tree below the
driver and a UI Automation client sees them through the bridge). Gaps:

- The item data peers (`ItemAutomationPeer`, `SelectorItemAutomationPeer`, `ListViewItemDataAutomationPeer` and its
  siblings) take part in `Realize` (the list scrolls the item into view), `PivotItemDataAutomationPeer` and
  `TreeViewItemDataAutomationPeer` provide `IVirtualizedItemProvider`, and `ItemsControlAutomationPeer`,
  `LoopingSelectorAutomationPeer` provide `IItemContainerProvider.FindItemByProperty`: it builds the item peers of all
  items (realized or not) and compares the property of each (name, automation id, class name, control type, help text,
  item status and type, access and accelerator keys, enabled, offscreen, content and control element, keyboard focus,
  password, required, orientation); any other property matches nothing, and a null property returns the next item.
  `ListViewBaseAutomationPeer` provides `IDropTargetProvider` with an empty `DropEffect` and `DropEffects`, because the
  layer has no drag and drop. `GetChildren` of a list still returns the realized containers' peers, not data peers.
- `AppBarAutomationPeer` supports ExpandCollapse, Toggle and the Window pattern, and so does `ComboBoxAutomationPeer`
  (with Value and Selection; WinUI serves Value only while `IsEditable` is true, the layer serves it on every combo box
  because `SetValue` selects the item by its text); as in WinUI (read against `AppBarAutomationPeer_Partial.cpp` and `ComboBoxAutomationPeer_Partial.cpp`)
  the Window pattern is served only while the bar or the drop-down is open, and it is modal and topmost, not
  maximizable or minimizable, Running and Normal, with `Close` and `SetVisualState` doing nothing (collapse through
  ExpandCollapse). Neither control is a window; `WaitForInputIdle` returns true at once (the UI thread that answers is idle;
  WinUI leaves the value unset) and throws for a negative timeout.
- `AutomationPeer.ShowContextMenu` shows the `ContextFlyout` of the peer's element at the element (`ContextRequested` is
  raised first, on the element and its ancestors with no position, and a handler that handles it keeps the flyout closed; a peer subclass can override `ShowContextMenuCore`). `AutomationPeer.RaiseTextEditTextChangedEvent` validates its arguments and
  raises the engine's text-changed event, which has no payload, so the change type and the changed data do not reach clients.
- `ComboBoxItemDataAutomationPeer.ScrollIntoView` does nothing (the drop-down has no scroll position to move).
  `FlipViewItemDataAutomationPeer.ScrollIntoView` flips to the item, as the view shows one item at a time.
- `PivotItemAutomationPeer` supports SelectionItem (WinUI gives its page peer no patterns and selects through the data
  peer), so a client that finds a page in the tree can select it.
- `RatingControlAutomationPeer` exposes RangeValue (0 to `MaxRating`) and Value (the string of the WinUI peer: "Rating, 3 of 5", "Community Rating, ..." for the placeholder, "Rating Unset"; en-US only, no resource lookup; `SetValue` throws when the control is disabled or read only, where WinUI sets the value anyway) from `GetPattern`, though the projection lists no
  provider interface on the type; `ScrollBarAutomationPeer` answers RangeValue from the bar, the engine element having none.
- `ColorPickerSliderAutomationPeer`, `ColorSpectrumAutomationPeer` (Slider), `LoopingSelectorAutomationPeer` (List:
  Selection is the item in the middle row, Scroll is vertical by item and by screen) and
  `LoopingSelectorItemAutomationPeer` (ListItem: SelectionItem and ScrollItem select the row's item) are the peers of the
  primitives; the column's `FindItemByProperty` returns `LoopingSelectorItemDataAutomationPeer`s (ListItem, named by the
  item's text), whose `Realize` brings the item to the middle row, which selects it (a looping column has no
  scroll position apart from its selection).
  `MenuFlyoutSubItem` has no peer type in 2.7.0 (checked against the real metadata), so it gets the
  generic element peer; `TitleBar` has `TitleBarAutomationPeer` (type TitleBar).
- The control types of the peers of `AnimatedVisualPlayer`, `PersonPicture`, `PipsPager`, `ItemContainer`, `SelectorBarItem`,
  `BreadcrumbBarItem`, `MediaPlayerElement`, `MediaTransportControls`, `ToggleMenuFlyoutItem`, `TeachingTip`, `InfoBar`,
  `ScrollPresenter`, `ColorSpectrum` and the `ListView` and `GridView` header items are read against the peers in the open source of
  microsoft-ui-xaml (the Windows App SDK repository), not against a running Windows App SDK: `TeachingTip` is a Window while it light
  dismisses and a Pane otherwise, `PipsPager` is a Menu with the Selection pattern (the pip of the selected page; one selection,
  required), `PersonPicture` a Text, the header items Group, the two media peers and `MediaPlayerElement` Custom, and
  `ToggleMenuFlyoutItem` a MenuItem (with Toggle), `Expander` a Button, `RadioButtons` and `Hub` a Group, `HubSection` a ListItem,
  `SplitButton` and `ToggleSplitButton` a SplitButton, `SemanticZoom` a SemanticZoom, and `NavigationViewItem` a TabItem in the top
  navigation (the same sweep covered every peer of the controls/dev folder of that repository and the dxaml control peers that
  have a source there). The primitives peers (`ColorPickerSlider`, `LoopingSelector` and its item) are the
  layer's reading.

## Layout and scrolling: documented gaps and fallbacks

- `CalendarView` item styling: the brushes, `CalendarItemBorderThickness`, `CalendarItemCornerRadius`, the `DayItem*`,
  `MonthYearItem*`, `FirstOfMonthLabel*` and `FirstOfYearDecadeLabel*` fonts, margins and alignments, `TodayFontWeight`,
  `BlackoutStrikethroughBrush`, `TodaySelectedInnerBorderBrush` and `CalendarViewDayItemStyle` are drawn (state:
  normal, hover, pressed, selected, today, blackout, disabled = outside MinDate..MaxDate, out of scope, keyboard focus).
  Defaults are the layer's own theme fallbacks, not the generic.xaml values of WinUI (for example the
  item border thickness is 1 (the same as `DefaultCalendarViewStyle` in 2.7.0) and the corner radius 20 for day items; the year and decade cells keep a radius of 4 unless
  `CalendarItemCornerRadius` is set to something else than 20). `HorizontalDayItemAlignment`/`VerticalDayItemAlignment`
  place the day number inside the 40 px cell. Group labels: the first day of a month shows the abbreviated month, January
  of the year view the year and the first year of a decade view `20x0s`. `SelectedDatesProperty` only identifies the
  property (the list itself is `SelectedDates`).
- `ScrollViewer`: `IsDeferredScrollingEnabled` (a thumb drag always moves the content at once),
  `IsHorizontalRailEnabled`/`IsVerticalRailEnabled` (GTK has no touch rails),
  `CanContentRenderOutsideBounds` (the viewer always clips) and `ReduceViewportForCoreInputViewOcclusions` (no input
  pane) are stored only. On `ListView`, `GridView` and `ListBox`, which scroll through their own viewer, the attached scroll bar visibilities and
  modes, `IsScrollInertiaEnabled` and the two chaining flags act on that viewer; setting a visibility to the attached
  property's default (Disabled horizontal, Visible vertical) is not seen, the list keeps its own default (the layer has no
  per-type default override); `BringIntoViewOnFocusChange` and the other options are stored only on a list. `IsScrollInertiaEnabled` drives the kinetic scrolling of the GTK scrolled window.
  `IsHorizontalScrollChainingEnabled`/`IsVerticalScrollChainingEnabled` set to false keep (best effort; only the predicate
  is unit-tested, no real wheel event is injected) a wheel scroll that the viewer
  cannot use (it is at the end of an enabled axis) from moving the parent viewer. `BringIntoViewOnFocusChange` scrolls a
  keyboard-focused element of the content into view. `DirectManipulationStarted` is raised when the view starts to move
  (wheel, thumb, programmatic) and `DirectManipulationCompleted` after 150 ms without movement. `TopHeader`, `LeftHeader`
  and `TopLeftHeader` stay in place (margins that follow the offsets, not a composition clip) and are not part of
  `ExtentWidth`/`ExtentHeight`; a text content (not a `UIElement`) is shown without headers; focus into a header does not
  scroll. The read-only metric identifiers (`ExtentWidthProperty`, `HorizontalOffsetProperty`...) are updated when the
  peer reports a scroll or a layout change; `InvalidateScrollInfo` forces a new measure and refresh.
- Panels: `Border.BackgroundTransition`, `Panel.BackgroundTransition`, `Grid.BackgroundSizing`, `StackPanel.BackgroundSizing`
  and `Border.BackgroundSizing` are stored only (the peer paints the background under the border).
  `Border.ChildTransitions` plays the entrance transitions for a child set on a loaded border;
  `ItemsPresenter.HeaderTransitions`/`FooterTransitions` for a header or footer that appears on a loaded presenter.
  `StackPanel` reports snap points from the current child sizes (regular: the first child's size plus `Spacing`) and
  `GetInsertionIndexes` from the child midpoints; `ItemsPresenter` passes the snap points of its panel on, moved by the
  header's height. `ItemsStackPanel` and `ItemsWrapGrid` realize every child: `FirstCacheIndex`/`LastCacheIndex` are the
  first and last child, `CacheLength` is stored, `FirstVisibleIndex`/`LastVisibleIndex` come from the viewport of the
  scroll viewer the panel is in (-1 before layout), `ScrollingDirection` is the direction of the latest scroll.
  `AreStickyGroupHeadersEnabled` is stored only (group headers scroll away with their group).
  `GroupHeaderPlacement` (Top or Left) and `GroupPadding` of the items panel shape the group items of a grouped control.
- `ItemsControl.ItemContainerStyleSelector` chooses a style per container while `ItemContainerStyle` is not set.
  `DatePickerFlyoutItem` is an `ICustomPropertyProvider` for `PrimaryText` and `SecondaryText`.

## Input: documented gaps and fallbacks

- `AccessKeyManager` and `UIElement.AccessKey`: Alt pressed and released alone (or `EnterDisplayMode`), and Alt with an
  access key, drive display mode, narrowing, scopes (`IsAccessKeyScope`, `AccessKeyScopeOwner`), `AccessKeyDisplayRequested`,
  `AccessKeyDisplayDismissed` and `AccessKeyInvoked`, and the default action (a button clicks, a toggle toggles, anything else
  takes focus). The layer draws the key tip (a small card with the access key text over the window content, hit-test transparent, never taking
  focus) of every element that matches the typed characters, placed by `KeyTipPlacementMode`, `KeyTipTarget` and the
  `KeyTip*Offset` properties; the metadata gives no geometry, so Auto is Bottom and the card is centred on the chosen edge, and the
  card always shows the whole access key. `Control.IsTemplateKeyTipTarget` is stored, the presenter does not read it. Text
  elements with an access key take part in display mode but get no drawn tip.
  `KeyboardAcceleratorPlacementMode` and `KeyboardAcceleratorPlacementTarget` are
  stored, nothing reads them. Only the window content is walked: elements in popups, flyouts and menus are not found. `AreKeyTipsEnabled`
  false turns access keys off altogether (display mode and Alt with a key), which is this layer's reading of the property.
- `FocusManager.TryMoveFocusAsync` and `TryFocusAsync` do the work on the calling thread and return a completed operation.
  Directional moves rank the candidates by GTK widget bounds relative to the window content; `XYFocusNavigationStrategy.Auto`
  prefers a candidate in the projection of the start and falls back to the nearest in the direction (WinUI picks by input
  device). `FocusManager.GettingFocus`, `LosingFocus`, `GotFocus` and `LostFocus` see the focus changes of elements inside
  windows only.
- `UIElement.ProcessKeyboardAccelerators` and `OnKeyboardAcceleratorInvoked`: raised from the element a key press came from
  up through its ancestors; the `Invoked` handlers of the accelerator run first, then `OnKeyboardAcceleratorInvoked`, then
  the default action.
- `ManipulationStarting` is raised on the press of an element whose `ManipulationMode` has a translate mode (not None or
  System) and that has a handler; `Mode` decides what the manipulation does. `Container` and `Pivot` are kept for the handler but positions stay relative to the element and there is no
  rotation. `ManipulationInertiaStarting` is never raised (the layer has no inertia).
- `InputDesktopResourceCursor` and `InputDesktopNamedResourceCursor` map the standard `IDC_*` cursors to GTK cursors; any other
  resource shows the arrow. `InputCursor.CreateFromCoreCursor` gives the system cursor of a standard `CoreCursorType`; a `Custom` type gives an `InputCustomCursor` (the real type has no public member and no other way to be made), which shows the arrow because the app resource it names cannot be loaded on GTK. `PointerPoint.GetCurrentPoint(1)` reads the mouse (position in the window the pointer was last over; any other pointer id throws), and `GetTransformedPoint` runs the position through a transform. `GestureRecognizer.ProcessInertia` does nothing (no inertia). `GestureRecognizer.ProcessMouseWheelEvent` raises a started, updated and completed manipulation per wheel step from `MouseWheelParameters` (vertical translation by `PageTranslation.Y` per notch, Shift horizontal by `CharTranslation.X`, Control scale by `DeltaScale`, Control and Shift rotation by `DeltaRotationAngle`, each gated on its `GestureSettings` manipulation flag): the real per-notch rules are not in the metadata, so this mapping is the layer's reading and the parameters keep their zero defaults (a zero parameter produces nothing). `PenDeviceInterop.FromPointerPoint` and `PenDevice.GetFromPointerId` find no pen: pointer input is the mouse.
- `InputPointerSource`, `InputKeyboardSource` and `InputFocusController` (`GetForIsland`) work from the window that hosts the
  island. The pointer is the mouse (`DeviceKinds` is Mouse); `PointerRoutedTo`, `PointerRoutedAway` and
  `PointerRoutedReleased` are never raised. `PointerPredictor.GetPredictedPoints` returns no points. Key states report Down
  or None, and Locked for Caps Lock, Num Lock and Scroll Lock when the GDK keyboard device reports them on (read through `gdk_device_get_*_lock_state`, which GtkSharp4 does not bind; unreadable counts as off). `InputFocusController.DepartFocus` asks the parent island, which raises `NavigateFocusRequested` and
  then moves focus into its content; a window island has no parent and answers NotMoved.
- `InputNonClientPointerSource`: Caption rectangles are the `AppWindowTitleBar` drag rectangles, the drawn caption buttons raise the pointer events of their region, and `WindowRectChanged` follows every `AppWindow` position or size change, programmatic ones included, with a `MoveSizeOperation` that is a guess (`Move`, or `SizeBottomRight` for a size-only change); the move-size events and `WindowRectChanging` are never raised (the window manager owns the move). `InputActivationListener` and `InputLightDismissAction` follow the window activation. `InputFocusNavigationHost` works for XAML content shown by the layer. `CrossSliding` and `ManipulationInertiaStarting` are never raised; `InputPreTranslateKeyboardSource.GetForIsland` gives one source per island; the real type has no managed member besides it (a native host sets its handler over COM), so its hook is internal: it runs before `InputKeyboardSource` and before any element sees a key down or up of the window, and a hook that handles the key stops it there.
- `Microsoft.UI.Input.DragDrop` drives drags over the islands of one window with the mouse; there is no operating system drag, so nothing crosses programs. `DragUIOverride` is stored, not drawn; the drag image passed to `SetDragUIContentFromSoftwareBitmap` is accepted and ignored.

## Platform services: documented gaps

The Windows App SDK platform namespaces (`Microsoft.Windows.*`) that have no counterpart on GTK, and what the layer
answers instead of faking success:

- **`Microsoft.Windows.System.Power.PowerManager`**: on Windows `DisplayStatus`, `UserPresenceStatus`, `SystemSuspendStatus`
  and `SystemIdleStatusChanged` come from the system's power notifications (the same settings as the Windows App SDK:
  session display state, session user presence, suspend and resume, idle background task). Elsewhere `SystemSuspendStatus`
  stays `Uninitialized` and `SystemIdleStatusChanged` is never raised (no suspend or idle-task notification is read), and
  `DisplayStatus.Dimmed` is Windows only. Linux reads the DPMS state of the enabled, connected DRM connectors (a machine with no
  connector information, such as a container or Xvfb, is `On`) and gives `Absent` while systemd-logind reports the session
  as not the active one of its seat (a locked screen is not seen); macOS reads whether the main display sleeps and has no
  presence source (always `Present`). On Linux and macOS the events come from the two-second poll. A machine without a battery reports `BatteryStatus.NotPresent`, 100 %
  and `TimeSpan.MaxValue`. `EnergySaverStatus` is `Disabled` where the system has no energy saver. The macOS source
  (IOKit) has not been run on a Mac.
- **`Microsoft.Windows.System.EnvironmentManager`**: `IsSupported` is true on Windows only; the user and machine scopes
  throw `PlatformNotSupportedException` elsewhere. `AreChangesTracked` is false (change tracking belongs to packaged apps).
- **`DynamicDependency`**: `Bootstrap` does nothing because the Windows App SDK ships inside the app;
  `PackageDependency.Create`, `CreateForSystem`, `GetFromId`, `GetFromIdForSystem` and `Add` throw a `COMException` with
  ERROR_NOT_SUPPORTED. `RuntimeCompatibilityOptions.Apply` records the options and changes no behaviour.
- **`Management.Deployment`**: every `PackageDeploymentFeature` and `PackageVolumeFeature` is unsupported, no package is
  ready, provisioned or pending, and every operation completes with `PackageDeploymentStatus.CompletedFailure` and a
  `COMException` with ERROR_NOT_SUPPORTED, except an operation on an empty `PackageSet`, which has nothing to do. The
  three validators cannot read an AppX package object and reject every package.
- **`PushNotifications`**: `PushNotificationManager.IsSupported()` is false, `Register` throws, `CreateChannelAsync`
  completes with `PushNotificationChannelStatus.CompletedFailure`, `PushReceived` is never raised. `PushNotificationReceivedEventArgs`
  has `Payload`, `GetDeferral` (a deferral that counts until completed) and `Canceled`, which only the (absent) host raises.
- **`Media.Capture.CameraCaptureUI`**: no capture dialog; `CaptureFileAsync` completes with null (a cancelled capture).
- **`ActivationRegistrationManager`**: on Linux a file type is resolved to a MIME type through the shared MIME database (an
  unknown extension is an `ArgumentException`) and the supported verbs are ignored; on macOS only startup activation (a launch
  agent) can be registered, and schemes and file types throw `PlatformNotSupportedException` because the app bundle declares them.
- **`AppInstance`**: the key is owned through a per-user lock file in the temp directory, which the operating system
  releases when the process ends; a later process gets an instance with `IsCurrent` false. Only launch and protocol
  activations can be redirected, over a per-user named pipe (other kinds throw `NotSupportedException`).
  `Restart` gives up the key, starts the program again with the arguments as its command line (through the `dotnet` host
  when the process runs under it) and ends the process; it returns `AppRestartFailureReason.Other` when the program could not be
  started, and never the other reasons (`InvalidUser`, `NotInForeground`, `RestartPending` are not something a plain process
  can tell). The new process sees an ordinary launch, not a restart activation.
- **Activation kind of a registered start**: `ActivationRegistrationManager` writes a kind marker into the registered
  command line, as the Windows App Runtime does: `"exe" ----ms-protocol:<uri>` for a scheme, `"exe" ----ms-file <paths>`
  for a file type and `"exe" ----ms-startup:<taskId>` for startup (registry commands, XDG `Exec` lines and the
  launch agent's `ProgramArguments`). `AppInstance.GetActivatedEventArgs` turns a leading marker into a `Protocol`,
  `File` or `StartupTask` activation; any other command line is a `Launch`. Only `----ms-protocol` is the real
  runtime's form; the file and startup markers are this layer's, and XDG passes the files of a multi-file open as separate arguments.
  A process started by hand with such an argument sees the same activation.
- **`Security.AccessControl.SecurityDescriptorHelpers`**: Windows only (app container SIDs); `PlatformNotSupportedException` elsewhere.
- **`ApplicationModel.Background.BackgroundTaskBuilder`** keeps its trigger, entry point CLSID and conditions, and `Register`
  fails with a `COMException` ERROR_NOT_SUPPORTED: registering a task needs the Windows background task host and a package
  identity. `BackgroundTaskRegistration.AllTasks` and `AllTaskGroups` are empty, `BackgroundActivated` of a
  `BackgroundTaskRegistrationGroup` is never raised, and no `BackgroundTaskRegistration` is ever handed to an app.
  `BackgroundTaskRegistration.AppEnergyUsePredictionContribution` and `TaskLastThrottledInStandbyTimestamp` are not provided.
- **`Microsoft.Windows.Storage.ApplicationData`**: `GetForPackageFamily` throws a `COMException` ERROR_NOT_SUPPORTED (there
  are no packages) and `GetForUser` knows one user, the account the process runs as (`Windows.System.User.GetDefault`, whose `NonRoamableId` is `domain\user` and which has no account properties, picture, age consent or watcher): it gives the `GetDefault` data, and any other user is a `COMException` ERROR_NOT_SUPPORTED. `MachineFolder` is null
  (`IsMachinePathSupported` is false). The publisher cache folders have no manifest to declare them: any single-segment name is
  accepted, kept at `<local application data>/<publisher>/PublisherCache/<name>` for `GetForUnpackaged` (shared by the products
  of one publisher) and below the app data root for `GetDefault`.
- **`ColorHelper.ToDisplayName`** gives the English name of the `Colors` property with the colour's value, or of the nearest
  one by RGB distance, and "Transparent" for alpha 0: the Windows list of colour names is not available to the layer, so
  names of in-between colours can differ from Windows.
- **`Win32Interop`**: a monitor handle is the handle of the GDK monitor, and a `DisplayId` carries the same value, since GTK
  has no HMONITOR; an icon handle is remembered when `GetIconIdFromIcon` sees it and given back by `GetIconFromIconId`.
  `AppWindow.SetIcon(IconId)` and the taskbar and title bar variants are not provided (an HICON cannot be drawn on GTK).
- **`AppWindow.Create`** makes an empty top-level window, owned by the window of `ownerWindowId` when one is given.
  `OverlappedPresenter.RequestedStartupState` is the show state of the process startup info on Windows (maximized or
  minimized from a shortcut) and Restored elsewhere; `ShowOnceWithRequestedStartupState` applies it on its first call.
  `MoveAndResize(rect, displayArea)` places the rectangle relative to the display (no work area on GTK: its bounds).
- **Composition constants**: `AnimationController.MinPlaybackRate` and `MaxPlaybackRate` and `Compositor.MinGlobalPlaybackRate`
  and `MaxGlobalPlaybackRate` are the whole `float` range (`-float.MaxValue` and `float.MaxValue`): the metadata does not
  give the numbers, and the layer clamps no playback rate. `SetTarget(WindowId, CompositionTarget)` of `MicaController`,
  `DesktopAcrylicController` and `ISystemBackdropController` returns false and attaches nothing (GTK cannot draw the
  material); the `CoreWindow` overload is not declared (no UWP window model), and `Windows.UI.Composition.CompositionTarget`
  is an empty class with no public constructor, as `CompositionBrush` is.
- **`ElementCompositionPreview.GetPointerPositionPropertySet`** gives a set with a Vector3 `Position` only (the pointer over the
  element, updated on every move, kept when the pointer leaves).

## Items controls and list members: documented gaps

- `ListViewBase.IsSwipeEnabled`, `ShowsScrollingPlaceholders` and `SetDesiredContainerUpdateDuration` are stored only: the layer
  has no touch swipe gesture, realizes every container with its content at once (no placeholder phase) and has no
  container update budget. `IsDragSource()` is always false (no drag and drop of list items). `SelectRange` in a mode
  that holds one item selects the first item of the range; `SelectRange` and `DeselectRange` go through the same
  selection change as a tap, so an `ISelectionInfo` source is told.
- `ListViewBase.IsMultiSelectCheckBoxEnabled` switches the check box of the Multiple mode (the `MultiSelectEnabled`
  visual state of the item template); the Extended mode shows no check boxes, as WinUI does without touch.
  `HeaderTransitions` and `FooterTransitions` are the `Transitions` of the header and footer hosts, so they play the
  theme transitions when the header or footer first loads.
- `TreeViewList` shows the nodes it is given (see Primitives above); its peers are `TreeViewListAutomationPeer` and
  `TreeViewItemDataAutomationPeer`. `IItemContainerMapping` is implemented by `ItemsControl` (and so by every list).
- `RatingItemImageInfo` draws the image of each state; a state without an image shows `Image`, and an unset item without
  `UnsetImage` shows nothing. Pointer-over and pointer-over-placeholder follow the item under the pointer (the
  placeholder variant applies when there is no value and a placeholder value is set).
- `Primitives.MonochromaticOverlayPresenter` draws the silhouette of `SourceElement` (its rendering, stretched over the
  presenter) in `ReplacementColor`, over the presenter's `Background` and under its children; the colour's alpha scales the
  source's.
- `IAnimatedVisualSource3` is asked by `AnimatedVisualPlayer` with `createAnimations` true (the layer has one creation
  path, see `PlayerAnimationOptimization`); `IDynamicAnimatedVisualSource.AnimatedVisualInvalidated` makes the player
  create the visual again.
- `RefreshInteractionRatioChangedEventArgs` and `HasValidationErrorsChangedEventArgs` exist with internal constructors (no
  public surface of 2.7.0 raises them; the layer has no pull gesture). `InputPropertyAttribute` is the attribute of generated metadata.

## Census items not implemented

[census.md](census.md) ranks the real API by corpus use. The block below is read by
`CensusCompletenessTests` (Gtk4.WinUI.Foundation.Tests): every one of the top 100 types, and every member of those
types with at least 3 hand-written uses, is implemented or named here with a reason. A name is a census entry
(`Namespace.Type` or `Namespace.Type.Member`), or `Namespace.Type.*` for all members of a type. A listed item that
gets implemented fails the test until it is removed, and an entry that is not in the census fails it too.
Format: `name | reason`, one per line.

```census-unsupported
Windows.Media.Core.MediaSource.CreateFromMediaFrameSource | media capture is not implemented
Microsoft.UI.Xaml.FrameworkElement.SetThemeResourceBinding | theme-resource bindings in code are not implemented
Microsoft.UI.Xaml.Window.Width | not a member of the real Window: the census resolved the Gallery's own extension; use AppWindow.Resize
Microsoft.UI.Xaml.Window.Height | not a member of the real Window: the census resolved the Gallery's own extension; use AppWindow.Resize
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
Microsoft.UI.Text.TextConstants | the undefined and auto values are sentinels of the Windows rich edit engine that the metadata does not state
Microsoft.UI.Text.RichEditTextDocument.GetMathML | the RichEditBox does not render or edit math
Microsoft.UI.Text.RichEditTextDocument.SetMathML | the RichEditBox does not render or edit math
WinRT.ComWrappersSupport | its members marshal COM objects and interface pointers (InitializeComWrappers, TryUnwrapObject, CreateCCWForObject); the layer has no COM objects to wrap
```

See also: [support-matrix.md](support-matrix.md) (per-type status), [census.md](census.md),
[samples-coverage.md](samples-coverage.md), the plan [winui3-on-gtk4.md](../plans/winui3-on-gtk4.md) and the
[documentation index](../ReadMe.md).

## Core members: documented fallbacks

- Stored only (no engine effect): `ConnectedAnimationService.DefaultEasingFunction` (no connected animation is drawn),
  `RefreshVisualizer.InfoProviderProperty` (identifier only, as in WinUI), the focus-visual, text-spacing and sound
  properties of `Control`/`UIElement` added with the computed-property work.
- `UIElement.TryStartDirectManipulation` always returns false, `CancelDirectManipulations` returns false and
  `RegisterAsScrollPort` only checks its argument: there is no compositor-thread direct manipulation on GTK.
- `PointerRoutedEventArgs.IsGenerated` is always false: the layer raises pointer events from real input only.
- `TeachingTipClosingEventArgs.GetDeferral`: the tip stays open until every deferral completed, then closes unless
  `Cancel` was set.
- The static `FrameworkElement.DeferTree` replaces a named element by the collapsed placeholder of an `x:Load="False"` element
  (`FindName` realizes it in the same slot, `UnloadObject` defers it again); an unnamed element or one with no parent is left alone. `Image.GetAsCastingSource` returns null: GTK has no casting stack (`Windows.Media.Casting.CastingSource` exists,
  nothing creates one).
- Not implemented: `DependencyObject.Dispatcher` (the legacy `CoreDispatcher` type would clash with the UWP layer's, which compiles the shared `DependencyObject`; `Window.Dispatcher` and `Window.CoreWindow` exist and are null, as in WinUI 3).
- Also stored only: `FlyoutBase.ShouldConstrainToRootBounds`, `OverlayInputPassThroughElement`,
  `AreOpenCloseAnimationsEnabled` and `SystemBackdrop`; `Popup.SystemBackdrop`;
  `XamlControlsResources.UseCompactResources`; `Control.DefaultStyleResourceUri`;
  `Control.IsTemplateFocusTarget` (the GTK focus ring is drawn on the control, and `Focus` focuses the control);
  `Brush.Transform`, which reaches the painter for `ImageBrush` only.
  The `Slider` thumb tooltip is real (shown while the user moves the thumb, converted by `ThumbToolTipValueConverter`); it points
  at the thumb position computed from the value, not at the template thumb. It closes on pointer release or capture loss,
  and one second after the last change when no pointer button is down. The one second timing and the unconverted number
  format (the value rounded to the precision of `StepFrequency`) are the layer's own choices, not taken from WinUI.
