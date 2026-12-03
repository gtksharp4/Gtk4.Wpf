using System.Runtime.CompilerServices;
using System.Windows;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>
/// Keeps the test run off the desktop clipboard. Tests that copy, cut or clear used to push text, files, audio and
/// images to the real OS clipboard, where a clipboard manager (history, remote desktop) renders them while the next
/// test runs; one such render crashed the host in <c>gdk_win32_clipdrop_transmute_contentformat</c>. The in-memory
/// mirror still serves every read. Set XF_GTK_NATIVE_CLIPBOARD=1 to run against the real clipboard. The guard covers
/// only writes through the layer's clipboard backend: GTK's own text-widget clipboard actions bypass it.
/// </summary>
static class NativeClipboardGuard
{
	[ModuleInitializer]
	internal static void Disable()
	{
		if (System.Environment.GetEnvironmentVariable("XF_GTK_NATIVE_CLIPBOARD") != "1")
			GtkClipboardBackend.NativeEnabled = false;
	}
}
