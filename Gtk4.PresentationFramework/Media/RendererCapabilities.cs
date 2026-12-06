using System;
using System.Runtime.InteropServices;

namespace System.Windows.Media;

/// <summary>
/// What the GSK renderer of a widget's window can draw. The Cairo renderer (the software fallback of GTK) skips
/// nodes that have a 3D transform, so 3D CSS transforms need one of the GPU renderers.
/// </summary>
static class RendererCapabilities
{
#if NETSTANDARD2_0
	// No NativeLibrary on netstandard2.0: report the Cairo case, so projections take the 2D path.
	internal static bool? DrawsThreeD(Gtk.Widget widget) => false;
#else
	delegate IntPtr PtrFn(IntPtr a);

	static T Fn<T>(IntPtr lib, string symbol) where T : Delegate =>
		Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib, symbol));

	static IntPtr Load(string windows, string linux, string mac) => NativeLibrary.Load(
		RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? windows
		: RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? mac : linux);

	/// <summary>
	/// Whether 3D transforms of widgets in the window of <paramref name="widget"/> are drawn: true for the GPU
	/// renderers, false for the Cairo renderer, and null while the widget has no window renderer (not realized).
	/// </summary>
	internal static bool? DrawsThreeD(Gtk.Widget widget)
	{
		try
		{
			var gtk = Load("gtk-4-1.dll", "libgtk-4.so.1", "libgtk-4.1.dylib");
			var gobject = Load("gobject-2.0-0.dll", "libgobject-2.0.so.0", "libgobject-2.0.0.dylib");
			IntPtr native = Fn<PtrFn>(gtk, "gtk_widget_get_native")(widget.Handle);
			IntPtr renderer = native == IntPtr.Zero ? IntPtr.Zero : Fn<PtrFn>(gtk, "gtk_native_get_renderer")(native);
			if (renderer == IntPtr.Zero)
				return null;
			string? name = Marshal.PtrToStringAnsi(Fn<PtrFn>(gobject, "g_type_name_from_instance")(renderer));
			return name == null || name.IndexOf("Cairo", StringComparison.OrdinalIgnoreCase) < 0;
		}
		catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
		{
			return false;
		}
	}
#endif
}
