#!/usr/bin/env bash
# CI (Linux): build the WPF-on-GTK 4 backend and run its unit-test suites headlessly.
#
# Unlike Windows (gvsbuild) the Linux GTK 4 runtime comes from the distro: Ubuntu 24.04 ships
# libgtk-4-1. The renderer tests are real GTK 4 widgets, so they run under Xvfb with GDK_BACKEND=x11
# (the GTK backend's pixbuf/screenshot paths are unsupported on Wayland); the screen must be large
# enough for the 800x600 test windows, hence 1280x1024 rather than Xvfb's 640x480 default.
#
# GtkSharp4 is restored from the committed vendored feed (build/gtksharp4-packages, see NuGet.config).
# Assumes .NET from actions/setup-dotnet.
set -euo pipefail

# shellcheck source=annotate-failures.sh
source "$(dirname "$0")/annotate-failures.sh"

export DOTNET_CLI_TELEMETRY_OPTOUT=1

echo "== install the GTK 4 runtime, a headless X server and fonts =="
sudo apt-get update -qq
# fonts-dejavu-core: a runner with no fonts makes Pango measure bold and regular identically and the
# font-attribute tests fail. dbus-x11: the GTK 4 accessibility stack wants a session bus.
sudo apt-get install -y -qq --no-install-recommends \
  libgtk-4-1 libwebkitgtk-6.0-4 \
  libgl1-mesa-dri libglx-mesa0 \
  xvfb dbus-x11 fonts-dejavu-core

echo "== report native GTK version =="
dpkg -s libgtk-4-1 2>/dev/null | grep -i '^Version' || true

echo "== build (Debug; GeneratePackageOnBuild off - CI tests, it does not pack) =="
# The filter leaves out the WPF HelloWorld sample (net10.0-windows): it needs the Windows SDK.
dotnet build Gtk4.Wpf.CrossPlatform.slnf -c Debug -p:GeneratePackageOnBuild=false

# Every suite runs even when an earlier one fails (as on macOS), so one red suite does not hide the others;
# the script exits non-zero at the end.
failed=0

# The logic suites (WindowsBase DP/dispatcher, MarkupCompiler XAML->code, Wpf.ProjectConverter) need
# no GTK runtime or display.
echo "== WindowsBase unit tests =="
run_annotated "Linux WindowsBase.Tests" dotnet test Gtk4.WindowsBase.Tests -c Debug --no-build --logger trx || failed=1

echo "== MarkupCompiler unit tests =="
run_annotated "Linux MarkupCompiler.Tests" dotnet test Gtk4.MarkupCompiler.Tests -c Debug --no-build --logger trx || failed=1

# PackedNuspecTests inspects the real package; the build above runs with GeneratePackageOnBuild off.
echo "== pack Gtk4.Wpf =="
dotnet pack Gtk4.Wpf/Gtk4.Wpf.csproj -c Debug --no-build

# The drop-in end-to-end gate
# below restores Gtk4.WinUI from this feed, so its dependency packages are packed too (a multi-targeted project
# packs from its own outer pack; --no-build reuses the build above).
echo "== pack the Gtk4.WinUI dependencies =="
for proj in Gtk4.WindowsBase Gtk4.PresentationFramework Gtk4.MarkupCompiler Gtk4.WinUI.Foundation Gtk4.WinUI.Xaml; do
  dotnet pack "$proj/$proj.csproj" -c Debug --no-build
done

# Gtk4WinUIPackedNuspecTests inspects the WinUI drop-in package, packed the same way.
echo "== pack Gtk4.WinUI =="
dotnet pack Gtk4.WinUI/Gtk4.WinUI.csproj -c Debug --no-build

echo "== Wpf.ProjectConverter unit tests =="
run_annotated "Linux ProjectConverter.Tests" \
	dotnet test Gtk4.Wpf.ProjectConverter.Tests -c Debug --no-build --logger trx || failed=1

# The WinUI logic suites: the Foundation surface (conformance against the real WinUI metadata) and the WinUI
# markup compiler. No GTK runtime or display.
echo "== WinUI Foundation unit tests =="
run_annotated "Linux WinUI.Foundation.Tests" dotnet test Gtk4.WinUI.Foundation.Tests -c Debug --no-build --logger trx || failed=1

# The WPF layer public API against the real Microsoft.WindowsDesktop.App.Ref metadata (restores on any OS).
echo "== Wpf.Conformance tests =="
run_annotated "Linux Wpf.Conformance.Tests" dotnet test Gtk4.Wpf.Conformance.Tests -c Debug --no-build --logger trx || failed=1

echo "== WinUI MarkupCompiler unit tests =="
run_annotated "Linux WinUI.MarkupCompiler.Tests" dotnet test Gtk4.WinUI.MarkupCompiler.Tests -c Debug --no-build --logger trx || failed=1

# XF_GTK_REQUIRE_NATIVE turns "no display / no GTK runtime" from a skip into a failure: both are
# installed above, so an unusable environment means the apt or Xvfb step silently broke.
echo "== PresentationFramework tests (real GTK 4 widgets, headless under Xvfb) =="
run_gtk_tests() {
  GDK_BACKEND=x11 XF_GTK_REQUIRE_NATIVE=1 GTK4_REQUIRE_WEBVIEW=1 GSETTINGS_BACKEND=memory \
    WEBKIT_DISABLE_SANDBOX_THIS_IS_DANGEROUS=1 \
    xvfb-run -a --server-args="-screen 0 1280x1024x24" \
      dotnet test Gtk4.PresentationFramework.Tests -c Debug --no-build --logger trx
}
run_annotated "Linux PresentationFramework.Tests" run_gtk_tests || failed=1

# The UI test driver and the sample UI tests share the GTK setup above; they also run under Xvfb.
echo "== Wpf.Testing tests (UI driver over real GTK 4 widgets and official samples, headless under Xvfb) =="
run_ui_tests() {
  GDK_BACKEND=x11 XF_GTK_REQUIRE_NATIVE=1 GSETTINGS_BACKEND=memory \
    xvfb-run -a --server-args="-screen 0 1280x1024x24" \
      dotnet test Gtk4.Wpf.Testing.Tests -c Debug --no-build --logger trx
}
run_annotated "Linux Wpf.Testing.Tests" run_ui_tests || failed=1

# The WinUI elements on real GTK 4 widgets, under the same Xvfb setup.
echo "== WinUI tests (real GTK 4 widgets, headless under Xvfb) =="
# The WebView2 tests run the real WebKitGTK engine; GTK4_REQUIRE_WEBVIEW makes a missing library a failure. Under
# a CI VM (Ubuntu 24.04 restricts unprivileged user namespaces) WebKit cannot start its bubblewrap sandbox and
# aborts, so the harness (not the product) turns the sandbox off.
# The host has crashed or hung mid-run on CI (exit 139 / 134, a different test each time, after a stall of 1-6 min).
# --blame names the test that was running; --blame-hang dumps the process after 2 min in one test, and a crash makes
# the runtime write a dump. The managed stacks of every thread in those dumps are printed below.
run_winui_tests() {
  mkdir -p "$PWD/winui-dumps"
  DOTNET_DbgEnableMiniDump=1 DOTNET_DbgMiniDumpType=4 DOTNET_DbgMiniDumpName="$PWD/winui-dumps/core.%p" \
    GDK_BACKEND=x11 XF_GTK_REQUIRE_NATIVE=1 GTK4_REQUIRE_WEBVIEW=1 GSETTINGS_BACKEND=memory \
    WEBKIT_DISABLE_SANDBOX_THIS_IS_DANGEROUS=1 \
    xvfb-run -a --server-args="-screen 0 1280x1024x24" \
      dotnet test Gtk4.WinUI.Tests -c Debug --no-build --logger trx --blame \
        --blame-hang --blame-hang-timeout 2m --blame-hang-dump-type full
}
# The test process has also died without a runtime dump, its output cut mid-line (run 47651137536), which points at a
# kill from outside, such as the OOM killer. Sample its memory every 10 s so a failure shows whether it was growing.
( while sleep 10; do
    ps -eo rss=,args= --sort=-rss 2>/dev/null | head -n 2 |
      awk -v t="$(date +%T)" '{ printf "%s rss=%d MB %s\n", t, $1/1024, substr($0, index($0, $2), 90) }'
  done ) > winui-memory.log 2>&1 &
sampler=$!
winui_failed=0
run_annotated "Linux WinUI.Tests" run_winui_tests || winui_failed=1
kill "$sampler" 2>/dev/null || true
if [ "$winui_failed" = 1 ]; then
  failed=1
  echo "== WinUI test process memory (last samples) =="
  tail -n 30 winui-memory.log
  free -m
  echo "== kernel OOM kills =="
  sudo dmesg 2>/dev/null | grep -iE "out of memory|killed process|oom" | tail -n 20 || true
fi
dumps=$(find winui-dumps Gtk4.WinUI.Tests/TestResults \( -name "core.*" -o -name "*.dmp" \) 2>/dev/null)
if [ -n "$dumps" ]; then
  echo "== managed stacks of the crashed or hung WinUI test host =="
  dotnet tool install -g dotnet-dump >/dev/null && export PATH="$PATH:$HOME/.dotnet/tools"
  for d in $dumps; do
    echo "-- $d"
    dotnet-dump analyze "$d" -c "clrthreads" -c "clrstack -all" -c "exit" 2>&1 | head -700
  done
fi

# The WinUI UI test driver and its UI tests (the template app and a catalog page), under the same Xvfb setup.
echo "== WinUI.Testing tests (UI driver over real GTK 4 widgets, headless under Xvfb) =="
run_winui_ui_tests() {
  GDK_BACKEND=x11 XF_GTK_REQUIRE_NATIVE=1 GSETTINGS_BACKEND=memory \
    xvfb-run -a --server-args="-screen 0 1280x1024x24" \
      dotnet test Gtk4.WinUI.Testing.Tests -c Debug --no-build --logger trx
}
run_annotated "Linux WinUI.Testing.Tests" run_winui_ui_tests || failed=1

# The WinUI census tool: portable (it compiles a stand-in SDK in memory), no GTK and no display. It is not
# in the solution, so this builds it.
echo "== WinUICensus tests =="
run_annotated "Linux WinUICensus.Tests" dotnet test tools/WinUICensus.Tests -c Debug --logger trx || failed=1

# The drop-in gate: the pristine `dotnet new winui` project gets the Gtk4.WinUI package, converts, builds and runs
# headlessly, inside the dotnet SDK image (the runner has docker). Consumes the packages packed above; a bounded
# wait (the script times its first build), and a non-zero exit (4 = converted by hand only) fails the job.
echo "== WinUI drop-in end-to-end gate =="
WINUI_GATE_NUGET_CACHE="${NUGET_PACKAGES:-$HOME/.nuget/packages}" bash scripts/winui/hello-gate-linux.sh || failed=1

exit "$failed"
