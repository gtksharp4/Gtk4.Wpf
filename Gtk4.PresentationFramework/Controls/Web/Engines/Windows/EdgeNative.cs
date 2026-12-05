using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.Windows.Controls.Web.Engines;

/// <summary>The loader entry points of WebView2Loader.dll and the GTK calls that locate the element in its HWND.</summary>
[SupportedOSPlatform("windows")]
static class EdgeNative
{
	const string Loader = "WebView2Loader.dll";
	const string Gtk = "gtk-4-1.dll";

	[StructLayout(LayoutKind.Sequential)]
	internal struct GrapheneRect
	{
		public float X, Y, Width, Height;
	}

	[DllImport(Loader, CharSet = CharSet.Unicode, ExactSpelling = true)]
	internal static extern int CreateCoreWebView2EnvironmentWithOptions(
		string? browserExecutableFolder, string? userDataFolder, ICoreWebView2EnvironmentOptions? environmentOptions,
		ICoreWebView2CreateCoreWebView2EnvironmentCompletedHandler environmentCreatedHandler);

	[DllImport(Loader, CharSet = CharSet.Unicode, ExactSpelling = true)]
	internal static extern int GetAvailableCoreWebView2BrowserVersionString(
		string? browserExecutableFolder, out IntPtr versionInfo);

	[DllImport(Gtk, EntryPoint = "gtk_widget_get_native", CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr WidgetGetNative(IntPtr widget);

	[DllImport(Gtk, EntryPoint = "gtk_native_get_surface", CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr NativeGetSurface(IntPtr native);

	[DllImport(Gtk, EntryPoint = "gtk_native_get_surface_transform", CallingConvention = CallingConvention.Cdecl)]
	internal static extern void NativeGetSurfaceTransform(IntPtr native, out double x, out double y);

	[DllImport(Gtk, EntryPoint = "gtk_widget_compute_bounds", CallingConvention = CallingConvention.Cdecl)]
	[return: MarshalAs(UnmanagedType.Bool)]
	internal static extern bool WidgetComputeBounds(IntPtr widget, IntPtr target, out GrapheneRect outBounds);

	[DllImport(Gtk, EntryPoint = "gdk_surface_get_scale", CallingConvention = CallingConvention.Cdecl)]
	internal static extern double SurfaceGetScale(IntPtr surface);

	[DllImport(Gtk, EntryPoint = "gdk_win32_surface_get_handle", CallingConvention = CallingConvention.Cdecl)]
	internal static extern IntPtr SurfaceGetHandle(IntPtr surface);
}
