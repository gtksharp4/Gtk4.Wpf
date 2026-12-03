#!/bin/bash
# Usage: capture-controls.sh <ReferenceApp.exe> <out dir> [page ...]
# Captures docs/winui/reference/app (the census top controls, one page each) in Light and Dark:
#   <out dir>/<page>-<theme>.png        the page root rendered by the app itself (RenderTargetBitmap, 400x300, 96 DPI)
#   <out dir>/evidence/<page>-<theme>.json  foreground samples plus the UI Automation bounds of every control with an
#                                       AutomationId, in pixels from the page's top left
# The app runs on a separate desktop, is never given input or focus. RenderTargetBitmap is used because it also works
# while the Windows session is locked, when PrintWindow of the window comes out blank. Set KEEP_WINDOW=1 to keep the
# PrintWindow captures (<page>-<theme>-window.png) as well, only meaningful on an unlocked session.
# Build first: dotnet build tools/WinUIReferenceCapture -c Release
#              dotnet build docs/winui/reference/app -c Release -p:Platform=x64
set -e
DIR="$(cd "$(dirname "$0")" && pwd)"
T="$DIR/bin/Release/net10.0-windows/WinUIReferenceCapture.dll"
APP="$1"; O="$2"; shift 2
PAGES="${*:-button togglebutton checkbox radiobutton textbox combobox slider toggleswitch progressbar listview navigationview infobar}"
mkdir -p "$O/evidence"
for page in $PAGES; do
	for theme in Light Dark; do
		key="$page-$(echo $theme | tr 'A-Z' 'a-z')"
		window="$O/$key-window.png"
		dotnet "$T" --separate-desktop --exe "$APP" --args "--page $page --theme $theme --rtb $O/$key.png" \
			--out "$window" --log "$O/evidence/$key.json" --width 600 --height 500 --settle-ms 3000 --bounds
		[ -n "$KEEP_WINDOW" ] || rm -f "$window"
	done
done
