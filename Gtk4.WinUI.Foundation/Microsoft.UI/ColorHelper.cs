using System;
using Windows.UI;

namespace Microsoft.UI;

public static class ColorHelper
{
	public static Color FromArgb(byte a, byte r, byte g, byte b) => Color.FromArgb(a, r, g, b);

	/// <summary>
	/// The name of the colour: the <see cref="Colors"/> property whose value is the colour, or the nearest one by
	/// distance in RGB when there is none; a colour with alpha 0 is "Transparent". The Windows list of names is not
	/// available to this layer, so the names are those of <see cref="Colors"/> in English.
	/// </summary>
	public static string ToDisplayName(Color color)
	{
		if (color.A == 0)
			return "Transparent";
		string? best = null;
		long bestDistance = long.MaxValue;
		foreach (var property in typeof(Colors).GetProperties())
		{
			if (property.PropertyType != typeof(Color) || property.Name == "Transparent")
				continue;
			var candidate = (Color)property.GetValue(null)!;
			long dr = candidate.R - color.R, dg = candidate.G - color.G, db = candidate.B - color.B;
			long distance = dr * dr + dg * dg + db * db;
			if (distance < bestDistance)
			{
				bestDistance = distance;
				best = property.Name;
			}
		}
		return best ?? string.Empty;
	}
}
