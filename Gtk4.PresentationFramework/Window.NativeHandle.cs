using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace System.Windows;

public partial class Window
{
	bool _ensuringHandle;

	internal IntPtr NativeHandle => _window is { IsRealized: true } win ? GdkNativeHandle.Of(win) : IntPtr.Zero;

	// GTK 4 realizes a toplevel only when it is shown (gtk_widget_realize leaves it unrealized), so the surface is
	// created by mapping and at once unmapping the window; it stays realized. Loaded is not raised for that map.
	// Realizing raises SourceInitialized, as creating the HWND does in WPF. Only Windows has an HWND, so elsewhere
	// the window is not realized: SourceInitialized is raised once and the handle is IntPtr.Zero.
	internal IntPtr EnsureNativeHandle()
	{
		VerifyNotClosed();
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			RaiseSourceInitializedOnce();
			return IntPtr.Zero;
		}
		var win = (Gtk.Window)Widget;
		if (!win.IsRealized)
		{
			_ensuringHandle = true;
			try
			{
				win.Show();
				win.Hide();
			}
			finally
			{
				_ensuringHandle = false;
			}
		}
		return NativeHandle;
	}
}
