using System;

namespace System.Windows;

public abstract partial class FrameworkElement
{
	// GTK adds a widget's own margins to its request and takes them off its slot before applying alignment and the
	// size request inside, which is WPF's Margin contract. So outside Grid (which applies margins itself, including
	// negative ones) and Canvas (which offsets the position instead) Margin is pushed onto the widget's GTK margins.
	internal bool MapsMarginToGtk
		=> LogicalParent != null && InlineContainer == null && this is not Window && this is not Documents.Adorner
			&& LogicalParent is not Controls.Grid && LogicalParent is not Controls.Canvas;

	/// <summary>The part of <see cref="Margin"/> carried by the widget's GTK margins (whole pixels, never negative).</summary>
	internal Thickness GtkMargin
	{
		get
		{
			if (!MapsMarginToGtk) return default;
			var m = Margin;
			return new Thickness(Whole(m.Left), Whole(m.Top), Whole(m.Right), Whole(m.Bottom));
		}
	}

	static double Whole(double v)
		=> double.IsNaN(v) || double.IsInfinity(v) ? 0 : Math.Min(short.MaxValue, Math.Max(0, Math.Round(v)));

	internal void ApplyMarginToWidget()
	{
		if (!HasBackingWidget) return;
		// An adorner or an inline child is placed by its owner through the start/top margins; only clear the far side.
		if (this is Documents.Adorner || InlineContainer != null)
		{
			var w = Widget;
			if (w.MarginEnd != 0 || w.MarginBottom != 0)
			{
				w.MarginEnd = 0;
				w.MarginBottom = 0;
				w.QueueResize();
			}
			return;
		}
		ApplyGtkMargin(Widget, GtkMargin);
		ApplyNegativeMarginCss(Widget);
	}

	/// <summary>Writes <paramref name="margin"/> onto <paramref name="widget"/>'s GTK margins.</summary>
	internal virtual void ApplyGtkMargin(Gtk.Widget widget, Thickness margin)
	{
		int s = (int)margin.Left, t = (int)margin.Top, e = (int)margin.Right, b = (int)margin.Bottom;
		bool changed = false;
		if (widget.MarginStart != s) { widget.MarginStart = s; changed = true; }
		if (widget.MarginTop != t) { widget.MarginTop = t; changed = true; }
		if (widget.MarginEnd != e) { widget.MarginEnd = e; changed = true; }
		if (widget.MarginBottom != b) { widget.MarginBottom = b; changed = true; }
		if (changed) widget.QueueResize();
	}

	internal override void OnLogicalParentChangedMargin() => ApplyMarginToWidget();

	// A Margin change after show: re-apply the GTK margins, or re-place a Canvas child.
	void SyncMarginToWidget()
	{
		if (!HasBackingWidget) return;
		if (LogicalParent is Controls.Canvas canvas) canvas.PlaceChildAgain(this);
		else ApplyMarginToWidget();
		InvalidateMeasure();
	}
}
