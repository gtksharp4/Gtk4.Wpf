#!/usr/bin/env bash
# Phase-1 gate of the UWP layer on Linux: the Blank App (the sources of Gtk4.UwpSample with the .NET 9 style project
# of the converter fixtures) gets the Gtk4.Uwp package reference, converts, builds and runs headlessly under Xvfb.
# The classic (non-SDK) project shape cannot be built by dotnet build; a second phase converts it with the
# gtk4-convert .NET tool (package Gtk4.ProjectConverter, in the feed too) inside the container, builds and runs it.
#
# It runs in mcr.microsoft.com/dotnet/sdk:10.0-noble with libgtk-4-1 and GDK_BACKEND=x11, and consumes the
# packages already built into the repository feed (Packages/): build them first on any OS with
#   dotnet pack on Gtk4.WindowsBase, Gtk4.PresentationFramework, Gtk4.MarkupCompiler, Gtk4.WinUI.Foundation,
#   Gtk4.Uwp.Xaml, Gtk4.Uwp.WinUI2, Gtk4.Wpf.ProjectConverter (the tool) and Gtk4.Uwp (a multi-targeted project packs only from its own outer build, hence the explicit list).
#
# Steps inside the container:
#   1. Assemble the project from /sample (Gtk4.UwpSample) and /fixture (the .NET 9 style project) and add the
#      Gtk4.Uwp PackageReference.
#   2. First build (-p:EnableWindowsTargeting=true, as the project still targets net9.0-windows10.0.x): the package's
#      converter rewrites the csproj and stops the build with the re-run message. If that unconverted first build
#      does not convert on Linux, the script runs the packed converter by hand so the rest is checked, but the gate
#      is then reported as PARTIAL and the script exits 4.
#   3. Second build, then run with GTK4_WINUI_SMOKE=1 and check the smoke line.
#
# Usage: scripts/uwp/hello-gate-linux.sh            (needs docker)
# Overrides: UWP_GATE_IMAGE, UWP_GATE_PACKAGES (the feed), UWP_GATE_NUGET_CACHE (a NuGet global-packages folder used as
# an extra, read-only feed to save downloads), UWP_GATE_BUILD_ONLY=1 (skip the GTK/Xvfb install and the run).
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
image="${UWP_GATE_IMAGE:-mcr.microsoft.com/dotnet/sdk:10.0-noble}"
packages="${UWP_GATE_PACKAGES:-$repo/Packages}"
sample="$repo/Gtk4.UwpSample"
fixture="$repo/Gtk4.Integration.Tests/Resources/UwpNet9"
classic="$repo/Gtk4.Integration.Tests/Resources/Uwp"
vendored="$repo/build/gtksharp4-packages"
cache="${UWP_GATE_NUGET_CACHE:-}"
build_only="${UWP_GATE_BUILD_ONLY:-0}"

for dir in "$packages" "$sample" "$fixture" "$classic" "$vendored"; do
  [ -d "$dir" ] || { echo "Missing directory: $dir" >&2; exit 2; }
done
ls "$packages"/Gtk4.ProjectConverter.[0-9]*.nupkg >/dev/null 2>&1 || {
  echo "No Gtk4.ProjectConverter package in $packages; run dotnet pack Gtk4.Wpf.ProjectConverter (a build does not pack the tool)." >&2; exit 2; }
ls "$packages"/Gtk4.Uwp.[0-9]*.nupkg >/dev/null 2>&1 || {
  echo "No Gtk4.Uwp package in $packages; build it first (see the header of this script)." >&2; exit 2; }

read -r -d '' inner <<'INNER' || true
set -euo pipefail
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 NO_AT_BRIDGE=1
if [ "$BUILD_ONLY" != 1 ]; then
  apt-get update -qq
  apt-get install -y -qq --no-install-recommends libgtk-4-1 libgl1-mesa-dri libglx-mesa0 xvfb dbus-x11 \
    fonts-dejavu-core unzip >/dev/null
fi

version="$(ls /feed/Gtk4.Uwp.[0-9]*.nupkg | sed -E 's#.*/Gtk4\.Uwp\.([0-9]+\.[0-9]+\.[0-9]+\.[0-9]+)\.nupkg#\1#' \
  | sort -V | tail -1)"
echo "== Gtk4.Uwp $version =="

mkdir -p /work/hello && cd /work/hello
tar -C /sample --exclude='*.csproj' --exclude=bin --exclude=obj --exclude='bin-wsl' --exclude='obj-wsl' \
  --exclude=Properties/AssemblyInfo.cs -cf - . | tar -xf -
cp /fixture/App1.csproj App1.csproj
# The fixture's UWP toolkit package id is not on any feed, and the layer removes that kind of package anyway.
sed -i '/CommunityToolkit.Uwp.UI.Controls/d' App1.csproj
sed -i "s#</Project>#  <ItemGroup>\n    <PackageReference Include=\"Gtk4.Uwp\" Version=\"$version\" />\n  </ItemGroup>\n</Project>#" App1.csproj
cat > nuget.config <<EOF2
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
EOF2
# A fresh package cache: the layer packages keep their version while the code changes.
export NUGET_PACKAGES=/work/nuget

partial=0
echo "== first build (the package converts the project) =="
set +e
timeout "${UWP_GATE_FIRST_BUILD_TIMEOUT:-300}" dotnet build App1.csproj -p:EnableWindowsTargeting=true -nodeReuse:false >first.log 2>&1
first_rc=$?
set -e
if grep -q "Gtk4.Uwp converted 'App1'" first.log; then
  echo "The first build converted the project and asked for a re-run, as designed."
else
  partial=1
  echo "PARTIAL: the unconverted first build (exit code $first_rc, 124 = timed out) did not convert the project on Linux:"
  tail -n 25 first.log
  echo "Running the packed converter by hand to check the rest; the gate cannot pass."
  mkdir -p /work/probe && cp nuget.config /work/probe/
  printf '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include="Gtk4.Uwp" Version="%s" /></ItemGroup></Project>' "$version" > /work/probe/probe.csproj
  (cd /work/probe && dotnet restore probe.csproj -nodeReuse:false >/dev/null)
  converter="$NUGET_PACKAGES/gtk4.uwp/$version/tools/Gtk4.Wpf.ProjectConverter.dll"
  rc=0; dotnet "$converter" --convert-project App1.csproj --framework Uwp || rc=$?
  [ "$rc" -eq 10 ] || { echo "The converter exited with $rc, expected 10." >&2; exit 1; }
fi
grep -q "<TargetFramework>net10.0</TargetFramework>" App1.csproj
! grep -q "UseUwp" App1.csproj

echo "== second build =="
dotnet build App1.csproj -nodeReuse:false 2>&1 | tail -n 5
test -f bin/Debug/net10.0/Assets/StoreLogo.png

# ---- the classic (non-SDK) project, converted by the gtk4-convert .NET tool ----
# `dotnet build` cannot evaluate a classic UWP project (it imports Visual Studio's Windows XAML targets), so the
# package cannot convert it on a first build; the tool rewrites it without MSBuild, on any OS.
echo "== classic project: gtk4-convert tool =="
tool_version="$(ls /feed/Gtk4.ProjectConverter.[0-9]*.nupkg | sed -E 's#.*/Gtk4\.ProjectConverter\.([0-9]+\.[0-9]+\.[0-9]+\.[0-9]+)\.nupkg#\1#' \
  | sort -V | tail -1)"
mkdir -p /work/classic && cd /work/classic
tar -C /sample --exclude='*.csproj' --exclude=bin --exclude=obj --exclude='bin-wsl' --exclude='obj-wsl' -cf - . | tar -xf -
cp /classic/App1.csproj App1.csproj
sed -i "s#</Project>#  <ItemGroup>\n    <PackageReference Include=\"Gtk4.Uwp\" Version=\"$version\" />\n  </ItemGroup>\n</Project>#" App1.csproj
cp /work/hello/nuget.config nuget.config
grep -q "<TargetPlatformIdentifier>UAP" App1.csproj
dotnet tool install Gtk4.ProjectConverter --version "$tool_version" --tool-path /work/tools \
  --add-source /feed --configfile nuget.config >/dev/null
rc=0; /work/tools/gtk4-convert --framework Uwp App1.csproj || rc=$?
[ "$rc" -eq 10 ] || { echo "gtk4-convert exited with $rc, expected 10." >&2; exit 1; }
rc=0; /work/tools/gtk4-convert --framework Uwp App1.csproj >/dev/null || rc=$?
[ "$rc" -eq 0 ] || { echo "The second gtk4-convert run exited with $rc, expected 0." >&2; exit 1; }
grep -q "<TargetFramework>net10.0</TargetFramework>" App1.csproj
! grep -q "UniversalWindowsPlatform" App1.csproj
dotnet build App1.csproj -nodeReuse:false 2>&1 | tail -n 5
test -f bin/Debug/net10.0/Assets/StoreLogo.png
test -f bin/Debug/net10.0/Strings/en-US/Resources.resw
if [ "$BUILD_ONLY" != 1 ]; then
  xvfb-run -a --server-args="-screen 0 1280x1024x24" env GDK_BACKEND=x11 GTK4_WINUI_SMOKE=1 \
    dotnet bin/Debug/net10.0/App1.dll | tee classic-smoke.log
  grep -q '^GTK4-WINUI-SMOKE title=.*Hello, UWP on GTK!' classic-smoke.log \
    || { echo "The classic app did not print the expected smoke line." >&2; exit 1; }
fi
cd /work/hello

if [ "$BUILD_ONLY" = 1 ]; then
  [ "$partial" = 1 ] && { echo "GATE PARTIAL (build only): the first build did not convert; see above." >&2; exit 4; }
  echo "GATE (build only) PASSED: converted and built on Linux; the run was skipped."
  exit 0
fi

echo "== run under Xvfb =="
xvfb-run -a --server-args="-screen 0 1280x1024x24" env GDK_BACKEND=x11 GTK4_WINUI_SMOKE=1 \
  dotnet bin/Debug/net10.0/App1.dll | tee smoke.log
line="$(grep '^GTK4-WINUI-SMOKE title=' smoke.log)"
case "$line" in
  *names=*Greeting*texts=*'Hello, UWP on GTK!'*) ;;
  *) echo "Unexpected smoke line: $line" >&2; exit 1 ;;
esac
[ "$partial" = 1 ] && { echo "GATE PARTIAL: built and ran, but the first build did not convert; see above." >&2; exit 4; }
echo "GATE PASSED: converted, built and ran on Linux."
INNER

# Git Bash on Windows: hand docker native paths and keep MSYS from rewriting the container paths.
if command -v cygpath >/dev/null 2>&1; then
  sample="$(cygpath -w "$sample")"; fixture="$(cygpath -w "$fixture")" ; classic="$(cygpath -w "$classic")"; packages="$(cygpath -w "$packages")"
  vendored="$(cygpath -w "$vendored")"
fi
extra=()
if [ -n "$cache" ]; then
  [ -d "$cache" ] || { echo "Missing directory: $cache" >&2; exit 2; }
  if command -v cygpath >/dev/null 2>&1; then cache="$(cygpath -w "$cache")"; fi
  extra=(-v "$cache:/hostcache:ro")
fi

MSYS_NO_PATHCONV=1 docker run --rm -e BUILD_ONLY="$build_only" \
  -v "$sample:/sample:ro" -v "$fixture:/fixture:ro" -v "$classic:/classic:ro" -v "$packages:/feed:ro" -v "$vendored:/gtksharp:ro" \
  ${extra[@]+"${extra[@]}"} "$image" bash -c "$inner"
