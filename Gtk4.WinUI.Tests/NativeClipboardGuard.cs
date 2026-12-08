using System.Runtime.CompilerServices;
using System.Windows;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Keeps the test run off the desktop clipboard, as in Gtk4.PresentationFramework.Tests: copy, cut and
/// Clipboard.SetContent go through the WPF clipboard backend, and a clipboard manager rendering what a test wrote
/// crashed the host in <c>gdk_win32_clipdrop_transmute_contentformat</c> while a later test ran. Reads are served by
/// the in-memory mirror. Set XF_GTK_NATIVE_CLIPBOARD=1 to run against the real clipboard.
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
