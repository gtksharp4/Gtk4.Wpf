using System;
using System.Globalization;
using Windows.UI;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Colour conversions of the colour picker: HSV with hue 0-360 and saturation and value 0-100.</summary>
static class ColorMath
{
	/// <summary>The HSV of an RGB colour; the hue is NaN for a grey (it is undefined there).</summary>
	public static (double H, double S, double V) ToHsv(Color color)
	{
		double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0;
		double max = Math.Max(r, Math.Max(g, b));
		double min = Math.Min(r, Math.Min(g, b));
		double delta = max - min;
		double hue = double.NaN;
		if (delta > 0)
		{
			hue = max == r ? ((g - b) / delta) % 6
				: max == g ? ((b - r) / delta) + 2
				: ((r - g) / delta) + 4;
			hue *= 60;
			if (hue < 0)
				hue += 360;
		}
		return (hue, max == 0 ? 0 : delta / max * 100, max * 100);
	}

	public static Color FromHsv(double hue, double saturation, double value, byte alpha)
	{
		hue = ((hue % 360) + 360) % 360;
		double s = Math.Max(0, Math.Min(100, saturation)) / 100;
		double v = Math.Max(0, Math.Min(100, value)) / 100;
		double c = v * s;
		double x = c * (1 - Math.Abs(hue / 60 % 2 - 1));
		double m = v - c;
		double r, g, b;
		if (hue < 60) (r, g, b) = (c, x, 0);
		else if (hue < 120) (r, g, b) = (x, c, 0);
		else if (hue < 180) (r, g, b) = (0, c, x);
		else if (hue < 240) (r, g, b) = (0, x, c);
		else if (hue < 300) (r, g, b) = (x, 0, c);
		else (r, g, b) = (c, 0, x);
		return Color.FromArgb(alpha, To8(r + m), To8(g + m), To8(b + m));
	}

	static byte To8(double channel) => (byte)Math.Round(Math.Max(0, Math.Min(1, channel)) * 255);

	/// <summary>RRGGBB or AARRGGBB, with or without a leading #. Anything else is not a colour.</summary>
	public static bool TryParseHex(string? text, out Color color)
	{
		color = default;
		if (text == null)
			return false;
		text = text.Trim();
		if (text.StartsWith("#", StringComparison.Ordinal))
			text = text.Substring(1);
		if (text.Length != 6 && text.Length != 8)
			return false;
		if (!uint.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value))
			return false;
		byte a = text.Length == 8 ? (byte)(value >> 24) : (byte)255;
		color = Color.FromArgb(a, (byte)(value >> 16), (byte)(value >> 8), (byte)value);
		return true;
	}

	public static string ToHex(Color color, bool withAlpha) =>
		withAlpha ? $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}" : $"#{color.R:X2}{color.G:X2}{color.B:X2}";
}
