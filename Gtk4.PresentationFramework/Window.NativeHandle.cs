using System.Windows.Interop;

namespace System.Windows;

public partial class Window
{
	internal IntPtr NativeHandle => _window is { IsRealized: true } win ? GdkNativeHandle.Of(win) : IntPtr.Zero;

	// Realizing raises SourceInitialized, as creating the HWND does in WPF.
	internal IntPtr EnsureNativeHandle()
	{
		VerifyNotClosed();
		var win = (Gtk.Window)Widget;
		if (!win.IsRealized) win.Realize();
		return NativeHandle;
	}
}
