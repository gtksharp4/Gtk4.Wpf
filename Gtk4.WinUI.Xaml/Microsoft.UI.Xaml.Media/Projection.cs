using System;
using System.Globalization;
using Microsoft.UI.Xaml.Media.Media3D;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// The base of the 3D projections of an element (<see cref="UIElement.Projection"/>). The engine draws them with the
/// CSS 3D transforms of GTK (<c>perspective</c>, <c>rotateX/Y/Z</c>, <c>translate3d</c>, <c>matrix3d</c>) on the
/// element's widget; they apply after <see cref="UIElement.RenderTransform"/> and about the origin of the projection,
/// which is then also the origin of the render transform. Hit testing follows the unprojected element.
/// </summary>
public partial class Projection : DependencyObject
{
	Action? _changed;

	protected Projection()
	{
	}

	/// <summary>Subscribes the owner to the changes without keeping it alive; returns the unsubscribe.</summary>
	internal Action WatchWeak(UIElement owner)
	{
		var weak = new WeakReference<UIElement>(owner);
		Action? relay = null;
		relay = () =>
		{
			if (weak.TryGetTarget(out var target))
				target.RefreshProjection();
			else
				Changed -= relay!;
		};
		Changed += relay;
		return () => Changed -= relay;
	}

	internal event Action Changed
	{
		add => _changed += value;
		remove => _changed -= value;
	}

	/// <summary>
	/// The CSS transform function lists and the transform origin that draw this projection: with perspective for a
	/// renderer that draws 3D nodes, and the parallel projection (no perspective) for the Cairo renderer, which skips them.
	/// </summary>
	internal virtual (string Transform3D, string Transform2D, string Origin) ToCss() => ("none", "none", "50% 50%");

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue) =>
		_changed?.Invoke();

	internal static string Px(double value) => UiNumber(value) + "px";

	internal static string Deg(double value) => UiNumber(value) + "deg";

	static string UiNumber(double value) => value.ToString("G6", CultureInfo.InvariantCulture);

	internal static string Num(double value) => value.ToString("G9", CultureInfo.InvariantCulture);
}

/// <summary>
/// A rotation and translation of the element as a plane in 3D space, seen through a perspective. The plane turns about
/// its center of rotation (<see cref="CenterOfRotationX"/> and <see cref="CenterOfRotationY"/> as fractions of the
/// element size, <see cref="CenterOfRotationZ"/> in pixels). Fallback: the viewer sits 1000 pixels from the screen
/// plane and its vanishing point is the center of rotation (WinUI does not document the camera); the rotations run
/// in the order X, Y, Z; positive z comes toward the viewer.
/// </summary>
public sealed class PlaneProjection : Projection
{
	const double CameraDistance = 1000;

	public PlaneProjection()
	{
		SetValue(ProjectionMatrixProperty, Compute());
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == ProjectionMatrixProperty)
			return;
		SetValue(ProjectionMatrixProperty, Compute());
		base.OnPropertyChangedCore(dp, oldValue, newValue);
	}

	static DependencyProperty Register(string name, double defaultValue) => DependencyProperty.Register(
		name, typeof(double), typeof(PlaneProjection), new PropertyMetadata(defaultValue));

	public static DependencyProperty CenterOfRotationXProperty { get; } = Register("CenterOfRotationX", 0.5);

	public static DependencyProperty CenterOfRotationYProperty { get; } = Register("CenterOfRotationY", 0.5);

	public static DependencyProperty CenterOfRotationZProperty { get; } = Register("CenterOfRotationZ", 0.0);

	public static DependencyProperty GlobalOffsetXProperty { get; } = Register("GlobalOffsetX", 0.0);

	public static DependencyProperty GlobalOffsetYProperty { get; } = Register("GlobalOffsetY", 0.0);

	public static DependencyProperty GlobalOffsetZProperty { get; } = Register("GlobalOffsetZ", 0.0);

	public static DependencyProperty LocalOffsetXProperty { get; } = Register("LocalOffsetX", 0.0);

	public static DependencyProperty LocalOffsetYProperty { get; } = Register("LocalOffsetY", 0.0);

	public static DependencyProperty LocalOffsetZProperty { get; } = Register("LocalOffsetZ", 0.0);

	public static DependencyProperty ProjectionMatrixProperty { get; } = DependencyProperty.Register(
		nameof(ProjectionMatrix), typeof(Matrix3D), typeof(PlaneProjection), new PropertyMetadata(Matrix3D.Identity));

	public static DependencyProperty RotationXProperty { get; } = Register("RotationX", 0.0);

	public static DependencyProperty RotationYProperty { get; } = Register("RotationY", 0.0);

	public static DependencyProperty RotationZProperty { get; } = Register("RotationZ", 0.0);

	public double CenterOfRotationX
	{
		get => (double)GetValue(CenterOfRotationXProperty);
		set => SetValue(CenterOfRotationXProperty, value);
	}

	public double CenterOfRotationY
	{
		get => (double)GetValue(CenterOfRotationYProperty);
		set => SetValue(CenterOfRotationYProperty, value);
	}

	public double CenterOfRotationZ
	{
		get => (double)GetValue(CenterOfRotationZProperty);
		set => SetValue(CenterOfRotationZProperty, value);
	}

	/// <summary>The translation along the axes of the screen, after the rotation.</summary>
	public double GlobalOffsetX
	{
		get => (double)GetValue(GlobalOffsetXProperty);
		set => SetValue(GlobalOffsetXProperty, value);
	}

	public double GlobalOffsetY
	{
		get => (double)GetValue(GlobalOffsetYProperty);
		set => SetValue(GlobalOffsetYProperty, value);
	}

	public double GlobalOffsetZ
	{
		get => (double)GetValue(GlobalOffsetZProperty);
		set => SetValue(GlobalOffsetZProperty, value);
	}

	/// <summary>The translation along the axes of the plane, before the rotation (so it turns with it).</summary>
	public double LocalOffsetX
	{
		get => (double)GetValue(LocalOffsetXProperty);
		set => SetValue(LocalOffsetXProperty, value);
	}

	public double LocalOffsetY
	{
		get => (double)GetValue(LocalOffsetYProperty);
		set => SetValue(LocalOffsetYProperty, value);
	}

	public double LocalOffsetZ
	{
		get => (double)GetValue(LocalOffsetZProperty);
		set => SetValue(LocalOffsetZProperty, value);
	}

	/// <summary>
	/// The matrix of the projection (offsets, rotations and the perspective), in coordinates relative to the center of
	/// rotation: the same transform the element is drawn with.
	/// </summary>
	public Matrix3D ProjectionMatrix => (Matrix3D)GetValue(ProjectionMatrixProperty);

	public double RotationX
	{
		get => (double)GetValue(RotationXProperty);
		set => SetValue(RotationXProperty, value);
	}

	public double RotationY
	{
		get => (double)GetValue(RotationYProperty);
		set => SetValue(RotationYProperty, value);
	}

	public double RotationZ
	{
		get => (double)GetValue(RotationZProperty);
		set => SetValue(RotationZProperty, value);
	}

	internal override (string Transform3D, string Transform2D, string Origin) ToCss()
	{
		string cz = Px(CenterOfRotationZ), ncz = Px(-CenterOfRotationZ);
		string transform = $"perspective({Px(CameraDistance)}) translate3d({Px(GlobalOffsetX)}, {Px(GlobalOffsetY)}, "
			+ $"{Px(GlobalOffsetZ)}) translate3d(0px, 0px, {cz}) rotateZ({Deg(RotationZ)}) rotateY({Deg(RotationY)}) "
			+ $"rotateX({Deg(RotationX)}) translate3d(0px, 0px, {ncz}) translate3d({Px(LocalOffsetX)}, "
			+ $"{Px(LocalOffsetY)}, {Px(LocalOffsetZ)})";
		var linear = Linear();
		string flat = Flat(linear[0, 0], linear[1, 0], linear[0, 1], linear[1, 1], linear[0, 3], linear[1, 3]);
		return (transform, flat, $"{Num(CenterOfRotationX * 100)}% {Num(CenterOfRotationY * 100)}%");
	}

	double[,] Linear()
	{
		// The CSS functions in column-vector form, applied right to left; the result is transposed to row vectors.
		var m = Translate(LocalOffsetX, LocalOffsetY, LocalOffsetZ);
		m = Multiply(Translate(0, 0, -CenterOfRotationZ), m);
		m = Multiply(RotateX(RotationX * Math.PI / 180), m);
		m = Multiply(RotateY(RotationY * Math.PI / 180), m);
		m = Multiply(RotateZ(RotationZ * Math.PI / 180), m);
		m = Multiply(Translate(0, 0, CenterOfRotationZ), m);
		m = Multiply(Translate(GlobalOffsetX, GlobalOffsetY, GlobalOffsetZ), m);
		return m;
	}

	Matrix3D Compute()
	{
		var m = Linear();
		var perspective = Identity();
		perspective[3, 2] = -1 / CameraDistance;
		m = Multiply(perspective, m);
		return new Matrix3D(m[0, 0], m[1, 0], m[2, 0], m[3, 0], m[0, 1], m[1, 1], m[2, 1], m[3, 1],
			m[0, 2], m[1, 2], m[2, 2], m[3, 2], m[0, 3], m[1, 3], m[2, 3], m[3, 3]);
	}

	static double[,] Identity()
	{
		var m = new double[4, 4];
		for (int i = 0; i < 4; i++) m[i, i] = 1;
		return m;
	}

	static double[,] Translate(double x, double y, double z)
	{
		var m = Identity();
		m[0, 3] = x; m[1, 3] = y; m[2, 3] = z;
		return m;
	}

	static double[,] RotateX(double a)
	{
		var m = Identity();
		m[1, 1] = Math.Cos(a); m[1, 2] = -Math.Sin(a); m[2, 1] = Math.Sin(a); m[2, 2] = Math.Cos(a);
		return m;
	}

	static double[,] RotateY(double a)
	{
		var m = Identity();
		m[0, 0] = Math.Cos(a); m[0, 2] = Math.Sin(a); m[2, 0] = -Math.Sin(a); m[2, 2] = Math.Cos(a);
		return m;
	}

	static double[,] RotateZ(double a)
	{
		var m = Identity();
		m[0, 0] = Math.Cos(a); m[0, 1] = -Math.Sin(a); m[1, 0] = Math.Sin(a); m[1, 1] = Math.Cos(a);
		return m;
	}

	static double[,] Multiply(double[,] a, double[,] b)
	{
		var r = new double[4, 4];
		for (int i = 0; i < 4; i++)
			for (int j = 0; j < 4; j++)
				for (int k = 0; k < 4; k++)
					r[i, j] += a[i, k] * b[k, j];
		return r;
	}
}

/// <summary>
/// A projection by a matrix: the element's pixel coordinates (origin at its top-left corner, y down) are multiplied by
/// <see cref="ProjectionMatrix"/> and divided by the resulting w, as GTK's <c>matrix3d()</c> does.
/// </summary>
public sealed class Matrix3DProjection : Projection
{
	public Matrix3DProjection()
	{
	}

	public static DependencyProperty ProjectionMatrixProperty { get; } = DependencyProperty.Register(
		nameof(ProjectionMatrix), typeof(Matrix3D), typeof(Matrix3DProjection), new PropertyMetadata(Matrix3D.Identity));

	public Matrix3D ProjectionMatrix
	{
		get => (Matrix3D)GetValue(ProjectionMatrixProperty);
		set => SetValue(ProjectionMatrixProperty, value);
	}

	internal override (string Transform3D, string Transform2D, string Origin) ToCss()
	{
		var m = ProjectionMatrix;
		string[] values =
		{
			Num(m.M11), Num(m.M12), Num(m.M13), Num(m.M14), Num(m.M21), Num(m.M22), Num(m.M23), Num(m.M24),
			Num(m.M31), Num(m.M32), Num(m.M33), Num(m.M34), Num(m.OffsetX), Num(m.OffsetY), Num(m.OffsetZ), Num(m.M44),
		};
		double w = Math.Abs(m.M44) < 1e-12 ? 1 : m.M44;
		string flat = Flat(m.M11 / w, m.M12 / w, m.M21 / w, m.M22 / w, m.OffsetX / w, m.OffsetY / w);
		return ("matrix3d(" + string.Join(", ", values) + ")", flat, "0% 0%");
	}

}

/// <summary>The base of the hints that tell the engine how to cache the rendering of an element.</summary>
public class CacheMode : DependencyObject
{
	protected CacheMode()
	{
	}
}

/// <summary>
/// Asks to cache the element as a bitmap. A hint in WinUI too: GTK caches the render node of a widget itself, so the
/// value is stored and the drawing is the same.
/// </summary>
public sealed class BitmapCache : CacheMode
{
	public BitmapCache()
	{
	}
}
