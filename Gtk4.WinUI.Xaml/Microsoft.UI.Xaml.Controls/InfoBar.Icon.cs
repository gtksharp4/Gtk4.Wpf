using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The drawn severity icon and close glyph of the InfoBar (the Segoe Fluent Icons font is not everywhere).</summary>
public partial class InfoBar
{
	InfoBarSeverity? _drawnSeverity;
	Shape? _disc;
	Grid? _closeGlyph;
	Polyline? _closeA;
	Polyline? _closeB;

	void UpdateIcon(string brushName)
	{
		var disc = _disc ??= new Ellipse { Width = 16, Height = 16 };
		disc.Fill = FluentBrush.Get(this, "SystemFillColor" + brushName + "Brush");
		var ink = FluentBrush.Get(this, "SolidBackgroundFillColorBaseBrush");
		if (_drawnSeverity != Severity)
		{
			_drawnSeverity = Severity;
			_icon.Children.Clear();
			_icon.Children.Add(disc);
			foreach (var shape in Glyph(Severity, ink))
				_icon.Children.Add(shape);
		}
		else
		{
			for (int i = 1; i < _icon.Children.Count; i++)
			{
				if (_icon.Children[i] is Shape shape)
				{
					if (shape is Polyline)
						shape.Stroke = ink;
					else
						shape.Fill = ink;
				}
			}
		}
		_icon.Visibility = IsIconVisible ? Visibility.Visible : Visibility.Collapsed;
		UpdateCloseGlyph();
	}

	static Rectangle Bar(double x, double y, double width, double height, Brush ink) => new Rectangle
	{
		Width = width, Height = height, RadiusX = 1, RadiusY = 1, Fill = ink,
		HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		Margin = new Thickness(x, y, 0, 0),
	};

	static Polyline Line(Brush ink, double thickness, params (double X, double Y)[] points)
	{
		var line = new Polyline
		{
			Stroke = ink, StrokeThickness = thickness, HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top, StrokeStartLineCap = PenLineCap.Round,
			StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
		};
		foreach (var (x, y) in points)
			line.Points.Add(new global::Windows.Foundation.Point(x, y));
		return line;
	}

	/// <summary>The glyph of a severity inside the 16 px disc: i, check, exclamation mark or cross.</summary>
	static Shape[] Glyph(InfoBarSeverity severity, Brush ink) => severity switch
	{
		InfoBarSeverity.Success => new Shape[] { Line(ink, 1.5, (4.5, 8.5), (7, 11), (11.5, 5.5)) },
		InfoBarSeverity.Warning => new Shape[] { Bar(7, 4, 2, 5.5, ink), Bar(7, 10.5, 2, 2, ink) },
		InfoBarSeverity.Error => new Shape[]
		{
			Line(ink, 1.5, (5.5, 5.5), (10.5, 10.5)), Line(ink, 1.5, (10.5, 5.5), (5.5, 10.5)),
		},
		_ => new Shape[] { Bar(7, 3.5, 2, 2, ink), Bar(7, 6.5, 2, 6, ink) },
	};

	void UpdateCloseGlyph()
	{
		var ink = FluentBrush.Get(this, "TextFillColorPrimaryBrush");
		if (_closeGlyph == null)
		{
			// The glyph is placed in a box the size of the button: content alignment does not centre it vertically here.
			_closeA = Line(ink, 1, (14, 11), (24, 21));
			_closeB = Line(ink, 1, (24, 11), (14, 21));
			_closeGlyph = new Grid
			{
				Width = 38, Height = 32, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
			};
			_closeGlyph.Children.Add(_closeA);
			_closeGlyph.Children.Add(_closeB);
			_close.Content = _closeGlyph;
		}
		_closeA!.Stroke = ink;
		_closeB!.Stroke = ink;
	}
}
