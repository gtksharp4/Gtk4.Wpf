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
| `Windows.Devices.Input.PointerDevice` | one mouse device (not integrated, one contact, empty rectangles and usages): GTK input reaches the layer as mouse events |
| `Windows.Media.AppRecording` | a stub: `AppRecordingManager` reports `CanRecord` false and every request fails |
| Background tasks, extended execution, app services | not implemented (no process model to host them) |
| Toast, tile and badge notifications | toasts are shown through the app-notification backend (title and body, GLib notifications on Linux and macOS); tiles and badges are not rendered, the updates are accepted and the last one of each application or secondary tile is stored (tile queue of five, tag replacement, expiration) so a test can read it back; periodic updates are ignored; toast collections and the listener are not implemented |
| Share targets | not implemented |
| `Windows.Data.Xml.Dom` | implemented over System.Xml, including `XmlDocumentType` (`Name`, `Entities`, `Notations`), `DtdEntity`, `DtdNotation`, `XmlEntityReference` and `XmlDomImplementation`; a DTD is an error unless `XmlLoadSettings.ProhibitDtd` is false, which parses the internal subset (no external subset or entity is loaded, entity expansion is capped at 10 million characters); empty elements serialize as `<a />` (System.Xml), not `<a/>` |
| `Windows.Security.Cryptography` | `CryptographicBuffer`, `BinaryStringEncoding` and in `Core`: hash and HMAC providers; `SymmetricKeyAlgorithmProvider` (AES CBC/ECB with or without PKCS7, AES-GCM and AES-CCM through `EncryptAndAuthenticate`, DES and 3DES; RC2 and RC4 throw `NotSupportedException`, a null CBC IV is a zero IV); `AsymmetricKeyAlgorithmProvider` (RSA PKCS1 and OAEP encryption, PKCS1 and PSS signatures, ECDSA P-256/384/521; DSA throws `NotSupportedException`); `CryptographicEngine` `Encrypt`, `Decrypt`, `Sign`, `SignHashedData`, `VerifySignature`, `VerifySignatureWithHashInput`, `DeriveKeyMaterial` (PBKDF2 over HMAC MD5/SHA-1/SHA-2, the size is in bytes; SP800-108, SP800-56A and CAPI KDF throw `NotSupportedException`); key blobs `Pkcs8RawPrivateKeyInfo`, `Pkcs1RsaPrivateKey`, `X509SubjectPublicKeyInfo`, `Pkcs1RsaPublicKey` and the BCrypt RSA and ECC (non-full) blobs, whose layout was compared with the output of the Windows runtime for RSA (RSA2 header with p and q only) and ECC P-256 (ECS1/ECS2) (Capi1 and the full ECC blobs throw `NotSupportedException`); the algorithm name strings were read from the Windows runtime (RSA_PKCS1, RSA_OAEP_SHA256, RSASIGN_PKCS1_SHA256, RSASIGN_PSS_SHA256, ...), ECDSA signatures are 64-byte P1363; AES-GCM takes only a 12-byte nonce here (Windows also accepts others), ECB rejects an IV like Windows, a 16-byte 3DES key is accepted (Windows rejects it); AES-GCM and AES-CCM are reached by reflection (CCM is missing on macOS); certificates, credentials, `PersistedKeyProvider` and AES-CMAC are not implemented |
| `Windows.Data.Json` | `JsonObject`, `JsonArray`, `JsonValue`, `IJsonValue` over a built-in parser; object names are kept in ordinal order and errors are `ArgumentException` (parse), `KeyNotFoundException` (missing name) or `InvalidOperationException` (wrong kind), not `COMException`; the parse and missing-name exceptions carry the WEB_E_* HRESULT so `JsonError.GetJsonStatus(e.HResult)` works (`ImplementationLimit` is never returned) |
| `Windows.Storage` libraries | `StorageLibrary.GetLibraryAsync` gives the (shared) library of the mapped user folder (Documents, Pictures, Music, Videos; XDG on Linux), which is its save folder and cannot be removed; `RequestAddFolderAsync` shows the folder picker and adds the folder to `Folders` for the life of the process (not persisted, nothing outside the process sees it; `DefinitionChanged` is raised); `RequestRemoveFolderAsync` removes it without a consent dialog; `ChangeTracker` has the full API but does not watch the file system, so batches are empty; `GetLibraryForUserAsync` is not implemented |
| Media capture, camera, audio graphs, media playback beyond `MediaPlayerElement` | not implemented |
| Contacts, email, appointments, chat, calls, store, user activities | not implemented |
| `Windows.ApplicationModel.Core` (`IFrameworkView`, `CoreApplication.Run`, restart, use counts) | not implemented (`CoreApplication`, its views and its events are, see [app-model.md](app-model.md)) |
| `Windows.UI.ViewManagement` (`InputPane`, `ApplicationViewSwitcher` size preferences) | `ApplicationView`, `UISettings` and the title bars are implemented, see [shell.md](shell.md); the rest is not |
| `CoreWindow` touch hit testing, automation provider, resize events | not implemented (the key and pointer events are, see [app-model.md](app-model.md)) |
| Maps, ink, Direct2D / Win2D, Windows Community Toolkit for UWP | not implemented (packages are removed by the conversion) |
| WinUI 2 (`Microsoft.UI.Xaml` package) | implemented by `Gtk4.Uwp.WinUI2` (see [winui2.md](winui2.md)); `WebView2` and the WinUI 3 only members are not provided |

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
Windows.Storage.StorageFile.FolderRelativeId | the folder-relative identifier is not implemented
Windows.UI.ViewManagement.ApplicationView.GetApplicationViewIdForWindow | needs ICoreWindow, which CoreWindow does not implement here; use ApplicationView.Id
```
