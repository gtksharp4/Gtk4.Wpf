using System;
using System.Globalization;

namespace Windows.UI;

/// <summary>An ARGB colour.</summary>
public struct Color : IEquatable<Color>
{
	public byte A { get; set; }

	public byte R { get; set; }

	public byte G { get; set; }

	public byte B { get; set; }

	public static Color FromArgb(byte a, byte r, byte g, byte b) => new Color { A = a, R = r, G = g, B = b };

	public bool Equals(Color other) => A == other.A && R == other.R && G == other.G && B == other.B;

	public override bool Equals(object? obj) => obj is Color other && Equals(other);

	public override int GetHashCode() => (A << 24) | (R << 16) | (G << 8) | B;

	public static bool operator ==(Color left, Color right) => left.Equals(right);

	public static bool operator !=(Color left, Color right) => !left.Equals(right);

	public override string ToString() =>
		"#" + A.ToString("X2", CultureInfo.InvariantCulture) + R.ToString("X2", CultureInfo.InvariantCulture)
		+ G.ToString("X2", CultureInfo.InvariantCulture) + B.ToString("X2", CultureInfo.InvariantCulture);
}
