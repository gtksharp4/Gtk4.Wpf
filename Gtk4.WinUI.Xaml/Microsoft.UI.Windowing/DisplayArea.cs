using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Graphics;

namespace Microsoft.UI.Windowing;

/// <summary>What <see cref="DisplayArea"/> returns when the point, rectangle or window is on no display.</summary>
public enum DisplayAreaFallback
{
	None = 0,
	Primary = 1,
	Nearest = 2,
}

/// <summary>One display as the monitor source reports it.</summary>
readonly struct MonitorInfo
{
	public MonitorInfo(ulong id, RectInt32 bounds, bool isPrimary)
	{
		Id = id;
		Bounds = bounds;
		IsPrimary = isPrimary;
	}

	public ulong Id { get; }

	public RectInt32 Bounds { get; }

	public bool IsPrimary { get; }
}

/// <summary>Lists the displays; replaceable, so that tests describe a multi-monitor desktop without one.</summary>
interface IMonitorSource
{
	IReadOnlyList<MonitorInfo> Monitors();
}

/// <summary>The monitors of the default GDK display. GTK 4 has no primary monitor, so the first one is.</summary>
sealed class GdkMonitorSource : IMonitorSource
{
	public IReadOnlyList<MonitorInfo> Monitors()
	{
		var result = new List<MonitorInfo>();
		try
		{
			var list = Gdk.Display.Default?.Monitors;
			if (list == null)
				return result;
			for (uint i = 0; i < list.NItems; i++)
			{
				if (list.GetObject(i) is not Gdk.Monitor monitor)
					continue;
				var g = monitor.Geometry;
				result.Add(new MonitorInfo((ulong)monitor.Handle.ToInt64(), new RectInt32(g.X, g.Y, g.Width, g.Height), i == 0));
			}
		}
		catch (Exception)
		{
			// No GTK runtime or display: there are no displays to report.
		}
		return result;
	}
}

/// <summary>
/// A display. Bounds are in the logical pixels GTK uses for windows (the same unit as <see cref="AppWindow.Size"/>),
/// not in physical pixels. GTK 4 reports no work area (the screen without the taskbar), so <see cref="WorkArea"/>
/// equals <see cref="OuterBounds"/>, and no primary display, so the first monitor is primary. A
/// <see cref="CreateWatcher"/> watcher follows the monitor list. A window's display is found from its <see cref="AppWindow.Position"/> and
/// <see cref="AppWindow.Size"/>; where GTK does not let the app read the position (Wayland), a window is taken to be
/// on the primary display.
/// </summary>
public sealed partial class DisplayArea
{
	readonly MonitorInfo _info;

	DisplayArea(MonitorInfo info)
	{
		_info = info;
	}

	internal static IMonitorSource Source { get; set; } = new GdkMonitorSource();

	/// <summary>The primary display, or null without a display.</summary>
	public static DisplayArea Primary => All().FirstOrDefault(d => d.IsPrimary)!;

	public DisplayId DisplayId => new DisplayId(_info.Id);

	public bool IsPrimary => _info.IsPrimary;

	public RectInt32 OuterBounds => _info.Bounds;

	public RectInt32 WorkArea => _info.Bounds;

	public static IReadOnlyList<DisplayArea> FindAll() => All();

	public static DisplayArea GetFromDisplayId(DisplayId displayId) =>
		All().FirstOrDefault(d => d._info.Id == displayId.Value)!;

	public static DisplayArea GetFromWindowId(WindowId windowId, DisplayAreaFallback displayAreaFallback)
	{
		CheckFallback(displayAreaFallback);
		var window = AppWindow.GetFromWindowId(windowId);
		if (window == null)
			return Fallback(displayAreaFallback, null)!;
		var position = window.Position;
		var size = window.Size;
		return GetFromRect(new RectInt32(position.X, position.Y, size.Width, size.Height), displayAreaFallback);
	}

	public static DisplayArea GetFromPoint(PointInt32 point, DisplayAreaFallback displayAreaFallback)
	{
		CheckFallback(displayAreaFallback);
		foreach (var display in All())
		{
			var b = display._info.Bounds;
			if (point.X >= b.X && point.X < b.X + b.Width && point.Y >= b.Y && point.Y < b.Y + b.Height)
				return display;
		}
		return Fallback(displayAreaFallback, new PointInt32(point.X, point.Y))!;
	}

	/// <summary>The display the rectangle overlaps most.</summary>
	public static DisplayArea GetFromRect(RectInt32 rect, DisplayAreaFallback displayAreaFallback)
	{
		CheckFallback(displayAreaFallback);
		DisplayArea? best = null;
		long bestArea = 0;
		foreach (var display in All())
		{
			var b = display._info.Bounds;
			long width = Math.Min((long)rect.X + rect.Width, (long)b.X + b.Width) - Math.Max(rect.X, b.X);
			long height = Math.Min((long)rect.Y + rect.Height, (long)b.Y + b.Height) - Math.Max(rect.Y, b.Y);
			long area = width > 0 && height > 0 ? width * height : 0;
			if (area > bestArea)
			{
				best = display;
				bestArea = area;
			}
		}
		return best ?? Fallback(displayAreaFallback, new PointInt32(rect.X + rect.Width / 2, rect.Y + rect.Height / 2))!;
	}

	static List<DisplayArea> All() => Source.Monitors().Select(m => new DisplayArea(m)).ToList();

	static void CheckFallback(DisplayAreaFallback fallback)
	{
		if (fallback < DisplayAreaFallback.None || fallback > DisplayAreaFallback.Nearest)
			throw new ArgumentOutOfRangeException(nameof(fallback));
	}

	static DisplayArea? Fallback(DisplayAreaFallback fallback, PointInt32? near)
	{
		if (fallback == DisplayAreaFallback.None)
			return null;
		var all = All();
		if (fallback == DisplayAreaFallback.Primary || near == null)
			return all.FirstOrDefault(d => d.IsPrimary);
		var p = near.Value;
		return all.OrderBy(d => DistanceSquared(d._info.Bounds, p)).FirstOrDefault();
	}

	static long DistanceSquared(RectInt32 b, PointInt32 p)
	{
		long dx = p.X < b.X ? b.X - p.X : p.X > b.X + b.Width ? p.X - (b.X + b.Width) : 0;
		long dy = p.Y < b.Y ? b.Y - p.Y : p.Y > b.Y + b.Height ? p.Y - (b.Y + b.Height) : 0;
		return dx * dx + dy * dy;
	}
}
