using System;
using System.Globalization;
using System.Linq;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Media;

/// <summary>An affine 2D transform: the row-vector convention of WPF and WinUI (x' = x*M11 + y*M21 + OffsetX).</summary>
public struct Matrix : IFormattable
{
	public Matrix(double m11, double m12, double m21, double m22, double offsetX, double offsetY)
	{
		M11 = m11;
		M12 = m12;
		M21 = m21;
		M22 = m22;
		OffsetX = offsetX;
		OffsetY = offsetY;
	}

	public double M11 { get; set; }

	public double M12 { get; set; }

	public double M21 { get; set; }

	public double M22 { get; set; }

	public double OffsetX { get; set; }

	public double OffsetY { get; set; }

	public static Matrix Identity { get; } = new Matrix(1, 0, 0, 1, 0, 0);

	public bool IsIdentity => M11 == 1 && M12 == 0 && M21 == 0 && M22 == 1 && OffsetX == 0 && OffsetY == 0;

	public Point Transform(Point point) => new Point(
		point.X * M11 + point.Y * M21 + OffsetX,
		point.X * M12 + point.Y * M22 + OffsetY);

	public override string ToString() => ToString(null);

	public string ToString(IFormatProvider? provider)
	{
		if (IsIdentity)
			return "Identity";
		var culture = provider as CultureInfo ?? CultureInfo.InvariantCulture;
		string separator = culture.NumberFormat.NumberDecimalSeparator == "," ? ";" : ",";
		return string.Join(separator, new[] { M11, M12, M21, M22, OffsetX, OffsetY }
			.Select(v => v.ToString(culture)));
	}

	string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString(formatProvider);

	public override int GetHashCode() =>
		M11.GetHashCode() ^ M12.GetHashCode() ^ M21.GetHashCode() ^ M22.GetHashCode()
			^ OffsetX.GetHashCode() ^ OffsetY.GetHashCode();

	public override bool Equals(object? o) => o is Matrix other && Equals(other);

	public bool Equals(Matrix value) =>
		M11 == value.M11 && M12 == value.M12 && M21 == value.M21 && M22 == value.M22
			&& OffsetX == value.OffsetX && OffsetY == value.OffsetY;

	public static bool operator ==(Matrix left, Matrix right) => left.Equals(right);

	public static bool operator !=(Matrix left, Matrix right) => !left.Equals(right);

	/// <summary>The product <c>a</c> then <c>b</c> (row vectors: a is applied first).</summary>
	internal static Matrix Multiply(Matrix a, Matrix b) => new Matrix(
		a.M11 * b.M11 + a.M12 * b.M21,
		a.M11 * b.M12 + a.M12 * b.M22,
		a.M21 * b.M11 + a.M22 * b.M21,
		a.M21 * b.M12 + a.M22 * b.M22,
		a.OffsetX * b.M11 + a.OffsetY * b.M21 + b.OffsetX,
		a.OffsetX * b.M12 + a.OffsetY * b.M22 + b.OffsetY);

	internal double Determinant => M11 * M22 - M12 * M21;

	internal bool HasInverse => Math.Abs(Determinant) > 1e-12 && !double.IsNaN(Determinant);

	internal Matrix Invert()
	{
		double d = Determinant;
		return new Matrix(
			M22 / d, -M12 / d, -M21 / d, M11 / d,
			(M21 * OffsetY - M22 * OffsetX) / d,
			(M12 * OffsetX - M11 * OffsetY) / d);
	}

	internal static Matrix Translation(double x, double y) => new Matrix(1, 0, 0, 1, x, y);

	internal static Matrix Scaling(double sx, double sy, double cx, double cy) =>
		new Matrix(sx, 0, 0, sy, cx - sx * cx, cy - sy * cy);

	internal static Matrix Rotation(double degrees, double cx, double cy)
	{
		double r = degrees * Math.PI / 180.0;
		double sin = Math.Sin(r), cos = Math.Cos(r);
		return new Matrix(cos, sin, -sin, cos,
			cx * (1 - cos) + cy * sin, cy * (1 - cos) - cx * sin);
	}

	internal static Matrix Skewing(double angleX, double angleY, double cx, double cy)
	{
		double tx = Math.Tan(angleX * Math.PI / 180.0), ty = Math.Tan(angleY * Math.PI / 180.0);
		return new Matrix(1, ty, tx, 1, -cy * tx, -cx * ty);
	}
}
