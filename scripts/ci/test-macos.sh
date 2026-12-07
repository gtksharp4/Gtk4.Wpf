#!/usr/bin/env bash
# CI (macOS): build the WPF-on-GTK 4 backend and run its unit-test suites.
#
# The netstandard2.0 CS0518 failures unique to the GitHub macOS-arm64 runner (its netstandard2.0
# targeting pack resolves to nothing) are handled in the library csproj files: on macOS they disable
# the implicit framework reference and reference netstandard.dll explicitly from the NETStandard.Library
# package. The build command here is therefore identical to Windows/Linux - no extra restore flags.
#
# The real-GTK-4 renderer suite runs through a thread-0 runner (GTK 4's Quartz backend requires thread
# 0, which `dotnet test` owns): the test assembly is executed directly and its custom entry point
# (Program.cs) owns thread 0. GtkSharp4 is restored from the committed vendored feed; the native GTK 4
# runtime comes from Homebrew.
set -euo pipefail

# shellcheck source=annotate-failures.sh
source "$(dirname "$0")/annotate-failures.sh"

export DOTNET_CLI_TELEMETRY_OPTOUT=1

# The macOS runner's git cannot resolve the branch for GitInfo, so the assembly version falls back to
# $(VersionPrefix) in Version.targets - see the comment there. No git configuration is needed here.
echo "== build (Debug; GeneratePackageOnBuild off) =="
# The filter leaves out the WPF HelloWorld sample (net10.0-windows): it needs the Windows SDK.
dotnet build Gtk4.Wpf.CrossPlatform.slnf -c Debug -p:GeneratePackageOnBuild=false

# The logic suites (WindowsBase DP/dispatcher, MarkupCompiler XAML->code, Wpf.ProjectConverter) need
# no GTK runtime.
echo "== WindowsBase unit tests =="
run_annotated "macOS WindowsBase.Tests" dotnet test Gtk4.WindowsBase.Tests -c Debug --no-build --logger trx

echo "== MarkupCompiler unit tests =="
run_annotated "macOS MarkupCompiler.Tests" dotnet test Gtk4.MarkupCompiler.Tests -c Debug --no-build --logger trx

# PackedNuspecTests inspects the real package; the build above runs with GeneratePackageOnBuild off.
echo "== pack Gtk4.Wpf =="
dotnet pack Gtk4.Wpf/Gtk4.Wpf.csproj -c Debug --no-build

# Gtk4WinUIPackedNuspecTests inspects the WinUI drop-in package, packed the same way.
echo "== pack Gtk4.WinUI =="
dotnet pack Gtk4.WinUI/Gtk4.WinUI.csproj -c Debug --no-build

# Gtk4UwpPackedNuspecTests inspects the UWP drop-in package, packed the same way.
echo "== pack Gtk4.Uwp =="
dotnet pack Gtk4.Uwp/Gtk4.Uwp.csproj -c Debug --no-build

echo "== Wpf.ProjectConverter unit tests =="
run_annotated "macOS ProjectConverter.Tests" \
	dotnet test Gtk4.Wpf.ProjectConverter.Tests -c Debug --no-build --logger trx

# The WinUI logic suites: the Foundation surface (conformance against the real WinUI metadata) and the WinUI
# markup compiler. No GTK runtime.
echo "== WinUI Foundation unit tests =="
run_annotated "macOS WinUI.Foundation.Tests" dotnet test Gtk4.WinUI.Foundation.Tests -c Debug --no-build --logger trx

# The WPF layer public API against the real Microsoft.WindowsDesktop.App.Ref metadata (restores on any OS).
echo "== Wpf.Conformance tests =="
run_annotated "macOS Wpf.Conformance.Tests" dotnet test Gtk4.Wpf.Conformance.Tests -c Debug --no-build --logger trx

# The UWP layer: the source-mapping rewriter, the namespace map and the public API against the real UWP metadata.
echo "== Uwp.Conformance tests =="
run_annotated "macOS Uwp.Conformance.Tests" dotnet test Gtk4.Uwp.Conformance.Tests -c Debug --no-build --logger trx

echo "== WinUI MarkupCompiler unit tests =="
run_annotated "macOS WinUI.MarkupCompiler.Tests" dotnet test Gtk4.WinUI.MarkupCompiler.Tests -c Debug --no-build --logger trx

# The WinUI census tool is portable (it compiles a stand-in SDK in memory); not in the solution, so this builds it.
echo "== WinUICensus tests =="
run_annotated "macOS WinUICensus.Tests" dotnet test tools/WinUICensus.Tests -c Debug --logger trx

echo "== install the GTK 4 runtime via Homebrew =="
brew install gtk4 >/dev/null
GTK_PREFIX="$(brew --prefix)"
pkg-config --modversion gtk4 2>/dev/null || true

# DYLD_FALLBACK_LIBRARY_PATH is set INLINE for the renderer command only (with the default dirs
# preserved): overriding it before the build drops the dirs the SDK compiler needs. XF_GTK_MAC_RUNNER
# selects the thread-0 path in Program.cs; XF_GTK_REQUIRE_NATIVE turns "no GTK runtime" into a failure.
echo "== PresentationFramework tests (real GTK 4 widgets, thread-0 runner over Quartz) =="
GTK_DLL="Gtk4.PresentationFramework.Tests/bin/Debug/net10.0/Gtk4.PresentationFramework.Tests.dll"
# -verbose prints STARTING/FINISHED per test, so a native Quartz crash names the test it died on.
# A function, not `env VAR=... cmd`: SIP strips DYLD_* when a protected binary such as /usr/bin/env
# starts, so the variable would never reach dotnet.
run_gtk_tests() {
	DYLD_FALLBACK_LIBRARY_PATH="$GTK_PREFIX/lib:/usr/local/lib:/usr/lib:/lib" \
		XF_GTK_MAC_RUNNER=1 XF_GTK_REQUIRE_NATIVE=1 GTK4_REQUIRE_WEBVIEW=1 \
		dotnet exec "$GTK_DLL" -verbose
}
# Every GTK suite always runs (this job does not gate): a failure in one must not hide the others.
gtk_rc=0
run_annotated "macOS PresentationFramework.Tests" run_gtk_tests || gtk_rc=$?

# Same thread-0 runner for the UI driver tests: Program.cs hands thread 0 to GtkThread.RunOnCurrentThread.
echo "== Wpf.Testing tests (UI driver, thread-0 runner over Quartz) =="
UI_DLL="Gtk4.Wpf.Testing.Tests/bin/Debug/net10.0/Gtk4.Wpf.Testing.Tests.dll"
run_ui_tests() {
	DYLD_FALLBACK_LIBRARY_PATH="$GTK_PREFIX/lib:/usr/local/lib:/usr/lib:/lib" \
		XF_GTK_MAC_RUNNER=1 XF_GTK_REQUIRE_NATIVE=1 \
		dotnet exec "$UI_DLL" -verbose
}
ui_rc=0
run_annotated "macOS Wpf.Testing.Tests" run_ui_tests || ui_rc=$?

# The WinUI elements on real GTK 4 widgets, through the same thread-0 runner (Gtk4.WinUI.Tests/Program.cs).
echo "== WinUI tests (real GTK 4 widgets, thread-0 runner over Quartz) =="
WINUI_DLL="Gtk4.WinUI.Tests/bin/Debug/net10.0/Gtk4.WinUI.Tests.dll"
run_winui_tests() {
	DYLD_FALLBACK_LIBRARY_PATH="$GTK_PREFIX/lib:/usr/local/lib:/usr/lib:/lib" \
		XF_GTK_MAC_RUNNER=1 XF_GTK_REQUIRE_NATIVE=1 GTK4_REQUIRE_WEBVIEW=1 \
		dotnet exec "$WINUI_DLL" -verbose
}
winui_rc=0
run_annotated "macOS WinUI.Tests" run_winui_tests || winui_rc=$?

# The WinUI UI test driver and its UI tests, through the same thread-0 runner (Gtk4.WinUI.Testing.Tests/Program.cs).
echo "== WinUI.Testing tests (UI driver, thread-0 runner over Quartz) =="
WINUI_UI_DLL="Gtk4.WinUI.Testing.Tests/bin/Debug/net10.0/Gtk4.WinUI.Testing.Tests.dll"
run_winui_ui_tests() {
	DYLD_FALLBACK_LIBRARY_PATH="$GTK_PREFIX/lib:/usr/local/lib:/usr/lib:/lib" \
		XF_GTK_MAC_RUNNER=1 XF_GTK_REQUIRE_NATIVE=1 \
		dotnet exec "$WINUI_UI_DLL" -verbose
}
winui_ui_rc=0
run_annotated "macOS WinUI.Testing.Tests" run_winui_ui_tests || winui_ui_rc=$?

# The UWP smoke tests, through the same thread-0 runner (the shared Program.cs of Gtk4.WinUI.Tests).
echo "== Uwp tests (real GTK 4 widgets, thread-0 runner over Quartz) =="
UWP_DLL="Gtk4.Uwp.Tests/bin/Debug/net10.0/Gtk4.Uwp.Tests.dll"
run_uwp_tests() {
	DYLD_FALLBACK_LIBRARY_PATH="$GTK_PREFIX/lib:/usr/local/lib:/usr/lib:/lib" \
		XF_GTK_MAC_RUNNER=1 XF_GTK_REQUIRE_NATIVE=1 \
		dotnet exec "$UWP_DLL" -verbose
}
uwp_rc=0
run_annotated "macOS Uwp.Tests" run_uwp_tests || uwp_rc=$?

# The UWP UI test driver, through the same thread-0 runner (Gtk4.Uwp.Testing.Tests/Program.cs).
echo "== Uwp.Testing tests (UI driver, thread-0 runner over Quartz) =="
UWP_UI_DLL="Gtk4.Uwp.Testing.Tests/bin/Debug/net10.0/Gtk4.Uwp.Testing.Tests.dll"
run_uwp_ui_tests() {
	DYLD_FALLBACK_LIBRARY_PATH="$GTK_PREFIX/lib:/usr/local/lib:/usr/lib:/lib" \
		XF_GTK_MAC_RUNNER=1 XF_GTK_REQUIRE_NATIVE=1 \
		dotnet exec "$UWP_UI_DLL" -noclass "Gtk4.Uwp.Testing.Tests.ShellAppTests" -verbose
}
uwp_ui_rc=0
run_annotated "macOS Uwp.Testing.Tests" run_uwp_ui_tests || uwp_ui_rc=$?

# The UWP shell app (Gtk4.UwpShellSample: navigation, back, theme, suspend and restore), as its own annotated step so a
# failure names it. Same runner, filtered to the shell tests. Not run on a Mac by the author of this step.
echo "== Uwp shell app tests (thread-0 runner over Quartz) =="
run_uwp_shell_tests() {
	DYLD_FALLBACK_LIBRARY_PATH="$GTK_PREFIX/lib:/usr/local/lib:/usr/lib:/lib" \
		XF_GTK_MAC_RUNNER=1 XF_GTK_REQUIRE_NATIVE=1 \
		dotnet exec "$UWP_UI_DLL" -class "Gtk4.Uwp.Testing.Tests.ShellAppTests" -verbose
}
uwp_shell_rc=0
run_annotated "macOS Uwp shell app tests" run_uwp_shell_tests || uwp_shell_rc=$?
[ "$gtk_rc" -eq 0 ] && [ "$ui_rc" -eq 0 ] && [ "$winui_rc" -eq 0 ] && [ "$winui_ui_rc" -eq 0 ] && [ "$uwp_rc" -eq 0 ] && [ "$uwp_ui_rc" -eq 0 ] && [ "$uwp_shell_rc" -eq 0 ]
