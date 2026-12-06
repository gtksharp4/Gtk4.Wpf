using System;
using System.Globalization;

namespace Microsoft.UI.Xaml.Media.Media3D;

/// <summary>
/// A 4x4 matrix for 3D transforms, in the row-vector convention of WinUI: a point (x, y, z, 1) is multiplied from the
/// left, the translation is in <see cref="OffsetX"/>, <see cref="OffsetY"/> and <see cref="OffsetZ"/>, and M14, M24, M34
/// and M44 make the perspective divide. A default value is the zero matrix; <see cref="Identity"/> is the identity.
/// </summary>
public struct Matrix3D : IFormattable
{
	public Matrix3D(double m11, double m12, double m13, double m14, double m21, double m22, double m23, double m24,
		double m31, double m32, double m33, double m34, double offsetX, double offsetY, double offsetZ, double m44)
	{
		M11 = m11; M12 = m12; M13 = m13; M14 = m14;
		M21 = m21; M22 = m22; M23 = m23; M24 = m24;
		M31 = m31; M32 = m32; M33 = m33; M34 = m34;
		OffsetX = offsetX; OffsetY = offsetY; OffsetZ = offsetZ; M44 = m44;
	}

	public double M11 { get; set; }

	public double M12 { get; set; }

	public double M13 { get; set; }

	public double M14 { get; set; }

	public double M21 { get; set; }

	public double M22 { get; set; }

	public double M23 { get; set; }

	public double M24 { get; set; }

	public double M31 { get; set; }

	public double M32 { get; set; }

	public double M33 { get; set; }

	public double M34 { get; set; }

	public double OffsetX { get; set; }

	public double OffsetY { get; set; }

	public double OffsetZ { get; set; }

	public double M44 { get; set; }

	public static Matrix3D Identity => new Matrix3D(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);

	public bool IsIdentity => this == Identity;

	public bool HasInverse => Math.Abs(Determinant()) > 1e-12;

	double[] ToArray() => new[]
	{
		M11, M12, M13, M14, M21, M22, M23, M24, M31, M32, M33, M34, OffsetX, OffsetY, OffsetZ, M44,
	};

	static Matrix3D FromArray(double[] m) => new Matrix3D(
		m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]);

	double Determinant()
	{
		var m = ToArray();
		double det = 0;
		for (int c = 0; c < 4; c++)
			det += (c % 2 == 0 ? 1 : -1) * m[c] * Minor(m, 0, c);
		return det;
	}

	static double Minor(double[] m, int row, int col)
	{
		var s = new double[9];
		int k = 0;
		for (int r = 0; r < 4; r++)
		{
			if (r == row) continue;
			for (int c = 0; c < 4; c++)
				if (c != col) s[k++] = m[r * 4 + c];
		}
		return s[0] * (s[4] * s[8] - s[5] * s[7]) - s[1] * (s[3] * s[8] - s[5] * s[6]) + s[2] * (s[3] * s[7] - s[4] * s[6]);
	}

	/// <summary>Inverts this matrix in place.</summary>
	/// <exception cref="InvalidOperationException">The matrix has no inverse.</exception>
	public void Invert()
	{
		double det = Determinant();
		if (Math.Abs(det) <= 1e-12)
			throw new InvalidOperationException("The matrix is not invertible.");
		var m = ToArray();
		var result = new double[16];
		for (int r = 0; r < 4; r++)
			for (int c = 0; c < 4; c++)
				result[c * 4 + r] = ((r + c) % 2 == 0 ? 1 : -1) * Minor(m, r, c) / det;
		this = FromArray(result);
	}

	public static Matrix3D operator *(Matrix3D matrix1, Matrix3D matrix2)
	{
		var a = matrix1.ToArray();
		var b = matrix2.ToArray();
		var result = new double[16];
		for (int r = 0; r < 4; r++)
			for (int c = 0; c < 4; c++)
				for (int k = 0; k < 4; k++)
					result[r * 4 + c] += a[r * 4 + k] * b[k * 4 + c];
		return FromArray(result);
	}

	public static bool operator ==(Matrix3D matrix1, Matrix3D matrix2) => matrix1.Equals(matrix2);

	public static bool operator !=(Matrix3D matrix1, Matrix3D matrix2) => !matrix1.Equals(matrix2);

	public bool Equals(Matrix3D value) => ToArray().AsSpan().SequenceEqual(value.ToArray());

	public override bool Equals(object? o) => o is Matrix3D other && Equals(other);

	public override int GetHashCode()
	{
		var hash = new HashCode();
		foreach (double v in ToArray())
			hash.Add(v);
		return hash.ToHashCode();
	}

	public override string ToString() => ToString(null);

	public string ToString(IFormatProvider? provider) =>
		string.Join(",", Array.ConvertAll(ToArray(), v => v.ToString(provider ?? CultureInfo.CurrentCulture)));

	string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString(formatProvider);
}
