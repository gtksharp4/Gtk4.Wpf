using System;
using System.Numerics;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>Component access and interpolation of the value kinds an animation can drive.</summary>
static class VectorMath
{
	public static object? GetComponent(object? value, int component)
	{
		switch (value)
		{
			case Vector2 v2: return component switch { 0 => v2.X, 1 => v2.Y, _ => throw Bad(component) };
			case Vector3 v3: return component switch { 0 => v3.X, 1 => v3.Y, 2 => v3.Z, _ => throw Bad(component) };
			case Vector4 v4: return component switch { 0 => v4.X, 1 => v4.Y, 2 => v4.Z, 3 => v4.W, _ => throw Bad(component) };
			default: throw new ArgumentException("The property has no components.");
		}
	}

	public static object WithComponent(object? value, int component, float x)
	{
		switch (value)
		{
			case Vector2 v2: return component == 0 ? new Vector2(x, v2.Y) : component == 1 ? new Vector2(v2.X, x) : throw Bad(component);
			case Vector3 v3:
				return component == 0 ? new Vector3(x, v3.Y, v3.Z) : component == 1 ? new Vector3(v3.X, x, v3.Z)
					: component == 2 ? new Vector3(v3.X, v3.Y, x) : throw Bad(component);
			case Vector4 v4:
				return component == 0 ? new Vector4(x, v4.Y, v4.Z, v4.W) : component == 1 ? new Vector4(v4.X, x, v4.Z, v4.W)
					: component == 2 ? new Vector4(v4.X, v4.Y, x, v4.W) : component == 3 ? new Vector4(v4.X, v4.Y, v4.Z, x)
					: throw Bad(component);
			default: throw new ArgumentException("The property has no components.");
		}
	}

	static ArgumentException Bad(int component) => new ArgumentException("The component " + component + " does not exist.");

	/// <summary>Interpolates two values of the same kind; <paramref name="space"/> only matters for colours.</summary>
	public static object Lerp(object from, object to, float t, CompositionColorSpace space = CompositionColorSpace.Auto)
	{
		switch (from)
		{
			case float a when to is float b: return a + (b - a) * t;
			case Vector2 a when to is Vector2 b: return Vector2.Lerp(a, b, t);
			case Vector3 a when to is Vector3 b: return Vector3.Lerp(a, b, t);
			case Vector4 a when to is Vector4 b: return Vector4.Lerp(a, b, t);
			case Quaternion a when to is Quaternion b: return Quaternion.Slerp(a, b, t);
			case Color a when to is Color b: return LerpColor(a, b, t, space);
			case CompositionPath a when to is CompositionPath b: return PathMorph.Lerp(a, b, t);
			case bool a: return t < 1f ? a : to;
			default: return t < 1f ? from : to;
		}
	}

	/// <summary>
	/// Colours blend per channel in sRGB (Auto and Rgb), or in linear light for the Linear spaces. The Hsl spaces
	/// fall back to the sRGB blend: they give the same end points and a different path between them.
	/// </summary>
	static Color LerpColor(Color a, Color b, float t, CompositionColorSpace space)
	{
		bool linear = space == CompositionColorSpace.RgbLinear || space == CompositionColorSpace.HslLinear;
		return Color.FromArgb(
			(byte)Math.Round(a.A + (b.A - a.A) * t),
			Channel(a.R, b.R, t, linear), Channel(a.G, b.G, t, linear), Channel(a.B, b.B, t, linear));
	}

	static byte Channel(byte from, byte to, float t, bool linear)
	{
		if (!linear)
			return (byte)Math.Round(from + (to - from) * t);
		double x = Math.Pow(from / 255.0, 2.2), y = Math.Pow(to / 255.0, 2.2);
		return (byte)Math.Round(Math.Pow(x + (y - x) * t, 1 / 2.2) * 255.0);
	}
}
