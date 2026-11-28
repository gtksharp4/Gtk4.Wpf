using System.Runtime.InteropServices;

namespace System.Windows.Interop;

/// <summary>
/// Native-handle access for a <see cref="Window"/>. On Windows <see cref="Handle"/> is the HWND of the GTK surface
/// (<c>gdk_win32_surface_get_handle</c>); other backends (X11, Wayland, Quartz) expose none through this API and
/// report <see cref="IntPtr.Zero"/>.
/// </summary>
public sealed class WindowInteropHelper
{
	readonly Window _window;

	/// <exception cref="ArgumentNullException"/>
	public WindowInteropHelper(Window window) => _window = window ?? throw new ArgumentNullException(nameof(window));

	/// <summary>The native handle, or <see cref="IntPtr.Zero"/> while the window is not created or has none.</summary>
	public IntPtr Handle => _window.NativeHandle;

	/// <summary>
	/// The handle of the owner window: reading gives the owner's <see cref="Handle"/>; assigning the handle of another
	/// <see cref="Window"/> of the application makes it the owner, zero clears it. A handle that belongs to no
	/// <see cref="Window"/> of this application cannot be an owner (GTK transients are windows) and is ignored.
	/// </summary>
	public IntPtr Owner
	{
		get => _window.Owner?.NativeHandle ?? IntPtr.Zero;
		set
		{
			if (value == IntPtr.Zero)
			{
				_window.Owner = null;
				return;
			}
			var app = Application.Current;
			if (app == null) return;
			foreach (Window candidate in app.Windows)
			{
				if (!ReferenceEquals(candidate, _window) && candidate.NativeHandle == value)
				{
					_window.Owner = candidate;
					return;
				}
			}
		}
	}

	/// <summary>
	/// Creates the native window if it does not exist yet (without showing it) and returns its handle.
	/// </summary>
	public IntPtr EnsureHandle() => _window.EnsureNativeHandle();
}

static class GdkNativeHandle
{
	[DllImport("gtk-4-1.dll", EntryPoint = "gdk_win32_surface_get_handle", CallingConvention = CallingConvention.Cdecl)]
	static extern IntPtr GetWin32Handle(IntPtr surface);

	/// <summary>
	/// The HWND of a realized GTK window on Windows; <see cref="IntPtr.Zero"/> elsewhere or when unavailable.
	/// </summary>
	internal static IntPtr Of(Gtk.Window window)
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return IntPtr.Zero;
		try
		{
			var surface = window.Surface;
			return surface == null ? IntPtr.Zero : GetWin32Handle(surface.Handle);
		}
		catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
		{
			return IntPtr.Zero;
		}
	}
}
