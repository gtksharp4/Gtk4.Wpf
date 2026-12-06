using System;
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Writes a 2D affine map as CSS transform functions.</summary>
static class AffineCss
{
	internal static string N(double v) => v.ToString("G9", CultureInfo.InvariantCulture);

	/// <summary>
	/// The CSS function list of the map (a, b, c, d, tx, ty): <c>translate()</c>, <c>rotate()</c> and <c>scale()</c>
	/// where the map is made of those, else the decomposition rotate, scale and rotate (a singular map gives a zero
	/// scale), so <c>matrix()</c> is never written. The Cairo renderer cannot draw a <c>matrix()</c> (it fills
	/// the node with a placeholder colour), while it draws the other functions. Identity gives <c>none</c>.
	/// </summary>
	internal static string Functions(double a, double b, double c, double d, double tx, double ty)
	{
		const double eps = 1e-9;
		a = Math.Round(a, 9); b = Math.Round(b, 9); c = Math.Round(c, 9); d = Math.Round(d, 9);
		tx = Math.Round(tx, 9); ty = Math.Round(ty, 9);
		bool moved = Math.Abs(tx) >= eps || Math.Abs(ty) >= eps;
		string translate = moved ? $"translate({N(tx)}px, {N(ty)}px) " : "";
		if (Math.Abs(b) < eps && Math.Abs(c) < eps)
		{
			if (Math.Abs(a - 1) < eps && Math.Abs(d - 1) < eps)
				return moved ? translate.Trim() : "none";
			return translate + $"scale({N(a)}, {N(d)})";
		}
		double scale = Math.Sqrt(a * a + b * b);
		if (Math.Abs(scale - Math.Sqrt(c * c + d * d)) < 1e-6 && Math.Abs(a * c + b * d) < 1e-6 && a * d - b * c > 0)
			return translate + $"rotate({N(Math.Atan2(b, a) * 180 / Math.PI)}deg) scale({N(scale)})";
		double det = a * d - b * c;
		if (Math.Abs(det) < 1e-9)
			return translate + "scale(0, 0)";
		// M = rotate(phi) * scale(s1, s2) * rotate(theta), a singular value decomposition: GTK's Cairo renderer
		// draws rotate and scale functions, but neither matrix nor skew.
		double q = Math.Sqrt((a + d) * (a + d) + (b - c) * (b - c)) / 2;
		double r = Math.Sqrt((a - d) * (a - d) + (b + c) * (b + c)) / 2;
		double a1 = Math.Atan2((b + c) / 2, (a - d) / 2), a2 = Math.Atan2((b - c) / 2, (a + d) / 2);
		double theta = (a2 - a1) / 2 * 180 / Math.PI, phi = (a2 + a1) / 2 * 180 / Math.PI;
		return translate + $"rotate({N(phi)}deg) scale({N(q + r)}, {N(q - r)}) rotate({N(theta)}deg)";
	}
}
