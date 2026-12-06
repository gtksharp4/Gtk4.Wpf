using System;

namespace Microsoft.UI.Xaml.Media.Media3D;

/// <summary>
/// The base of the 3D transforms of an element (<see cref="UIElement.Transform3D"/>). The engine draws them as a CSS
/// <c>matrix3d()</c> on the element's widget, about the top-left corner of the element (the centers of the transforms
/// are in pixels relative to it); see <see cref="CompositeTransform3D"/> and <see cref="PerspectiveTransform3D"/>.
/// </summary>
public class Transform3D : DependencyObject
{
	Action? _changed;

	protected Transform3D()
	{
	}

	internal event Action Changed
	{
		add => _changed += value;
		remove => _changed -= value;
	}

	/// <summary>Subscribes the owner to the changes without keeping it alive; returns the unsubscribe.</summary>
	internal Action WatchWeak(UIElement owner)
	{
		var weak = new WeakReference<UIElement>(owner);
		Action? relay = null;
		relay = () =>
		{
			if (weak.TryGetTarget(out var target))
				target.OnTransform3DChanged(this);
			else
				Changed -= relay!;
		};
		Changed += relay;
		return () => Changed -= relay;
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue) =>
		_changed?.Invoke();

	/// <summary>The column-vector matrix this transform applies to the element's own points; null for none.</summary>
	internal virtual double[,]? LocalMatrix() => null;
}

/// <summary>
/// Scales, rotates and translates an element in 3D about a center point. The order is the one of the plane
/// projection of the layer (WinUI does not document it): scale, then the rotations about X, Y and Z, then the
/// translation, all about (<see cref="CenterX"/>, <see cref="CenterY"/>, <see cref="CenterZ"/>) in pixels from the
/// top-left corner of the element; positive z comes toward the viewer and the angles are in degrees. Without a
/// <see cref="PerspectiveTransform3D"/> on an ancestor the drawing is a parallel projection (no depth cue).
/// </summary>
public sealed class CompositeTransform3D : Transform3D
{
	public CompositeTransform3D()
	{
	}

	static DependencyProperty Register(string name, double defaultValue) => DependencyProperty.Register(
		name, typeof(double), typeof(CompositeTransform3D), new PropertyMetadata(defaultValue));

	public static DependencyProperty CenterXProperty { get; } = Register("CenterX", 0.0);

	public static DependencyProperty CenterYProperty { get; } = Register("CenterY", 0.0);

	public static DependencyProperty CenterZProperty { get; } = Register("CenterZ", 0.0);

	public static DependencyProperty RotationXProperty { get; } = Register("RotationX", 0.0);

	public static DependencyProperty RotationYProperty { get; } = Register("RotationY", 0.0);

	public static DependencyProperty RotationZProperty { get; } = Register("RotationZ", 0.0);

	public static DependencyProperty ScaleXProperty { get; } = Register("ScaleX", 1.0);

	public static DependencyProperty ScaleYProperty { get; } = Register("ScaleY", 1.0);

	public static DependencyProperty ScaleZProperty { get; } = Register("ScaleZ", 1.0);

	public static DependencyProperty TranslateXProperty { get; } = Register("TranslateX", 0.0);

	public static DependencyProperty TranslateYProperty { get; } = Register("TranslateY", 0.0);

	public static DependencyProperty TranslateZProperty { get; } = Register("TranslateZ", 0.0);

	public double CenterX
	{
		get => (double)GetValue(CenterXProperty);
		set => SetValue(CenterXProperty, value);
	}

	public double CenterY
	{
		get => (double)GetValue(CenterYProperty);
		set => SetValue(CenterYProperty, value);
	}

	public double CenterZ
	{
		get => (double)GetValue(CenterZProperty);
		set => SetValue(CenterZProperty, value);
	}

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

	public double ScaleX
	{
		get => (double)GetValue(ScaleXProperty);
		set => SetValue(ScaleXProperty, value);
	}

	public double ScaleY
	{
		get => (double)GetValue(ScaleYProperty);
		set => SetValue(ScaleYProperty, value);
	}

	public double ScaleZ
	{
		get => (double)GetValue(ScaleZProperty);
		set => SetValue(ScaleZProperty, value);
	}

	public double TranslateX
	{
		get => (double)GetValue(TranslateXProperty);
		set => SetValue(TranslateXProperty, value);
	}

	public double TranslateY
	{
		get => (double)GetValue(TranslateYProperty);
		set => SetValue(TranslateYProperty, value);
	}

	public double TranslateZ
	{
		get => (double)GetValue(TranslateZProperty);
		set => SetValue(TranslateZProperty, value);
	}

	internal override double[,]? LocalMatrix()
	{
		const double ToRad = Math.PI / 180;
		var m = Transform3DMath.Translate(-CenterX, -CenterY, -CenterZ);
		m = Transform3DMath.Multiply(Transform3DMath.Scale(ScaleX, ScaleY, ScaleZ), m);
		m = Transform3DMath.Multiply(Transform3DMath.RotateX(RotationX * ToRad), m);
		m = Transform3DMath.Multiply(Transform3DMath.RotateY(RotationY * ToRad), m);
		m = Transform3DMath.Multiply(Transform3DMath.RotateZ(RotationZ * ToRad), m);
		m = Transform3DMath.Multiply(Transform3DMath.Translate(CenterX, CenterY, CenterZ), m);
		return Transform3DMath.Multiply(Transform3DMath.Translate(TranslateX, TranslateY, TranslateZ), m);
	}
}

/// <summary>
/// Gives depth to the elements below the element it is set on: a <see cref="CompositeTransform3D"/> on a descendant is
/// drawn through a viewer <see cref="Depth"/> pixels from the screen plane, whose vanishing point is the center of
/// the element carrying this transform moved by <see cref="OffsetX"/> and <see cref="OffsetY"/>. The element itself is
/// drawn flat. A <see cref="Depth"/> of 0 (the default) or less gives no perspective. The nearest such ancestor
/// counts; its own ancestors' perspective is not combined with it.
/// </summary>
public sealed class PerspectiveTransform3D : Transform3D
{
	public PerspectiveTransform3D()
	{
	}

	static DependencyProperty Register(string name) => DependencyProperty.Register(
		name, typeof(double), typeof(PerspectiveTransform3D), new PropertyMetadata(0.0));

	public static DependencyProperty DepthProperty { get; } = Register("Depth");

	public static DependencyProperty OffsetXProperty { get; } = Register("OffsetX");

	public static DependencyProperty OffsetYProperty { get; } = Register("OffsetY");

	/// <summary>The distance of the viewer from the screen plane, in pixels.</summary>
	public double Depth
	{
		get => (double)GetValue(DepthProperty);
		set => SetValue(DepthProperty, value);
	}

	public double OffsetX
	{
		get => (double)GetValue(OffsetXProperty);
		set => SetValue(OffsetXProperty, value);
	}

	public double OffsetY
	{
		get => (double)GetValue(OffsetYProperty);
		set => SetValue(OffsetYProperty, value);
	}
}

/// <summary>The 4x4 matrix helpers of the 3D transforms, in column-vector form (points are multiplied from the right).</summary>
static class Transform3DMath
{
	public static double[,] Identity()
	{
		var m = new double[4, 4];
		for (int i = 0; i < 4; i++) m[i, i] = 1;
		return m;
	}

	public static double[,] Translate(double x, double y, double z)
	{
		var m = Identity();
		m[0, 3] = x; m[1, 3] = y; m[2, 3] = z;
		return m;
	}

	public static double[,] Scale(double x, double y, double z)
	{
		var m = Identity();
		m[0, 0] = x; m[1, 1] = y; m[2, 2] = z;
		return m;
	}

	public static double[,] RotateX(double a)
	{
		var m = Identity();
		m[1, 1] = Math.Cos(a); m[1, 2] = -Math.Sin(a); m[2, 1] = Math.Sin(a); m[2, 2] = Math.Cos(a);
		return m;
	}

	public static double[,] RotateY(double a)
	{
		var m = Identity();
		m[0, 0] = Math.Cos(a); m[0, 2] = Math.Sin(a); m[2, 0] = -Math.Sin(a); m[2, 2] = Math.Cos(a);
		return m;
	}

	public static double[,] RotateZ(double a)
	{
		var m = Identity();
		m[0, 0] = Math.Cos(a); m[0, 1] = -Math.Sin(a); m[1, 0] = Math.Sin(a); m[1, 1] = Math.Cos(a);
		return m;
	}

	/// <summary>The perspective of a viewer <paramref name="depth"/> from the plane z = 0 (as CSS <c>perspective()</c>).</summary>
	public static double[,] Perspective(double depth)
	{
		var m = Identity();
		m[3, 2] = -1 / depth;
		return m;
	}

	public static double[,] Multiply(double[,] a, double[,] b)
	{
		var r = new double[4, 4];
		for (int i = 0; i < 4; i++)
			for (int j = 0; j < 4; j++)
				for (int k = 0; k < 4; k++)
					r[i, j] += a[i, k] * b[k, j];
		return r;
	}

	/// <summary>The row-vector <see cref="Matrix3D"/> of a column-vector matrix.</summary>
	public static Matrix3D ToMatrix3D(double[,] m) => new Matrix3D(m[0, 0], m[1, 0], m[2, 0], m[3, 0], m[0, 1], m[1, 1],
		m[2, 1], m[3, 1], m[0, 2], m[1, 2], m[2, 2], m[3, 2], m[0, 3], m[1, 3], m[2, 3], m[3, 3]);

	/// <summary>The CSS <c>matrix3d()</c> of a column-vector matrix.</summary>
	public static string ToCss(double[,] m)
	{
		var v = new string[16];
		for (int c = 0; c < 4; c++)
			for (int r = 0; r < 4; r++)
				v[c * 4 + r] = Projection.Num(m[r, c]);
		return "matrix3d(" + string.Join(", ", v) + ")";
	}
}
