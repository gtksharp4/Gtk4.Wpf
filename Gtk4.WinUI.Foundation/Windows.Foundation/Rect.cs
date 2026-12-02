using System;

namespace Windows.Foundation;

/// <summary>A rectangle; <see cref="Empty"/> has positive infinite location and negative infinite size.</summary>
public struct Rect : IEquatable<Rect>
{
	double _x;
	double _y;
	double _width;
	double _height;

	public Rect(float x, float y, float width, float height) : this((double)x, (double)y, (double)width, (double)height)
	{
	}

	public Rect(double x, double y, double width, double height)
	{
		if (width < 0 || height < 0)
			throw new ArgumentException("Width and Height must be non-negative.");
		_x = x;
		_y = y;
		_width = width;
		_height = height;
	}

	public Rect(Point point1, Point point2)
	{
		_x = Math.Min(point1.X, point2.X);
		_y = Math.Min(point1.Y, point2.Y);
		_width = Math.Max(Math.Max(point1.X, point2.X) - _x, 0);
		_height = Math.Max(Math.Max(point1.Y, point2.Y) - _y, 0);
	}

	public Rect(Point location, Size size)
	{
		if (size.IsEmpty)
		{
			this = Empty;
			return;
		}
		_x = location.X;
		_y = location.Y;
		_width = size.Width;
		_height = size.Height;
	}

	public double X
	{
		get => _x;
		set => _x = value;
	}

	public double Y
	{
		get => _y;
		set => _y = value;
	}

	public double Width
	{
		get => _width;
		set
		{
			if (IsEmpty) throw new InvalidOperationException("Cannot modify this property on the Empty Rect.");
			if (value < 0) throw new ArgumentException("Width must be non-negative.");
			_width = value;
		}
	}

	public double Height
	{
		get => _height;
		set
		{
			if (IsEmpty) throw new InvalidOperationException("Cannot modify this property on the Empty Rect.");
			if (value < 0) throw new ArgumentException("Height must be non-negative.");
			_height = value;
		}
	}

	public double Left => _x;

	public double Top => _y;

	public double Right => IsEmpty ? double.NegativeInfinity : _x + _width;

	public double Bottom => IsEmpty ? double.NegativeInfinity : _y + _height;

	public static Rect Empty { get; } = new Rect
	{
		_x = double.PositiveInfinity,
		_y = double.PositiveInfinity,
		_width = double.NegativeInfinity,
		_height = double.NegativeInfinity,
	};

	public bool IsEmpty => _width < 0;

	public bool Contains(Point point) =>
		!IsEmpty && point.X >= _x && point.X - _width <= _x && point.Y >= _y && point.Y - _height <= _y;

	public void Intersect(Rect rect)
	{
		if (IsEmpty || rect.IsEmpty || rect.Left > Right || rect.Right < Left || rect.Top > Bottom || rect.Bottom < Top)
		{
			this = Empty;
			return;
		}
		double left = Math.Max(Left, rect.Left);
		double top = Math.Max(Top, rect.Top);
		_width = Math.Max(Math.Min(Right, rect.Right) - left, 0);
		_height = Math.Max(Math.Min(Bottom, rect.Bottom) - top, 0);
		_x = left;
		_y = top;
	}

	public void Union(Rect rect)
	{
		if (IsEmpty)
		{
			this = rect;
			return;
		}
		if (rect.IsEmpty)
			return;
		double left = Math.Min(Left, rect.Left);
		double top = Math.Min(Top, rect.Top);
		_width = rect.Width == double.PositiveInfinity || Width == double.PositiveInfinity
			? double.PositiveInfinity
			: Math.Max(Math.Max(Right, rect.Right) - left, 0);
		_height = rect.Height == double.PositiveInfinity || Height == double.PositiveInfinity
			? double.PositiveInfinity
			: Math.Max(Math.Max(Bottom, rect.Bottom) - top, 0);
		_x = left;
		_y = top;
	}

	public void Union(Point point) => Union(new Rect(point, point));

	public bool Equals(Rect other) =>
		IsEmpty ? other.IsEmpty : _x.Equals(other._x) && _y.Equals(other._y) && _width.Equals(other._width)
			&& _height.Equals(other._height);

	public override bool Equals(object? obj) => obj is Rect other && Equals(other);

	public override int GetHashCode() =>
		IsEmpty ? 0 : _x.GetHashCode() ^ _y.GetHashCode() ^ _width.GetHashCode() ^ _height.GetHashCode();

	public static bool operator ==(Rect left, Rect right) => left.Equals(right);

	public static bool operator !=(Rect left, Rect right) => !left.Equals(right);

	public override string ToString() => IsEmpty ? "Empty" : _x + "," + _y + "," + _width + "," + _height;
}
