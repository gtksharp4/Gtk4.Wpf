using System;

namespace Windows.Foundation;

/// <summary>An x and y coordinate pair.</summary>
public struct Point : IEquatable<Point>
{
	public Point(float x, float y)
	{
		X = x;
		Y = y;
	}

	public Point(double x, double y)
	{
		X = x;
		Y = y;
	}

	public double X { get; set; }

	public double Y { get; set; }

	public bool Equals(Point other) => X.Equals(other.X) && Y.Equals(other.Y);

	public override bool Equals(object? obj) => obj is Point other && Equals(other);

	public override int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode();

	public static bool operator ==(Point left, Point right) => left.Equals(right);

	public static bool operator !=(Point left, Point right) => !left.Equals(right);

	public override string ToString() => X + "," + Y;
}
