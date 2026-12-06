using System;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>The string forms of the visual types: fonts, geometry, points and rectangles (Point and Rect are shared with the layout lane).</summary>
static partial class VisualConverters
{
	public static bool TryParse(Type type, string text, out object? value)
	{
		value = null;
		if (type == typeof(FontFamily)) value = new FontFamily(text.Trim());
		else if (type == typeof(Geometry) || type == typeof(PathGeometry)) value = Geometry.Parse(text);
		else if (type == typeof(PointCollection)) value = ParsePoints(text);
		else if (type == typeof(DoubleCollection)) value = ParseDoubles(text);
		else if (type == typeof(Point)) value = ParsePoint(text);
		else if (type == typeof(Rect)) value = ParseRect(text);
		else if (TryParseMedia(type, text, out value)) { }
		else return false;
		return true;
	}

	static double[] Numbers(string text) =>
		text.Split(new[] { ',', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
			.Select(p => double.Parse(p, NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray();

	static Point ParsePoint(string text)
	{
		var n = Numbers(text);
		if (n.Length != 2) throw new XamlParseException($"Cannot convert '{text}' to Point.");
		return new Point(n[0], n[1]);
	}

	static Rect ParseRect(string text)
	{
		var n = Numbers(text);
		if (n.Length != 4) throw new XamlParseException($"Cannot convert '{text}' to Rect.");
		return new Rect(n[0], n[1], n[2], n[3]);
	}

	static PointCollection ParsePoints(string text)
	{
		var n = Numbers(text);
		if (n.Length % 2 != 0) throw new XamlParseException($"Cannot convert '{text}' to PointCollection.");
		var points = new PointCollection();
		for (int i = 0; i < n.Length; i += 2)
			points.Add(new Point(n[i], n[i + 1]));
		return points;
	}

	static DoubleCollection ParseDoubles(string text)
	{
		var doubles = new DoubleCollection();
		foreach (var d in Numbers(text))
			doubles.Add(d);
		return doubles;
	}
}
