using System;
using System.Globalization;

namespace Microsoft.UI.Xaml;

public enum GridUnitType
{
	Auto = 0,
	Pixel = 1,
	Star = 2,
}

public struct Thickness
{
	public Thickness(double uniformLength)
	{
		Left = Top = Right = Bottom = uniformLength;
	}

	public Thickness(double left, double top, double right, double bottom)
	{
		Left = left;
		Top = top;
		Right = right;
		Bottom = bottom;
	}

	public double Left { get; set; }

	public double Top { get; set; }

	public double Right { get; set; }

	public double Bottom { get; set; }

	public bool Equals(Thickness thickness) =>
		Left.Equals(thickness.Left) && Top.Equals(thickness.Top) && Right.Equals(thickness.Right) && Bottom.Equals(thickness.Bottom);

	public override bool Equals(object? obj) => obj is Thickness other && Equals(other);

	public override int GetHashCode() => Left.GetHashCode() ^ Top.GetHashCode() ^ Right.GetHashCode() ^ Bottom.GetHashCode();

	public static bool operator ==(Thickness left, Thickness right) => left.Equals(right);

	public static bool operator !=(Thickness left, Thickness right) => !left.Equals(right);

	public override string ToString() =>
		string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}", Left, Top, Right, Bottom);
}

public struct CornerRadius
{
	public CornerRadius(double uniformRadius)
	{
		TopLeft = TopRight = BottomRight = BottomLeft = uniformRadius;
	}

	public CornerRadius(double topLeft, double topRight, double bottomRight, double bottomLeft)
	{
		TopLeft = topLeft;
		TopRight = topRight;
		BottomRight = bottomRight;
		BottomLeft = bottomLeft;
	}

	public double TopLeft { get; set; }

	public double TopRight { get; set; }

	public double BottomRight { get; set; }

	public double BottomLeft { get; set; }

	public bool Equals(CornerRadius cornerRadius) =>
		TopLeft.Equals(cornerRadius.TopLeft) && TopRight.Equals(cornerRadius.TopRight)
		&& BottomRight.Equals(cornerRadius.BottomRight) && BottomLeft.Equals(cornerRadius.BottomLeft);

	public override bool Equals(object? obj) => obj is CornerRadius other && Equals(other);

	public override int GetHashCode() =>
		TopLeft.GetHashCode() ^ TopRight.GetHashCode() ^ BottomRight.GetHashCode() ^ BottomLeft.GetHashCode();

	public static bool operator ==(CornerRadius left, CornerRadius right) => left.Equals(right);

	public static bool operator !=(CornerRadius left, CornerRadius right) => !left.Equals(right);

	public override string ToString() =>
		string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}", TopLeft, TopRight, BottomRight, BottomLeft);
}

public struct GridLength
{
	readonly double _value;
	readonly GridUnitType _type;

	public GridLength(double pixels) : this(pixels, GridUnitType.Pixel)
	{
	}

	public GridLength(double value, GridUnitType type)
	{
		if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
			throw new ArgumentException("The value must be a non-negative finite number.", nameof(value));
		if (type < GridUnitType.Auto || type > GridUnitType.Star)
			throw new ArgumentException("Invalid GridUnitType.", nameof(type));
		_value = type == GridUnitType.Auto ? 1.0 : value;
		_type = type;
	}

	public double Value => _type == GridUnitType.Auto ? 1.0 : _value;

	public GridUnitType GridUnitType => _type;

	public bool IsAbsolute => _type == GridUnitType.Pixel;

	public bool IsAuto => _type == GridUnitType.Auto;

	public bool IsStar => _type == GridUnitType.Star;

	public static GridLength Auto { get; } = new GridLength(1, GridUnitType.Auto);

	public bool Equals(GridLength gridLength) => _type == gridLength._type && Value.Equals(gridLength.Value);

	public override bool Equals(object? oCompare) => oCompare is GridLength other && Equals(other);

	public override int GetHashCode() => Value.GetHashCode() ^ (int)_type;

	public static bool operator ==(GridLength left, GridLength right) => left.Equals(right);

	public static bool operator !=(GridLength left, GridLength right) => !left.Equals(right);

	public override string ToString() => _type switch
	{
		GridUnitType.Auto => "Auto",
		GridUnitType.Star => Value == 1 ? "*" : Value.ToString(CultureInfo.InvariantCulture) + "*",
		_ => Value.ToString(CultureInfo.InvariantCulture),
	};
}
