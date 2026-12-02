using System;

namespace Windows.Foundation;

/// <summary>A width and height pair; <see cref="Empty"/> has negative infinite extents.</summary>
public struct Size : IEquatable<Size>
{
	double _width;
	double _height;

	public Size(float width, float height) : this((double)width, (double)height)
	{
	}

	public Size(double width, double height)
	{
		if (width < 0 || height < 0)
			throw new ArgumentException("Width and Height must be non-negative.");
		_width = width;
		_height = height;
	}

	public double Width
	{
		get => _width;
		set
		{
			if (IsEmpty) throw new InvalidOperationException("Cannot modify this property on the Empty Size.");
			if (value < 0) throw new ArgumentException("Width must be non-negative.");
			_width = value;
		}
	}

	public double Height
	{
		get => _height;
		set
		{
			if (IsEmpty) throw new InvalidOperationException("Cannot modify this property on the Empty Size.");
			if (value < 0) throw new ArgumentException("Height must be non-negative.");
			_height = value;
		}
	}

	public static Size Empty { get; } = new Size { _width = double.NegativeInfinity, _height = double.NegativeInfinity };

	public bool IsEmpty => _width < 0;

	public bool Equals(Size other) => IsEmpty ? other.IsEmpty : _width.Equals(other._width) && _height.Equals(other._height);

	public override bool Equals(object? obj) => obj is Size other && Equals(other);

	public override int GetHashCode() => IsEmpty ? 0 : _width.GetHashCode() ^ _height.GetHashCode();

	public static bool operator ==(Size left, Size right) => left.Equals(right);

	public static bool operator !=(Size left, Size right) => !left.Equals(right);

	public override string ToString() => IsEmpty ? "Empty" : _width + "," + _height;
}
