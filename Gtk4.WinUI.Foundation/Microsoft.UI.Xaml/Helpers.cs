using Windows.Foundation;

namespace Microsoft.UI.Xaml;

/// <summary>Constructs a <see cref="Point"/> where the language has no constructor syntax for it (the WinRT projection).</summary>
public sealed class PointHelper
{
	PointHelper()
	{
	}

	public static Point FromCoordinates(float x, float y) => new Point(x, y);
}

/// <summary>Rectangle operations the WinRT <see cref="Rect"/> struct has as static helpers.</summary>
public sealed class RectHelper
{
	RectHelper()
	{
	}

	public static Rect Empty => Rect.Empty;

	public static Rect FromCoordinatesAndDimensions(float x, float y, float width, float height) =>
		new Rect(x, y, width, height);

	public static Rect FromPoints(Point point1, Point point2) => new Rect(point1, point2);

	public static Rect FromLocationAndSize(Point location, Size size) => new Rect(location, size);

	public static bool GetIsEmpty(Rect target) => target.IsEmpty;

	public static bool Equals(Rect target, Rect value) => target.Equals(value);

	public static float GetBottom(Rect target) => (float)target.Bottom;

	public static float GetLeft(Rect target) => (float)target.Left;

	public static float GetRight(Rect target) => (float)target.Right;

	public static float GetTop(Rect target) => (float)target.Top;

	public static bool Contains(Rect target, Point point) => target.Contains(point);

	public static Rect Intersect(Rect target, Rect rect)
	{
		target.Intersect(rect);
		return target;
	}

	public static Rect Union(Rect target, Point point)
	{
		target.Union(point);
		return target;
	}

	public static Rect Union(Rect target, Rect rect)
	{
		target.Union(rect);
		return target;
	}
}

/// <summary>Constructs and tests a <see cref="Size"/> (the WinRT projection).</summary>
public sealed class SizeHelper
{
	SizeHelper()
	{
	}

	public static Size Empty => Size.Empty;

	public static Size FromDimensions(float width, float height) => new Size(width, height);

	public static bool GetIsEmpty(Size target) => target.IsEmpty;

	public static bool Equals(Size target, Size value) => target.Equals(value);
}
