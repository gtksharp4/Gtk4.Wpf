# WinUIReferenceCapture

Captures reference screenshots of real WinUI 3 apps (Windows App SDK) without ever touching the user's
desktop, focus or input. Windows only; not part of `Gtk4.Wpf.sln`.

## How it works

1. The separate desktop is the default (`--separate-desktop` is accepted and does nothing extra; `--user-desktop-unsafe` opts out, and can take the foreground). It creates a second desktop (`CreateDesktopW`) in the interactive window station and starts
   the app on it (`STARTUPINFO.lpDesktop`, `SW_SHOWNOACTIVATE`). A window on another desktop cannot become the
   foreground window of the user's desktop, and the user never sees it.
2. The window is placed with `SetWindowPos(... HWND_BOTTOM, SWP_NOACTIVATE)` at a fixed outer size.
3. `PrintWindow(PW_RENDERFULLCONTENT)` renders the window into a bitmap: once cropped to the DWM frame
   (`--out`, the full window) and once to the client rectangle (`--client-out`).
4. Page changes and clicks use UI Automation patterns (`InvokePattern`, `SelectionItemPattern`,
   `ExpandCollapsePattern`): semantic actions, no `SendInput`, no `SetForegroundWindow`, no synthetic clicks.
5. `GetForegroundWindow` is sampled before, after every phase and every 100 ms in between, on the user's desktop.
   The JSON evidence (`--log`) holds every sample; titles of other programs' windows are redacted. The tool exits
   with code 4 if a window of the launched app ever was the foreground window.

Launching the app directly on the user's desktop was tried first and rejected: even with `SW_SHOWNOACTIVATE`
the WinUI window took the foreground (see `docs/winui/phase0.md`).

## Usage

```
dotnet build -c Release
dotnet bin/Release/net10.0-windows/WinUIReferenceCapture.dll --separate-desktop --exe HelloWinUI.exe ^
    --out hello.png --client-out hello-client.png --log hello.json --width 800 --height 600 ^
    --step invoke:#ClickButton
```

Other options: `--args` (app command line), `--x/--y`, `--width/--height` (outer size), `--settle-ms` (default 2500),
`--bounds` (UIA bounds of every element with an AutomationId into the evidence). Exit codes: 0 ok, 3 no window, 4 the
app became the foreground window, 1 usage.

Steps: `invoke:NAME`, `invoke:#AutomationId`, `select:NAME`, `expand:NAME`, `wait:MS`, `dump:MAX` (prints the UIA
tree to stderr, handy to find names). `capture-all.sh` re-creates every image in `docs/winui/reference`; `capture-controls.sh` re-creates `controls/`.

The tool is DPI-aware (per-monitor v2) so all sizes are device pixels; the evidence records the window DPI.
Only the Windows system theme matters for Light/Dark: the machine must be on Light and 100% scale.

See also: the images and evidence it produces, [docs/winui/reference/README.md](../../docs/winui/reference/README.md); the
measurements against the layer, [fidelity.md](../../docs/winui/fidelity.md); the method's history,
[phase0.md](../../docs/winui/phase0.md); the plan [winui3-on-gtk4.md](../../docs/plans/winui3-on-gtk4.md) and the
[documentation index](../../docs/ReadMe.md).
