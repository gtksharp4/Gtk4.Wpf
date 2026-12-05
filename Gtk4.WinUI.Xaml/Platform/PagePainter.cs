using System;
using System.Windows.Media;
using Wpf = System.Windows;

namespace Gtk4.WinUI.Platform;

/// <summary>Rasterises a WinUI element (a print page) through the engine's visual brush hosting.</summary>
static class PagePainter
{
	/// <summary>
	/// The element drawn into a surface of its render size, or null when it never became drawable. The hosted source maps
	/// after a few main-loop turns, so the loop is pumped until the first frame arrives (at most about two seconds).
	/// </summary>
	public static Cairo.ImageSurface? Capture(Wpf.UIElement page)
	{
		var brush = new VisualBrush(page);
		try
		{
			var deadline = DateTime.UtcNow.AddSeconds(2);
			while (true)
			{
				var surface = brush.CaptureSurface();
				if (surface != null || DateTime.UtcNow > deadline)
					return surface;
				var until = DateTime.UtcNow.AddMilliseconds(30);
				while (DateTime.UtcNow < until)
					GLib.MainContext.Iteration(false);
			}
		}
		finally
		{
			brush.Visual = null;
		}
	}
}
