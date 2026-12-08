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
# font-attribute tests fail. dbus-x11: the GTK 4 accessibility stack wants a session bus. gdb: the WinUI watchdog
# below prints the native stacks of a stalled test process.
sudo apt-get install -y -qq --no-install-recommends \
  libgtk-4-1 libwebkitgtk-6.0-4 \
  libgl1-mesa-dri libglx-mesa0 \
  xvfb dbus-x11 fonts-dejavu-core gdb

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
for proj in Gtk4.WindowsBase Gtk4.PresentationFramework Gtk4.MarkupCompiler Gtk4.WinUI.Foundation Gtk4.WinUI.Xaml Gtk4.Uwp.Xaml Gtk4.Uwp.WinUI2 Gtk4.Wpf.ProjectConverter; do
  dotnet pack "$proj/$proj.csproj" -c Debug --no-build
done

# Gtk4WinUIPackedNuspecTests inspects the WinUI drop-in package, packed the same way.
echo "== pack Gtk4.WinUI =="
dotnet pack Gtk4.WinUI/Gtk4.WinUI.csproj -c Debug --no-build

# Gtk4UwpPackedNuspecTests inspects the UWP drop-in package, packed the same way.
echo "== pack Gtk4.Uwp =="
dotnet pack Gtk4.Uwp/Gtk4.Uwp.csproj -c Debug --no-build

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

# The UWP layer: the source-mapping rewriter, the namespace map and the public API against the real UWP metadata.
echo "== Uwp.Conformance tests =="
run_annotated "Linux Uwp.Conformance.Tests" dotnet test Gtk4.Uwp.Conformance.Tests -c Debug --no-build --logger trx || failed=1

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
# --blame names the test that was running; --blame-hang dumps the process after 5 min in one test, and a crash makes
# the runtime write a dump. The managed stacks of every thread in those dumps are printed below.
run_winui_tests() {
  mkdir -p "$PWD/winui-dumps"
  DOTNET_DbgEnableMiniDump=1 DOTNET_DbgMiniDumpType=4 DOTNET_DbgMiniDumpName="$PWD/winui-dumps/core.%p" \
    GDK_BACKEND=x11 XF_GTK_REQUIRE_NATIVE=1 GTK4_REQUIRE_WEBVIEW=1 GSETTINGS_BACKEND=memory \
    WEBKIT_DISABLE_SANDBOX_THIS_IS_DANGEROUS=1 \
    xvfb-run -a --server-args="-screen 0 1280x1024x24" \
      dotnet test Gtk4.WinUI.Tests -c Debug --no-build --logger trx --blame \
        --blame-hang --blame-hang-timeout 5m --blame-hang-dump-type full
}
# The xunit v3 tests run in a child process (bin/.../Gtk4.WinUI.Tests) that --blame-hang does not dump: it dumps only
# vstest's host. That child has hung mid-run with flat memory and plenty free (run 47657954435). The watchdog samples the
# child every 10 s; once its CPU time and memory have not moved for 60 s it prints the child's managed stacks
# (dotnet-dump) and native stacks (gdb) before blame kills it.
dotnet tool install -g dotnet-dump >/dev/null 2>&1 || true
export PATH="$PATH:$HOME/.dotnet/tools"
winui_watchdog() {
  local last="" same=0 dumped=0 pid state
  while sleep 10; do
    # The test host's command line names Gtk4.WinUI.Tests.deps.json: match the test executable itself. xunit v3 may
    # start it twice (a parent that waits, the child that runs the tests): the newest is the child.
    pid=$(pgrep -n -f "Gtk4.WinUI.Tests/bin/Debug/net10.0/Gtk4.WinUI.Tests( |$)")
    [ -n "$pid" ] || continue
    state=$(ps -o times=,rss= -p "$pid" 2>/dev/null) || continue
    echo "$(date +%T) pid=$pid cpu_s+rss_kb=$state" >> winui-memory.log
    if [ "$state" = "$last" ]; then same=$((same + 1)); else same=0; last=$state; fi
    # Four still samples (40 s) leave time to dump before --blame-hang kills the process at 5 min. The native stacks
    # come first; gdb must not fetch debug symbols (Ubuntu sets DEBUGINFOD_URLS, and the downloads outlasted the
    # stall). A Heap dump (not Full: 5 GB took too long) gives the managed stacks.
    if [ "$same" -ge 4 ] && [ "$dumped" = 0 ]; then
      dumped=1
      touch winui-dumping
      {
        echo "== WinUI test process $pid idle for 40 s: $(ps -o args= -p "$pid" | cut -c1-160) =="
        echo "== native stacks =="
        sudo env -u DEBUGINFOD_URLS timeout 120 gdb -iex "set debuginfod enabled off" -p "$pid" -batch           -ex "thread apply all bt 25" 2>&1 | grep -E "^Thread|^#" | head -n 400
        echo "== managed stacks =="
        dotnet-dump collect -p "$pid" --type Heap -o "$PWD/winui-dumps/idle.$pid.dmp" 2>&1 | tail -n 3
        [ -f "$PWD/winui-dumps/idle.$pid.dmp" ] &&
          dotnet-dump analyze "$PWD/winui-dumps/idle.$pid.dmp" -c "clrthreads" -c "clrstack -all" -c "exit" 2>&1 |
          head -n 900
        rm -f "$PWD/winui-dumps/idle.$pid.dmp"
      } > winui-idle-stacks.log 2>&1
      rm -f winui-dumping
    fi
  done
}
mkdir -p "$PWD/winui-dumps"
winui_watchdog &
watchdog=$!
winui_failed=0
run_annotated "Linux WinUI.Tests" run_winui_tests || winui_failed=1
# Let a dump in progress finish (the process may already be gone) before the watchdog is stopped.
for _ in $(seq 1 30); do [ -f winui-dumping ] || break; sleep 10; done
kill "$watchdog" 2>/dev/null || true
if [ "$winui_failed" = 1 ]; then
  failed=1
  echo "== WinUI test process CPU time and memory (last samples) =="
  tail -n 20 winui-memory.log
  free -m
  sudo dmesg 2>/dev/null | grep -iE "out of memory|killed process" | tail -n 20 || true
  [ -s winui-idle-stacks.log ] && cat winui-idle-stacks.log
fi
dumps=$(find winui-dumps Gtk4.WinUI.Tests/TestResults \( -name "core.*" -o -name "*.dmp" \) 2>/dev/null)
if [ -n "$dumps" ]; then
  echo "== managed stacks of the crashed or hung WinUI test host =="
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

# The UWP smoke tests on real GTK 4 widgets, under the same Xvfb setup.
echo "== Uwp tests (real GTK 4 widgets, headless under Xvfb) =="
# Its WebView tests run the real WebKitGTK engine, which aborts the process (exit 134) when it cannot start its
# bubblewrap sandbox: the same harness settings as the WinUI step. --blame names the test running at a crash.
run_uwp_tests() {
  GDK_BACKEND=x11 XF_GTK_REQUIRE_NATIVE=1 GTK4_REQUIRE_WEBVIEW=1 GSETTINGS_BACKEND=memory \
    WEBKIT_DISABLE_SANDBOX_THIS_IS_DANGEROUS=1 \
    xvfb-run -a --server-args="-screen 0 1280x1024x24" \
      dotnet test Gtk4.Uwp.Tests -c Debug --no-build --logger trx --blame
}
run_annotated "Linux Uwp.Tests" run_uwp_tests || failed=1

# The UWP UI test driver and its UI tests (the Blank App and a catalog page), under the same Xvfb setup.
echo "== Uwp.Testing tests (UI driver over real GTK 4 widgets, headless under Xvfb) =="
run_uwp_ui_tests() {
  GDK_BACKEND=x11 XF_GTK_REQUIRE_NATIVE=1 GSETTINGS_BACKEND=memory \
    xvfb-run -a --server-args="-screen 0 1280x1024x24" \
      dotnet test Gtk4.Uwp.Testing.Tests -c Debug --no-build --filter "FullyQualifiedName!~ShellAppTests" --logger trx
}
run_annotated "Linux Uwp.Testing.Tests" run_uwp_ui_tests || failed=1

# The UWP shell app (Gtk4.UwpShellSample) on its own, so a failure names it (the step above ran it with the others).
echo "== Uwp shell app tests (headless under Xvfb) =="
run_uwp_shell_tests() {
  GDK_BACKEND=x11 XF_GTK_REQUIRE_NATIVE=1 GSETTINGS_BACKEND=memory \
    xvfb-run -a --server-args="-screen 0 1280x1024x24" \
      dotnet test Gtk4.Uwp.Testing.Tests -c Debug --no-build --filter "FullyQualifiedName~ShellAppTests" --logger trx
}
run_annotated "Linux Uwp shell app tests" run_uwp_shell_tests || failed=1

# The WinUI census tool: portable (it compiles a stand-in SDK in memory), no GTK and no display. It is not
# in the solution, so this builds it.
echo "== WinUICensus tests =="
run_annotated "Linux WinUICensus.Tests" dotnet test tools/WinUICensus.Tests -c Debug --logger trx || failed=1

# The drop-in gate: the pristine `dotnet new winui` project gets the Gtk4.WinUI package, converts, builds and runs
# headlessly, inside the dotnet SDK image (the runner has docker). Consumes the packages packed above; a bounded
# wait (the script times its first build), and a non-zero exit (4 = converted by hand only) fails the job.
echo "== WinUI drop-in end-to-end gate =="
WINUI_GATE_NUGET_CACHE="${NUGET_PACKAGES:-$HOME/.nuget/packages}" bash scripts/winui/hello-gate-linux.sh || failed=1

# The same gate for the UWP layer: the Blank App (.NET 9 style project) gets Gtk4.Uwp, converts, builds and runs.
echo "== UWP drop-in end-to-end gate =="
UWP_GATE_NUGET_CACHE="${NUGET_PACKAGES:-$HOME/.nuget/packages}" bash scripts/uwp/hello-gate-linux.sh || failed=1

exit "$failed"
