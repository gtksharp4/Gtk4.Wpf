namespace System.Windows;

public partial class Window
{
	// WPF opens a Manual window whose Width/Height are NaN at the OS default size (Win32 CW_USEDEFAULT), not at
	// its content's size. Win32 picks that size itself, so this layer uses one deterministic stand-in: three
	// quarters of the primary monitor work area per axis, floored, clamped by Min/Max.
	internal static double DefaultExtent(double workArea) => Math.Floor(workArea * 3 / 4);

	// WPF Width/Height (and ActualWidth/ActualHeight) are the outer window size, frame included. On Windows 11 the
	// frame is an invisible 8 px resize border (4 + 4 padded border) left, right and bottom plus a 31 px caption
	// (23 + 8), so the client area is Width - 16 by Height - 39. The GTK window holds the caption (header bar) and
	// the client, so it is the outer size less the borders: Width - 16 by Height - 8.
	internal const int FrameWidth = 16;
	internal const int FrameHeight = 8;
	internal const int CaptionHeight = 31;

	/// <summary>The outer (WPF) size of a window whose GTK widget has the given size.</summary>
	internal static Size ToOuterSize(Size gtkSize) =>
		new Size(gtkSize.Width + FrameWidth, gtkSize.Height + FrameHeight);

	/// <summary>
	/// Sets the GTK default size per axis: the explicit Width/Height, -1 (content natural size) for an axis
	/// <see cref="SizeToContent"/> sizes, and the default extent for a NaN axis. Explicit axes are also pinned
	/// with a size request, because the GTK4 Windows backend ignores a default size alone for them.
	/// </summary>
	void ApplyWindowSize(Gtk.Window gtkWin)
	{
		var stc = SizeToContent;
		bool fitW = stc == SizeToContent.Width || stc == SizeToContent.WidthAndHeight;
		bool fitH = stc == SizeToContent.Height || stc == SizeToContent.WidthAndHeight;
		int w = AxisSize(fitW, Width, MinWidth, MaxWidth, SystemParameters.WorkArea.Width, FrameWidth, out bool pinW);
		int h = AxisSize(fitH, Height, MinHeight, MaxHeight, SystemParameters.WorkArea.Height, FrameHeight,
			out bool pinH);
		if (w <= 0 && h <= 0)
			return;
		gtkWin.SetDefaultSize(w, h);
		if (pinW || pinH)
			gtkWin.SetSizeRequest(pinW ? w : -1, pinH ? h : -1);
	}

	static int AxisSize(bool fit, double size, double min, double max, double workArea, int frame, out bool pinned)
	{
		pinned = false;
		if (fit)
			return -1;
		if (!double.IsNaN(size))
		{
			pinned = true;
			return Math.Max(1, (int)Math.Round(size) - frame);
		}
		return Math.Max(1, (int)Math.Round(Math.Max(min, Math.Min(DefaultExtent(workArea), max))) - frame);
	}
}
