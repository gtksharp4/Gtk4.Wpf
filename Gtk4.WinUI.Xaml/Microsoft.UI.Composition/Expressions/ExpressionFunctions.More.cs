using System;
using System.Collections.Generic;
using System.Numerics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

static partial class ExpressionFunctions
{
	/// <summary>
	/// The constructors (<c>Matrix3x2</c>, <c>Matrix4x4</c>, <c>Quaternion</c>), <c>Scale</c>, <c>Slerp</c>,
	/// <c>Matrix3x2.CreateSkew</c> and the colour functions <c>ColorHsl</c>, <c>ColorLerpRGB</c>, <c>ColorLerpHSL</c>.
	/// </summary>
	static void AddMore(Dictionary<string, Function> t)
	{
		Add(t, "Scale", 2, 2, a => a[1] is float && !(a[0] is Color) ? ExpressionOperators.Multiply(a[0], a[1])
			: throw new InvalidOperationException("Scale needs a vector or matrix and a scalar."));
		Add(t, "Slerp", 3, 3, a => a[0] is Quaternion x && a[1] is Quaternion y
			? Quaternion.Slerp(x, y, F(a, 2, "Slerp")) : throw new InvalidOperationException("Slerp needs two quaternions."));
		Add(t, "Quaternion", 4, 4, a => new Quaternion(F(a, 0, "Quaternion"), F(a, 1, "Quaternion"),
			F(a, 2, "Quaternion"), F(a, 3, "Quaternion")));
		Add(t, "Matrix3x2", 6, 6, a => new Matrix3x2(F(a, 0, "Matrix3x2"), F(a, 1, "Matrix3x2"), F(a, 2, "Matrix3x2"),
			F(a, 3, "Matrix3x2"), F(a, 4, "Matrix3x2"), F(a, 5, "Matrix3x2")));
		Add(t, "Matrix4x4", 1, 16, a =>
		{
			if (a.Length == 1)
				return a[0] is Matrix3x2 m ? new Matrix4x4(m)
					: throw new InvalidOperationException("Matrix4x4 with one argument needs a Matrix3x2.");
			if (a.Length != 16)
				throw new ArgumentException("The function 'Matrix4x4' does not take " + a.Length + " arguments.");
			var v = new float[16];
			for (int i = 0; i < 16; i++)
				v[i] = F(a, i, "Matrix4x4");
			return new Matrix4x4(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9], v[10], v[11], v[12], v[13],
				v[14], v[15]);
		});
		Add(t, "Matrix3x2.CreateSkew", 2, 3, a => a.Length == 2
			? Matrix3x2.CreateSkew(F(a, 0, "CreateSkew"), F(a, 1, "CreateSkew"))
			: Matrix3x2.CreateSkew(F(a, 0, "CreateSkew"), F(a, 1, "CreateSkew"), V2(a, 2, "CreateSkew")));

		Add(t, "ColorHsl", 3, 3, a => FromHsl(255, F(a, 0, "ColorHsl"), F(a, 1, "ColorHsl"), F(a, 2, "ColorHsl")));
		Add(t, "ColorLerpRGB", 3, 3, a => a[0] is Color && a[1] is Color
			? VectorMath.Lerp(a[0], a[1], F(a, 2, "ColorLerpRGB"))
			: throw new InvalidOperationException("ColorLerpRGB needs two colours."));
		Add(t, "ColorLerpHSL", 3, 3, a => a[0] is Color x && a[1] is Color y
			? LerpHsl(x, y, F(a, 2, "ColorLerpHSL"))
			: throw new InvalidOperationException("ColorLerpHSL needs two colours."));
	}

	static void ToHsl(Color c, out float h, out float s, out float l)
	{
		float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
		float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
		l = (max + min) / 2f;
		float d = max - min;
		if (d < 1e-6f)
		{
			h = 0;
			s = 0;
			return;
		}
		s = l > 0.5f ? d / (2f - max - min) : d / (max + min);
		h = max == r ? (g - b) / d + (g < b ? 6f : 0f) : max == g ? (b - r) / d + 2f : (r - g) / d + 4f;
		h *= 60f;
	}

	static Color FromHsl(byte alpha, float h, float s, float l)
	{
		h = (h % 360f + 360f) % 360f / 360f;
		s = Math.Max(0f, Math.Min(1f, s));
		l = Math.Max(0f, Math.Min(1f, l));
		float q = l < 0.5f ? l * (1f + s) : l + s - l * s, p = 2f * l - q;
		float Hue(float tt)
		{
			if (tt < 0) tt += 1f;
			if (tt > 1) tt -= 1f;
			return tt < 1f / 6f ? p + (q - p) * 6f * tt : tt < 0.5f ? q : tt < 2f / 3f ? p + (q - p) * (2f / 3f - tt) * 6f : p;
		}
		return Color.FromArgb(alpha, Byte(Hue(h + 1f / 3f) * 255f), Byte(Hue(h) * 255f), Byte(Hue(h - 1f / 3f) * 255f));
	}

	// The hue takes the shorter way round the circle.
	static Color LerpHsl(Color x, Color y, float t)
	{
		ToHsl(x, out var h1, out var s1, out var l1);
		ToHsl(y, out var h2, out var s2, out var l2);
		float dh = h2 - h1;
		if (dh > 180f) dh -= 360f;
		if (dh < -180f) dh += 360f;
		byte alpha = (byte)Math.Round(x.A + (y.A - x.A) * t);
		return FromHsl(alpha, h1 + dh * t, s1 + (s2 - s1) * t, l1 + (l2 - l1) * t);
	}
}
