# WinRT APIs Gtk4.Uwp does not implement

Gtk4.Uwp runs a UWP app on GTK 4 on Windows, Linux and macOS. The `Windows.*` namespaces are WinRT projections of
Windows-only services, so only the part the corpus census ([census.md](census.md)) showed apps using is implemented.
What is missing fails to compile with a bare "namespace does not exist" or "type not found". To say so up front, the
`Gtk4.Uwp` package scans the project's C# sources before compilation and reports each reference to a
known-unsupported namespace or type as diagnostic `GTK4UWP001`:

```
MainPage.xaml.cs(4,7): warning GTK4UWP001: 'Windows.Devices.Sensors' is not supported by Gtk4.Uwp: device APIs
(Bluetooth, geolocation, sensors, USB) have no portable GTK equivalent. See docs/uwp/unsupported-apis.md.
```

The check is a text scan (`using` directives, aliases, `global using`, and fully qualified names, comments skipped),
run by `Gtk4.Wpf.ProjectConverter --check-unsupported-apis <project.csproj> --framework Uwp` from the
`Gtk4UwpCheckUnsupportedApis` target of `Gtk4.Uwp.targets` before `CoreCompile`. It does not see types reached through
`var`, and it does not honour `#if`, so a reference in an inactive block is reported too. A namespace that is not
listed is not promised to work: the conformance suite checks what is implemented against the real UWP metadata.

| MSBuild property | Effect |
|---|---|
| `Gtk4UwpUnsupportedApiSeverity` | `warning` (default), `error` (the build fails) or `none` |
| `SkipGtk4UwpUnsupportedApiCheck=true` | Skips the scan |

## How the scan knows what is implemented

The rules (a namespace or type, matched as a prefix on name segments) live in `UnsupportedWinRtScanner.Rules` and
`UnsupportedWinRtScanner.UwpOwnRules` of the project converter; the UWP profile keeps the WinUI rules that also hold
for UWP and replaces the ones about `Windows.UI.Xaml*`, `Windows.UI.Core`, `Windows.UI.Input`, `Windows.UI.Popups`,
`Windows.UI.Composition` and `Windows.ApplicationModel.Core`. The converter cannot load assemblies, so it embeds
`Gtk4.Wpf.ProjectConverter/UwpImplementedTypes.txt`, generated from the exports of `Gtk4.Uwp.Xaml` and
`Gtk4.WinUI.Foundation`; a type on that list is never reported. `ImplementedTypesTests` fails when the list is stale;
regenerate it with `GTK4_UPDATE_UWP_IMPLEMENTED_TYPES=1 dotnet test Gtk4.Uwp.Conformance.Tests --filter ImplementedTypesTests`.

## Not implemented by area

| Area | Status |
|---|---|
| Devices, sensors, geolocation, Bluetooth, USB, enumeration | not implemented (no portable GTK equivalent) |
| Background tasks, extended execution, app services | not implemented (no process model to host them) |
| Toast, tile and badge notifications | toasts are shown through the app-notification backend (title and body, GLib notifications on Linux and macOS); tiles and badges are accepted and dropped; toast collections and the listener are not implemented |
| Share targets | not implemented |
| `Windows.Data.Xml.Dom` | implemented over System.Xml except document type nodes (`XmlDocumentType`, `DtdEntity`, `DtdNotation`, `XmlEntityReference`, `XmlDomImplementation`); a DTD is an error unless `XmlLoadSettings.ProhibitDtd` is false, which skips it; empty elements serialize as `<a />` (System.Xml), not `<a/>` |
| `Windows.Security.Cryptography` | `CryptographicBuffer`, `BinaryStringEncoding`, and in `Core` the hash and HMAC providers (`HashAlgorithmProvider`, `MacAlgorithmProvider`, `CryptographicHash`, `CryptographicEngine.Sign` and `VerifySignature`); symmetric and asymmetric keys, `Encrypt`, `Decrypt`, AES-CMAC, certificates and credentials are not implemented |
| `Windows.Data.Json` | `JsonObject`, `JsonArray`, `JsonValue`, `IJsonValue` over a built-in parser; object names are kept in ordinal order and errors are `ArgumentException` (parse) or `InvalidOperationException` (wrong kind), not `COMException`; `JsonError` is not implemented |
| `Windows.Storage` libraries | `StorageLibrary.GetLibraryAsync` gives the library of the mapped user folder (Documents, Pictures, Music, Videos; XDG on Linux); `RequestAddFolderAsync` and the change tracker are not implemented |
| Media capture, camera, audio graphs, media playback beyond `MediaPlayerElement` | not implemented |
| Contacts, email, appointments, chat, calls, store, user activities | not implemented |
| `Windows.ApplicationModel.Core` (`CoreApplication`, views) | not implemented: use `Window.Current` and `Application` |
| `Windows.UI.ViewManagement` (`ApplicationView`, `InputPane`) | not implemented in wave 1 |
| `CoreWindow` input events (`KeyDown`, `PointerPressed`, `GetKeyState`) | not implemented in wave 1: use element events |
| Maps, ink, Direct2D / Win2D, Windows Community Toolkit for UWP | not implemented (packages are removed by the conversion) |
| WinUI 2 (`Microsoft.UI.Xaml` package) | a keep list of controls is tracked in [winui2-keep-list.txt](winui2-keep-list.txt); the package is not part of wave 1 |

## Census gate

`CensusCompletenessTests` requires every one of the top 100 census types, and every member of them with at least
three hand-written uses, to be implemented or listed in the block below. A listed item that gets implemented fails the
test until it is removed, and an entry that is not in the census fails it too. Format: `name | reason`, one per line;
`Type.*` covers all members of an implemented type.

```census-unsupported
Windows.Devices.Enumeration.DeviceInformation | device enumeration has no portable GTK equivalent
Windows.Devices.Enumeration.DeviceWatcher | device enumeration has no portable GTK equivalent
Windows.Devices.Enumeration.DeviceInformationUpdate | device enumeration has no portable GTK equivalent
Windows.ApplicationModel.Background.BackgroundTaskBuilder | background tasks need the Windows background execution host
Windows.ApplicationModel.Background.BackgroundExecutionManager | background tasks need the Windows background execution host
Windows.ApplicationModel.Background.BackgroundAccessStatus | background tasks need the Windows background execution host
Windows.Media.Capture.MediaCapture | camera and microphone capture is not implemented
Windows.Media.Capture.MediaCaptureInitializationSettings | camera and microphone capture is not implemented
Windows.Media.Capture.MediaStreamType | camera and microphone capture is not implemented
Windows.UI.ViewManagement.ApplicationView | the application view (title, size limits, view modes) is not implemented in wave 1
Windows.Graphics.Display.DisplayInformation | display information (DPI, orientation) is not implemented in wave 1
Windows.Graphics.Display.DisplayOrientations | display information (DPI, orientation) is not implemented in wave 1
Windows.ApplicationModel.Core.CoreApplication | CoreApplication and its views are not implemented; use Window.Current and Application
Windows.Storage.StorageFile.FolderRelativeId | the folder-relative identifier is not implemented
Windows.UI.Core.CoreWindow.PointerPressed | CoreWindow input events are not implemented in wave 1; use element pointer events
Windows.UI.Core.CoreWindow.KeyDown | CoreWindow input events are not implemented in wave 1; use element key events
Windows.UI.Core.CoreWindow.GetKeyState | CoreWindow key state is not implemented in wave 1
Windows.UI.Xaml.Application.OnBackgroundActivated | background activation is not implemented (no background tasks)
Windows.UI.Xaml.Application.RequiresPointerMode | the pointer mode (mouse emulation for gamepads) is not implemented
```
