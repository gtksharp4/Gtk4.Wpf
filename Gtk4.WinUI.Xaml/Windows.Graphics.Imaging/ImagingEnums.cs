using System;

namespace Windows.Graphics.Imaging;

public enum BitmapPixelFormat
{
	Unknown = 0,
	Rgba16 = 12,
	Rgba8 = 30,
	Gray16 = 57,
	Gray8 = 62,
	Bgra8 = 87,
	Nv12 = 103,
	P010 = 104,
	Yuy2 = 107,
}

public enum BitmapAlphaMode
{
	Premultiplied = 0,
	Straight = 1,
	Ignore = 2,
}

public enum ColorManagementMode
{
	DoNotColorManage = 0,
	ColorManageToSRgb = 1,
}

public enum ExifOrientationMode
{
	IgnoreExifOrientation = 0,
	RespectExifOrientation = 1,
}

public enum BitmapInterpolationMode
{
	NearestNeighbor = 0,
	Linear = 1,
	Cubic = 2,
	Fant = 3,
}

public enum BitmapFlip
{
	None = 0,
	Horizontal = 1,
	Vertical = 2,
}

public enum BitmapRotation
{
	None = 0,
	Clockwise90Degrees = 1,
	Clockwise180Degrees = 2,
	Clockwise270Degrees = 3,
}

public struct BitmapBounds : IEquatable<BitmapBounds>
{
	public uint X;
	public uint Y;
	public uint Width;
	public uint Height;

	public BitmapBounds(uint _X, uint _Y, uint _Width, uint _Height)
	{
		X = _X;
		Y = _Y;
		Width = _Width;
		Height = _Height;
	}

	public bool Equals(BitmapBounds other) =>
		X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;

	public override bool Equals(object? obj) => obj is BitmapBounds other && Equals(other);

	public override int GetHashCode() => HashCode.Combine(X, Y, Width, Height);

	public static bool operator ==(BitmapBounds left, BitmapBounds right) => left.Equals(right);

	public static bool operator !=(BitmapBounds left, BitmapBounds right) => !left.Equals(right);
}

/// <summary>
/// The scaling, flipping, rotation and cropping applied while pixels are read or written. They apply in this order:
/// scale to <see cref="ScaledWidth"/> by <see cref="ScaledHeight"/> (both non-zero), flip, rotate, then crop to
/// <see cref="Bounds"/> (a zero width or height means no crop). <see cref="InterpolationMode"/> selects nearest
/// neighbour or, for every other mode, bilinear sampling.
/// </summary>
public sealed class BitmapTransform
{
	public BitmapBounds Bounds { get; set; }

	public BitmapFlip Flip { get; set; }

	public BitmapInterpolationMode InterpolationMode { get; set; }

	public BitmapRotation Rotation { get; set; }

	public uint ScaledHeight { get; set; }

	public uint ScaledWidth { get; set; }
}
