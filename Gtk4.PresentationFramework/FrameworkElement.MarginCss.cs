using System;
using System.Threading;

namespace System.Windows;

public abstract partial class FrameworkElement
{
	// GtkWidget margins cannot be negative, but a GTK 4 CSS margin can, in every parent. The negative part of Margin
	// therefore goes on a per-widget CSS provider (WPF: desired = max(0, desired + margin), arranged at offset
	// margin.Left, so the child overflows its slot); the positive part stays on the GtkWidget margins.
	// A child without an explicit size whose negative margin exceeds its content is not clamped (GTK then warns).
	const uint _marginCssPriority = 601;
	static int _marginNameCounter;
	Gtk.CssProvider? _marginCssProvider;
	string _marginCss = "";

	/// <summary>The negative part of <see cref="Margin"/> (whole pixels, never positive).</summary>
	internal Thickness NegativeGtkMargin
	{
		get
		{
			if (!MapsMarginToGtk) return default;
			var m = Margin;
			return new Thickness(Negative(m.Left), Negative(m.Top), Negative(m.Right), Negative(m.Bottom));
		}
	}

	static (double First, double Second) Clamp(double first, double second, int size)
	{
		first = Math.Max(first, -size);
		return (first, Math.Max(second, -size - first));
	}

	static double Negative(double v)
		=> double.IsNaN(v) || double.IsInfinity(v) ? 0 : Math.Max(-short.MaxValue, Math.Min(0, Math.Round(v)));

	void ApplyNegativeMarginCss(Gtk.Widget widget)
	{
		if (!HasBackingWidget) return;
		var n = NegativeGtkMargin;
		if (FlowDirection == FlowDirection.RightToLeft) n = new Thickness(n.Right, n.Top, n.Left, n.Bottom);
		int w = -1, h = -1;
		if (_sizeRequested)
		{
			w = SizeRequest(Width, MinWidth, MaxWidth);
			h = SizeRequest(Height, MinHeight, MaxHeight);
			// WPF: desired = max(0, size + margin); a negative sum beyond the size would make GTK report a
			// negative minimum size, so the Right/Bottom part gives way first.
			if (w >= 0)
			{
				var (l, r) = Clamp(n.Left, n.Right, w);
				n = new Thickness(l, n.Top, r, n.Bottom);
			}
			if (h >= 0)
			{
				var (t, b) = Clamp(n.Top, n.Bottom, h);
				n = new Thickness(n.Left, t, n.Right, b);
			}
		}
		string css = "";
		if (n.Left != 0 || n.Top != 0 || n.Right != 0 || n.Bottom != 0)
		{
			static string Side(string name, double v) => v == 0 ? "" : $"margin-{name}:{(int)v}px;";
			if (ElementCssStyle.IsUnnamed(widget.Name))
				widget.Name = $"mg-{Interlocked.Increment(ref _marginNameCounter):x8}";
			css = $"#{widget.Name}{{{Side("left", n.Left)}{Side("top", n.Top)}"
				+ $"{Side("right", n.Right)}{Side("bottom", n.Bottom)}}}";
		}
		bool changed = css != _marginCss;
		if (changed)
		{
			if (_marginCssProvider == null)
			{
				if (css.Length == 0) return;
				_marginCssProvider = new Gtk.CssProvider();
				widget.StyleContext.AddProvider(_marginCssProvider, _marginCssPriority);
			}
			_marginCssProvider.LoadFromData(css);
			_marginCss = css;
		}
		// GTK applies the size request to the CSS margin box, so a negative margin would be absorbed by an
		// explicit size; WPF takes it off the slot instead.
		if (_sizeRequested && (changed || css.Length > 0))
		{
			if (w >= 0) w = Math.Max(0, w + (int)(n.Left + n.Right));
			if (h >= 0) h = Math.Max(0, h + (int)(n.Top + n.Bottom));
			widget.SetSizeRequest(w, h);
		}
		if (changed) widget.QueueResize();
	}
}
