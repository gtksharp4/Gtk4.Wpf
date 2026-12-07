#!/usr/bin/env bash
# Runs the UWP shell app UI tests (Gtk4.Uwp.Testing.Tests, class ShellAppTests: navigation, back, theme, suspend and
# restore of Gtk4.UwpShellSample) on Linux in a container, headlessly under Xvfb.
#
# The committed state of the current branch goes in as a git bundle (uncommitted changes are not tested); the
# container installs libgtk-4-1 and Xvfb, builds the test project and runs the tests with XF_GTK_REQUIRE_NATIVE=1.
#
# Usage: scripts/uwp/shell-tests-linux.sh            (needs docker)
# Overrides: UWP_SHELL_IMAGE, UWP_SHELL_FILTER (a dotnet test --filter expression).
set -euo pipefail

repo="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
image="${UWP_SHELL_IMAGE:-mcr.microsoft.com/dotnet/sdk:10.0-noble}"
filter="${UWP_SHELL_FILTER:-FullyQualifiedName~ShellAppTests}"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

gitdir="$repo"; workdir="$work"
if command -v cygpath >/dev/null 2>&1; then gitdir="$(cygpath -m "$repo")"; workdir="$(cygpath -m "$work")"; fi
git -C "$gitdir" bundle create "$workdir/repo.bundle" HEAD >/dev/null
branch_sha="$(git -C "$gitdir" rev-parse HEAD)"

read -r -d '' inner <<'INNER' || true
set -euo pipefail
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 NO_AT_BRIDGE=1 DOTNET_ROLL_FORWARD=Major
apt-get update -qq
apt-get install -y -qq --no-install-recommends git libgtk-4-1 libgl1-mesa-dri libglx-mesa0 xvfb xauth dbus-x11 \
  fonts-dejavu-core >/dev/null
git clone -q /in/repo.bundle /work/repo
cd /work/repo
git checkout -q "$SHA"
# SourceLink needs an http(s) remote.
git remote set-url origin https://example.invalid/repo.git
dotnet build Gtk4.Uwp.Testing.Tests -c Debug -p:GeneratePackageOnBuild=false -p:EnableWindowsTargeting=true 2>&1 | tail -n 5
GDK_BACKEND=x11 XF_GTK_REQUIRE_NATIVE=1 GSETTINGS_BACKEND=memory \
  xvfb-run -a --server-args="-screen 0 1280x1024x24" \
  dotnet test Gtk4.Uwp.Testing.Tests -c Debug --no-build --filter "$FILTER"
INNER

if command -v cygpath >/dev/null 2>&1; then work_native="$(cygpath -w "$work")"; else work_native="$work"; fi
MSYS_NO_PATHCONV=1 docker run --rm --init -e SHA="$branch_sha" -e FILTER="$filter" -v "$work_native:/in:ro" "$image" bash -c "$inner"
