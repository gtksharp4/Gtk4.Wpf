#!/bin/bash
# Usage: capture-all.sh <HelloWinUI.exe> <WinUIGallery.exe> <out dir>
# Re-captures every reference image into <out dir> (Windows paths for the three arguments).
# Build first: dotnet build -c Release
set -e
DIR="$(cd "$(dirname "$0")" && pwd)"
T="$DIR/bin/Release/net10.0-windows/WinUIReferenceCapture.dll"
H="$1"; X="$2"; O="$3"
cap() { dotnet $T --separate-desktop "$@"; }
cap --exe "$H" --out "$O\hello-world.png" --client-out "$O\hello-world-client.png" --log "$O\evidence\hello-world.json" --width 800 --height 600
cap --exe "$H" --out "$O\hello-world-clicked.png" --client-out "$O\hello-world-clicked-client.png" --log "$O\evidence\hello-world-clicked.json" --width 800 --height 600 --step 'invoke:#ClickButton'
g() { n=$1; shift; cap --exe "$X" --out "$O\gallery-$n.png" --client-out "$O\gallery-$n-client.png" --log "$O\evidence\gallery-$n.json" --width 1280 --height 800 --settle-ms 5000 "$@"; }
g button --step 'invoke:#BasicInput' --step 'wait:2500' --step 'invoke:Button' --step 'wait:2500'
g textblock --step 'invoke:#Text' --step 'wait:2500' --step 'invoke:TextBlock' --step 'wait:2500'
g stackpanel --step 'invoke:#Layout' --step 'wait:2500' --step 'invoke:StackPanel' --step 'wait:2500'
g grid --step 'invoke:#Layout' --step 'wait:2500' --step 'invoke:Grid' --step 'wait:2500'
g layout --step 'invoke:#Layout' --step 'wait:2500'
