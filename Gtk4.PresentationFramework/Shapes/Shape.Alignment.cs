using System;
using System.Windows.Media;

namespace System.Windows.Shapes;

// WPF measures a stretched shape to GetStretchedRenderSize(constraint) whatever its alignment, so a Left/Center/...
// aligned Uniform or Fill shape still occupies the whole slot and the stretch matrix places the geometry in it.
// GTK would allocate the (0) natural size to a non-Fill alignment, so the axis is given the slot instead.
public abstract partial class Shape
{
	internal override void OnLayoutAligned(Gtk.Widget widget, HorizontalAlignment ha, VerticalAlignment va)
	{
		if (Stretch == Stretch.None || !UsesStretchMatrix) return;
		if (double.IsNaN(Width)) widget.Halign = Gtk.Align.Fill;
		if (double.IsNaN(Height)) widget.Valign = Gtk.Align.Fill;
	}

	/// <inheritdoc/>
	protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
	{
		base.OnPropertyChanged(e);
		if (_area != null && (e.Property == StretchProperty || e.Property == HorizontalAlignmentProperty
			|| e.Property == VerticalAlignmentProperty))
			ApplyLayoutToWidget(_area);
	}
}
