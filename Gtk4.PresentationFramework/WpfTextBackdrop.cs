using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace System.Windows;

/// <summary>
/// The opaque surface WPF's ClearType text lands on, computed from the WPF tree: the nearest ancestor brush that is
/// opaque and analytically evaluable (solid or gradient with opaque stops), with the semi-transparent brushes between
/// it and the text composed over it. WPF falls back to greyscale text wherever the target is not known to be opaque,
/// so a walk that meets Opacity, an OpacityMask, an Effect or a transparent window, or finds no such brush, has no
/// backdrop.
/// </summary>
sealed class WpfTextBackdrop
{
	readonly struct Layer
	{
		internal readonly Brush Brush;
		// The label's origin in the layer's own box, and the box size (the brush's mapping rectangle).
		internal readonly double X, Y, Width, Height;

		internal Layer(Brush brush, double x, double y, double width, double height)
		{
			Brush = brush;
			X = x;
			Y = y;
			Width = width;
			Height = height;
		}
	}

	static readonly SolidColorBrush _white = new(Colors.White);

	// Outermost (opaque) layer first.
	readonly List<Layer> _layers = new();

	/// <summary>The backdrop colour (0 to 255 per channel) under the label's pixel (x, y).</summary>
	internal (double R, double G, double B) At(int x, int y)
	{
		double r = 0, g = 0, b = 0;
		foreach (var layer in _layers)
		{
			var (lr, lg, lb, la) = Evaluate(layer.Brush, (layer.X + x + 0.5) / layer.Width, (layer.Y + y + 0.5) / layer.Height);
			r = r * (1 - la) + lr * la;
			g = g * (1 - la) + lg * la;
			b = b * (1 - la) + lb * la;
		}
		return (r, g, b);
	}

	/// <summary>The backdrop under the widget <paramref name="label"/>, or null when WPF would draw its text in greyscale.</summary>
	internal static WpfTextBackdrop? Resolve(Gtk.Widget label)
	{
		if (WpfTextRaster.GreyscaleText) return null;
		var backdrop = new WpfTextBackdrop();
		string? gridPart = null;
		var headerState = Gtk.StateFlags.Normal;
		for (Gtk.Widget? w = label; w != null; w = w.Parent)
		{
			if (w.Opacity < 1) return null;
			if (w.HasCssClass(Controls.DataGrid.CellClass))
				gridPart = w.HasCssClass(Controls.DataGrid.SelectedActiveClass) ? Controls.DataGrid.SelectedActiveClass
					: w.HasCssClass(Controls.DataGrid.SelectedClass) ? Controls.DataGrid.SelectedClass
					: Controls.DataGrid.CellClass;
			else if (w.HasCssClass(Controls.DataGrid.HeaderClass))
			{
				gridPart = w.HasCssClass(Controls.DataGrid.SortedHeaderClass)
					? Controls.DataGrid.SortedHeaderClass : Controls.DataGrid.HeaderClass;
				headerState = w.StateFlags;
			}
			var owner = UIElement.OwnerOf(w);
			Brush? brush = null;
			if (owner != null)
			{
				if (owner.Opacity < 1 || owner.OpacityMask != null || owner.Effect != null) return null;
				if (owner is Window { AllowsTransparency: true }) return null;
				if (owner is Controls.DataGrid grid && gridPart != null) brush = grid.TextBackdropBrush(gridPart, headerState);
				else if (owner.HasNonInheritedValue(Controls.Panel.BackgroundProperty))
					brush = owner.GetValue(Controls.Panel.BackgroundProperty) as Brush;
				// The Aero2 TextBox face is white (WindowBrush) unless the app sets a Background.
				else if (owner is Controls.TextBox) brush = _white;
			}
			// The DatePicker's text box is filled white by its root box.
			if (brush == null && w is Controls.DatePickerBox) brush = _white;
			if (brush == null) continue;
			if (!Evaluable(brush)) return null;
			if (!label.TranslateCoordinates(w, 0, 0, out double x, out double y)) return null;
			backdrop._layers.Insert(0, new Layer(brush, x, y, Math.Max(1, w.Width), Math.Max(1, w.Height)));
			if (Opaque(brush)) return backdrop;
		}
		return null;
	}

	static bool Evaluable(Brush brush) => brush switch
	{
		SolidColorBrush => true,
		LinearGradientBrush l => l.MappingMode == BrushMappingMode.RelativeToBoundingBox && l.GradientStops.Count > 0,
		RadialGradientBrush r => r.MappingMode == BrushMappingMode.RelativeToBoundingBox && r.GradientStops.Count > 0
			&& r.GradientOrigin == r.Center && r.RadiusX > 0 && r.RadiusY > 0,
		_ => false,
	};

	static bool Opaque(Brush brush) => brush.Opacity >= 1 && brush switch
	{
		SolidColorBrush s => s.Color.A == 255,
		GradientBrush g => g.GradientStops.All(s => s.Color.A == 255),
		_ => false,
	};

	static (double R, double G, double B, double A) Evaluate(Brush brush, double u, double v)
	{
		switch (brush)
		{
			case SolidColorBrush s:
				return (s.Color.R, s.Color.G, s.Color.B, s.Color.A / 255.0 * brush.Opacity);
			case LinearGradientBrush l:
			{
				double dx = l.EndPoint.X - l.StartPoint.X, dy = l.EndPoint.Y - l.StartPoint.Y;
				double len = dx * dx + dy * dy;
				double t = len == 0 ? 0 : ((u - l.StartPoint.X) * dx + (v - l.StartPoint.Y) * dy) / len;
				return Stops(l, t);
			}
			case RadialGradientBrush r:
			{
				double ex = (u - r.Center.X) / r.RadiusX, ey = (v - r.Center.Y) / r.RadiusY;
				return Stops(r, Math.Sqrt(ex * ex + ey * ey));
			}
		}
		return (0, 0, 0, 0);
	}

	static double Reflect(double t)
	{
		double m = t - 2 * Math.Floor(t / 2);
		return m <= 1 ? m : 2 - m;
	}

	static (double R, double G, double B, double A) Stops(GradientBrush brush, double t)
	{
		t = brush.SpreadMethod switch
		{
			GradientSpreadMethod.Repeat => t - Math.Floor(t),
			GradientSpreadMethod.Reflect => Reflect(t),
			_ => t,
		};
		var stops = brush.GradientStops.OrderBy(s => s.Offset).ToList();
		var first = stops[0];
		if (t <= first.Offset) return Pack(first.Color, first.Color, 0, brush.Opacity);
		for (int i = 1; i < stops.Count; i++)
		{
			var a = stops[i - 1];
			var b = stops[i];
			if (t < b.Offset)
			{
				double f = (t - a.Offset) / (b.Offset - a.Offset);
				return Pack(a.Color, b.Color, f, brush.Opacity);
			}
		}
		var last = stops[stops.Count - 1];
		return Pack(last.Color, last.Color, 0, brush.Opacity);
	}

	static (double R, double G, double B, double A) Pack(Color a, Color b, double f, double opacity) => (
		a.R + (b.R - a.R) * f, a.G + (b.G - a.G) * f, a.B + (b.B - a.B) * f,
		(a.A + (b.A - a.A) * f) / 255.0 * opacity);
}
