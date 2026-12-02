#!/usr/bin/env bash
# Phase-1 gate of the WinUI layer on Linux: the pristine `dotnet new winui` project (plus the hello edit in
# MainPage) gets the Gtk4.WinUI package reference, converts, builds and runs headlessly under Xvfb.
#
# It runs in mcr.microsoft.com/dotnet/sdk:10.0-noble with libgtk-4-1 and GDK_BACKEND=x11, and consumes the
# packages already built into the repository feed (Packages/): build them first on any OS with
#   dotnet build Gtk4.PresentationFramework Gtk4.WinUI.Xaml Gtk4.WinUI.Foundation Gtk4.WindowsBase Gtk4.MarkupCompiler Gtk4.WinUI
# (a multi-targeted project packs only from its own outer build, hence the explicit list).
#
# Steps inside the container:
#   1. Copy the template from Gtk4.Integration.Tests/Resources/WinUI and add the Gtk4.WinUI PackageReference.
#   2. First build (-p:EnableWindowsTargeting=true, as the project still targets net10.0-windows): the package's
#      converter rewrites the csproj and stops the build with the re-run message.
#      If that unconverted first build does not convert on Linux (restore error, Windows App SDK targets loaded
#      before ours, timeout), the script still runs the packed converter by hand so the rest is checked, but the
#      gate is then reported as PARTIAL and the script exits 4: the real user flow is not proven.
#      Linux users must pass -p:EnableWindowsTargeting=true on the first build of an unconverted net*-windows project.
#   3. Second build, then run with GTK4_WINUI_SMOKE=1 and check the smoke line.
#
# Usage: scripts/winui/hello-gate-linux.sh            (needs docker)
# Overrides: WINUI_GATE_IMAGE, WINUI_GATE_PACKAGES (the feed), WINUI_GATE_NUGET_CACHE (a NuGet global-packages folder
# used as an extra, read-only feed to save downloads), WINUI_GATE_BUILD_ONLY=1 (skip the GTK/Xvfb install and the run:
# proves conversion and both builds on Linux only).
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
image="${WINUI_GATE_IMAGE:-mcr.microsoft.com/dotnet/sdk:10.0-noble}"
packages="${WINUI_GATE_PACKAGES:-$repo/Packages}"
template="$repo/Gtk4.Integration.Tests/Resources/WinUI"
vendored="$repo/build/gtksharp4-packages"
cache="${WINUI_GATE_NUGET_CACHE:-}"
build_only="${WINUI_GATE_BUILD_ONLY:-0}"

for dir in "$packages" "$template" "$vendored"; do
  [ -d "$dir" ] || { echo "Missing directory: $dir" >&2; exit 2; }
done
ls "$packages"/Gtk4.WinUI.[0-9]*.nupkg >/dev/null 2>&1 || {
  echo "No Gtk4.WinUI package in $packages; build it first (see the header of this script)." >&2; exit 2; }

read -r -d '' inner <<'INNER' || true
set -euo pipefail
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 NO_AT_BRIDGE=1
if [ "$BUILD_ONLY" != 1 ]; then
  apt-get update -qq
  apt-get install -y -qq --no-install-recommends libgtk-4-1 libgl1-mesa-dri libglx-mesa0 xvfb dbus-x11 \
    fonts-dejavu-core unzip >/dev/null
fi

version="$(ls /feed/Gtk4.WinUI.[0-9]*.nupkg | sed -E 's#.*/Gtk4\.WinUI\.([0-9]+\.[0-9]+\.[0-9]+\.[0-9]+)\.nupkg#\1#' \
  | sort -V | tail -1)"
echo "== Gtk4.WinUI $version =="

mkdir -p /work && cp -r /template /work/hello && cd /work/hello
sed -i "s#</Project>#  <ItemGroup>\n    <PackageReference Include=\"Gtk4.WinUI\" Version=\"$version\" />\n  </ItemGroup>\n</Project>#" \
  HelloWinUI.csproj
cat > nuget.config <<EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="LocalGtkForms" value="/feed" />
    <add key="GtkSharp4Vendored" value="/gtksharp" />
$( [ -d /hostcache ] && echo '    <add key="HostCache" value="/hostcache" />' )
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
  </packageSources>
</configuration>
EOF
# A fresh package cache: the layer packages keep their version while the code changes.
export NUGET_PACKAGES=/work/nuget

partial=0
echo "== first build (the package converts the project) =="
set +e
timeout "${WINUI_GATE_FIRST_BUILD_TIMEOUT:-300}" dotnet build HelloWinUI.csproj -p:EnableWindowsTargeting=true -nodeReuse:false >first.log 2>&1
first_rc=$?
set -e
if grep -q "Gtk4.WinUI converted 'HelloWinUI'" first.log; then
  echo "The first build converted the project and asked for a re-run, as designed."
else
  partial=1
  echo "PARTIAL: the unconverted first build (exit code $first_rc, 124 = timed out) did not convert the project on Linux:"
  tail -n 25 first.log; dmesg 2>/dev/null | tail -n 3 || true
  echo "Running the packed converter by hand to check the rest; the gate cannot pass."
  # Restore the package into the cache with a throwaway net10.0 project and use its tools/ folder.
  mkdir -p /work/probe && cp nuget.config /work/probe/
  printf '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include="Gtk4.WinUI" Version="%s" /></ItemGroup></Project>' "$version" > /work/probe/probe.csproj
  (cd /work/probe && dotnet restore probe.csproj -nodeReuse:false >/dev/null)
  converter="$NUGET_PACKAGES/gtk4.winui/$version/tools/Gtk4.Wpf.ProjectConverter.dll"
  rc=0; dotnet "$converter" --convert-project HelloWinUI.csproj --framework WinUI || rc=$?
  [ "$rc" -eq 10 ] || { echo "The converter exited with $rc, expected 10." >&2; exit 1; }
fi
grep -q "<TargetFramework>net10.0</TargetFramework>" HelloWinUI.csproj
! grep -q "UseWinUI" HelloWinUI.csproj

echo "== second build =="
dotnet build HelloWinUI.csproj -nodeReuse:false 2>&1 | tail -n 5
test -f bin/Debug/net10.0/Assets/AppIcon.ico

if [ "$BUILD_ONLY" = 1 ]; then
  [ "$partial" = 1 ] && { echo "GATE PARTIAL (build only): the first build did not convert; see above." >&2; exit 4; }
  echo "GATE (build only) PASSED: converted and built on Linux; the run was skipped."
  exit 0
fi

echo "== run under Xvfb =="
xvfb-run -a --server-args="-screen 0 1280x1024x24" env GDK_BACKEND=x11 GTK4_WINUI_SMOKE=1 \
  dotnet bin/Debug/net10.0/HelloWinUI.dll | tee smoke.log
line="$(grep '^GTK4-WINUI-SMOKE title=' smoke.log)"
case "$line" in
  *'title="HelloWinUI"'*names=*AppTitleBar*RootFrame*Greeting*ClickButton*texts=*'Hello, WinUI on GTK!'*) ;;
  *) echo "Unexpected smoke line: $line" >&2; exit 1 ;;
esac
[ "$partial" = 1 ] && { echo "GATE PARTIAL: built and ran, but the first build did not convert; see above." >&2; exit 4; }
echo "GATE PASSED: converted, built and ran on Linux."
INNER

# Git Bash on Windows: hand docker native paths and keep MSYS from rewriting the container paths.
if command -v cygpath >/dev/null 2>&1; then
  template="$(cygpath -w "$template")"; packages="$(cygpath -w "$packages")"; vendored="$(cygpath -w "$vendored")"
fi
extra=()
if [ -n "$cache" ]; then
  [ -d "$cache" ] || { echo "Missing directory: $cache" >&2; exit 2; }
  if command -v cygpath >/dev/null 2>&1; then cache="$(cygpath -w "$cache")"; fi
  extra=(-v "$cache:/hostcache:ro")
fi

MSYS_NO_PATHCONV=1 docker run --rm -e BUILD_ONLY="$build_only" \
  -v "$template:/template:ro" -v "$packages:/feed:ro" -v "$vendored:/gtksharp:ro" ${extra[@]+"${extra[@]}"} \
  "$image" bash -c "$inner"
