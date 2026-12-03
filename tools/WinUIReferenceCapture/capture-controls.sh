#!/bin/bash
# Usage: capture-controls.sh <ReferenceApp.exe> <out dir> [page ...]
# Captures docs/winui/reference/app (the census top controls, one page each) in Light and Dark into
# <out dir>/<page>-<theme>.png (full window), <page>-<theme>-client.png and evidence/<page>-<theme>.json (foreground
# samples plus the UI Automation bounds of every control with an AutomationId, in client pixels).
# Build first: dotnet build tools/WinUIReferenceCapture -c Release
#              dotnet build docs/winui/reference/app -c Release -p:Platform=x64
# The Windows session must be unlocked (a locked session renders the window blank) and set to 100% scale.
set -e
DIR="$(cd "$(dirname "$0")" && pwd)"
T="$DIR/bin/Release/net10.0-windows/WinUIReferenceCapture.dll"
APP="$1"; O="$2"; shift 2
PAGES="${*:-button togglebutton checkbox radiobutton textbox combobox slider toggleswitch progressbar listview navigationview infobar}"
for page in $PAGES; do
	for theme in Light Dark; do
		key="$page-$(echo $theme | tr 'A-Z' 'a-z')"
		dotnet "$T" --separate-desktop --exe "$APP" --args "--page $page --theme $theme" \
			--out "$O\$key.png" --client-out "$O\$key-client.png" --log "$O\evidence\$key.json" \
			--width 600 --height 500 --settle-ms 3000 --bounds
	done
done
