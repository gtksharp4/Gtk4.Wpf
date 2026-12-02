# WinUI reference images (Windows)

Screenshots of real WinUI 3 apps on Windows, the visual baseline for the GTK rendering. Produced by
`tools/WinUIReferenceCapture` (`tools/WinUIReferenceCapture/capture-all.sh` re-creates all of them). Every capture
ran at 100% display scale (96 DPI), Windows system theme Light, on Windows 11 (26300), and the app was never given
input or focus: it ran on a separate desktop, pages were changed with UI Automation patterns. The JSON in
`evidence/` holds the foreground-window samples of each run (`appTookForeground` is `false` for all of them).

"Full window" is the window including title bar and frame cropped to the DWM frame; "client" is the client area.
Both come from `PrintWindow(PW_RENDERFULLCONTENT)`, in device pixels.

| Image | What | App and SDK | Window outer size set | Full window | Client |
|---|---|---|---|---|---|
| `hello-world.png`, `hello-world-client.png` | The gate app: `dotnet new winui` + the hello MainPage, as launched | HelloWinUI, Windows App SDK 2.7.0, unpackaged, self-contained, Release x64, .NET 10 | 800x600 | 786x593 | 784x592 |
| `hello-world-clicked.png`, `hello-world-clicked-client.png` | After `InvokePattern.Invoke` on `ClickButton` (Greeting.Text = "Clicked"; the button shows keyboard focus UIA set) | same | 800x600 | 786x593 | 784x592 |
| `gallery-button.png`, `-client` | WinUI Gallery, Controls > Basic input > Button | WinUI Gallery @ 6da9e3a, Windows App SDK 2.6.6-experimental (the version Gallery pins), Release x64, unpackaged | 1280x800 | 1266x793 | 1264x792 |
| `gallery-textblock.png`, `-client` | Controls > Text > TextBlock | same | 1280x800 | 1266x793 | 1264x792 |
| `gallery-stackpanel.png`, `-client` | Controls > Layout > StackPanel (default vertical, spacing slider) | same | 1280x800 | 1266x793 | 1264x792 |
| `gallery-grid.png`, `-client` | Controls > Layout > Grid | same | 1280x800 | 1266x793 | 1264x792 |
| `gallery-layout.png`, `-client` | Controls > Layout category page (the card grid) | same | 1280x800 | 1266x793 | 1264x792 |

Notes:

* The hello app is the template's pristine files plus the one MainPage edit of the gate (`StackPanel` with
  `Greeting` and `ClickButton`, handler `Greeting.Text = "Clicked"`), with `WindowsAppSDKSelfContained=true`
  added to the csproj. The icon in the title bar is the template's `Assets/AppIcon.ico` loaded through
  `ImageIconSource`; it renders faded in the unpackaged build, as the real app does.
* The Gallery needs the Windows App SDK it pins (2.6.6-experimental, from `standalone.props`), not 2.7.0, so its
  chrome may differ in small ways from a 2.7.0 build.
* Window sizes are outer sizes in pixels; the DWM frame is 14 px narrower and 7 px shorter than the outer rect
  because of the invisible resize borders.
* The window background is a flat light grey. Whether that is the Mica base colour or `PrintWindow` leaving the
  backdrop out was not determined, so do not treat the exact grey as a pixel reference.
