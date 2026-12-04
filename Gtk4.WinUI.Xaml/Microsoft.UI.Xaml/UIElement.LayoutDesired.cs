using System;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	// The size a managed layout (RelativePanel, ItemsRepeater) sees after Measure: GTK widgets report their own
	// natural size, which the managed measure of a leaf control does not know.
	Size? _layoutDesired;

	void UpdateLayoutDesired(Size availableSize) =>
		_layoutDesired = LayoutScope.Active ? ComputeLayoutDesired(availableSize) : null;

	Size? ComputeLayoutDesired(Size available)
	{
		var peer = Peer;
		if (peer.Visibility == Wpf.Visibility.Collapsed)
			return null;
		var managed = peer.DesiredSize;
		var margin = peer.Margin;
		var gtk = peer.GtkMargin;
		// The widget's natural size already holds the GTK margins; only the rest of the Margin is added.
		double extraW = margin.Left + margin.Right - gtk.Left - gtk.Right;
		double extraH = margin.Top + margin.Bottom - gtk.Top - gtk.Bottom;
		var widget = peer.Widget;
		double width = managed.Width;
		if (double.IsNaN(peer.Width))
		{
			widget.Measure(Gtk.Orientation.Horizontal, -1, out _, out int natural, out _, out _);
			double wanted = natural + extraW;
			if (!double.IsPositiveInfinity(available.Width))
				wanted = Math.Min(wanted, Math.Max(available.Width, managed.Width));
			width = Math.Max(width, wanted);
		}
		double height = managed.Height;
		if (double.IsNaN(peer.Height))
		{
			widget.Measure(Gtk.Orientation.Vertical, (int)Math.Max(0, Math.Round(width)), out _,
				out int natural, out _, out _);
			double wanted = natural + extraH;
			if (!double.IsPositiveInfinity(available.Height))
				wanted = Math.Min(wanted, Math.Max(available.Height, managed.Height));
			height = Math.Max(height, wanted);
		}
		return new Size(width, height);
	}
}
