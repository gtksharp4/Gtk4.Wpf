using System;
using System.Collections.Concurrent;
using System.Linq;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace Microsoft.UI;

/// <summary>
/// Maps the layer's native handle values to the ids of windows, displays and icons and back. A window handle is the
/// real HWND on Windows and a value of the layer elsewhere (see <c>WindowRegistry</c>). GTK has no HMONITOR and no
/// HICON: a monitor handle is the handle of the GDK monitor and a <see cref="DisplayId"/> carries the same value;
/// an icon handle is whatever the app passes to <see cref="GetIconIdFromIcon"/>, which only remembers it, so
/// <see cref="GetIconFromIconId"/> gives back handles that call produced.
/// </summary>
public class Win32Interop
{
	static readonly ConcurrentDictionary<ulong, byte> _icons = new ConcurrentDictionary<ulong, byte>();

	public Win32Interop()
	{
	}

	public static WindowId GetWindowIdFromWindow(IntPtr hwnd) => new WindowId(unchecked((ulong)hwnd.ToInt64()));

	public static IntPtr GetWindowFromWindowId(WindowId windowId) =>
		WindowRegistry.Find(windowId.Value) != null || AppWindow.IsStandaloneId(windowId.Value)
			? new IntPtr(unchecked((long)windowId.Value)) : IntPtr.Zero;

	/// <summary>The id of the display whose monitor handle this is, or an id of 0 when no display has it.</summary>
	public static DisplayId GetDisplayIdFromMonitor(IntPtr hmonitor)
	{
		ulong value = unchecked((ulong)hmonitor.ToInt64());
		return value != 0 && DisplayArea.Source.Monitors().Any(m => m.Id == value) ? new DisplayId(value) : default;
	}

	/// <summary>The monitor handle of the display, or <see cref="IntPtr.Zero"/> when there is no such display.</summary>
	public static IntPtr GetMonitorFromDisplayId(DisplayId displayId) =>
		displayId.Value != 0 && DisplayArea.Source.Monitors().Any(m => m.Id == displayId.Value)
			? new IntPtr(unchecked((long)displayId.Value)) : IntPtr.Zero;

	public static IconId GetIconIdFromIcon(IntPtr hicon)
	{
		ulong value = unchecked((ulong)hicon.ToInt64());
		if (value == 0)
			return default;
		_icons[value] = 0;
		return new IconId(value);
	}

	public static IntPtr GetIconFromIconId(IconId iconId) =>
		iconId.Value != 0 && _icons.ContainsKey(iconId.Value) ? new IntPtr(unchecked((long)iconId.Value)) : IntPtr.Zero;
}
