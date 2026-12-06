using System;
using global::Windows.Foundation;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

/// <summary>The direction an arc is drawn.</summary>
public enum SweepDirection
{
	Counterclockwise = 0,
	Clockwise = 1,
}

/// <summary>The base of the segments of a <see cref="PathFigure"/>. Each one adds itself to the WPF figure.</summary>
public class PathSegment : DependencyObject
{
	internal PathSegment()
	{
	}

	/// <summary>Adds the WPF segments that draw this one to <paramref name="figure"/>.</summary>
	internal virtual void AddTo(WpfMedia.PathFigure figure)
	{
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue) =>
		ChangeRelay.Raise(this);

	internal static global::System.Windows.Point ToWpf(Point p) => new global::System.Windows.Point(p.X, p.Y);

	internal static DependencyProperty RegisterPoint(string name, Type owner) =>
		DependencyProperty.Register(name, typeof(Point), owner, new PropertyMetadata(default(Point)));
}

public sealed class LineSegment : PathSegment
{
	public LineSegment()
	{
	}

	public static DependencyProperty PointProperty { get; } = RegisterPoint(nameof(Point), typeof(LineSegment));

	public Point Point
	{
		get => (Point)GetValue(PointProperty);
		set => SetValue(PointProperty, value);
	}

	internal override void AddTo(WpfMedia.PathFigure figure) => figure.Segments.Add(new WpfMedia.LineSegment(ToWpf(Point)));
}

public sealed class BezierSegment : PathSegment
{
	public BezierSegment()
	{
	}

	public static DependencyProperty Point1Property { get; } = RegisterPoint(nameof(Point1), typeof(BezierSegment));

	public static DependencyProperty Point2Property { get; } = RegisterPoint(nameof(Point2), typeof(BezierSegment));

	public static DependencyProperty Point3Property { get; } = RegisterPoint(nameof(Point3), typeof(BezierSegment));

	public Point Point1
	{
		get => (Point)GetValue(Point1Property);
		set => SetValue(Point1Property, value);
	}

	public Point Point2
	{
		get => (Point)GetValue(Point2Property);
		set => SetValue(Point2Property, value);
	}

	public Point Point3
	{
		get => (Point)GetValue(Point3Property);
		set => SetValue(Point3Property, value);
	}

	internal override void AddTo(WpfMedia.PathFigure figure) =>
		figure.Segments.Add(new WpfMedia.BezierSegment(ToWpf(Point1), ToWpf(Point2), ToWpf(Point3)));
}

public sealed class QuadraticBezierSegment : PathSegment
{
	public QuadraticBezierSegment()
	{
	}

	public static DependencyProperty Point1Property { get; } = RegisterPoint(nameof(Point1), typeof(QuadraticBezierSegment));

	public static DependencyProperty Point2Property { get; } = RegisterPoint(nameof(Point2), typeof(QuadraticBezierSegment));

	public Point Point1
	{
		get => (Point)GetValue(Point1Property);
		set => SetValue(Point1Property, value);
	}

	public Point Point2
	{
		get => (Point)GetValue(Point2Property);
		set => SetValue(Point2Property, value);
	}

	internal override void AddTo(WpfMedia.PathFigure figure) =>
		figure.Segments.Add(new WpfMedia.QuadraticBezierSegment(ToWpf(Point1), ToWpf(Point2)));
}

public sealed class ArcSegment : PathSegment
{
	public ArcSegment()
	{
	}

	public static DependencyProperty IsLargeArcProperty { get; } = DependencyProperty.Register(
		nameof(IsLargeArc), typeof(bool), typeof(ArcSegment), new PropertyMetadata(false));

	public static DependencyProperty PointProperty { get; } = RegisterPoint(nameof(Point), typeof(ArcSegment));

	public static DependencyProperty RotationAngleProperty { get; } = DependencyProperty.Register(
		nameof(RotationAngle), typeof(double), typeof(ArcSegment), new PropertyMetadata(0.0));

	public static DependencyProperty SizeProperty { get; } = DependencyProperty.Register(
		nameof(Size), typeof(Size), typeof(ArcSegment), new PropertyMetadata(default(Size)));

	public static DependencyProperty SweepDirectionProperty { get; } = DependencyProperty.Register(
		nameof(SweepDirection), typeof(SweepDirection), typeof(ArcSegment),
		new PropertyMetadata(SweepDirection.Counterclockwise));

	public bool IsLargeArc
	{
		get => (bool)GetValue(IsLargeArcProperty);
		set => SetValue(IsLargeArcProperty, value);
	}

	public Point Point
	{
		get => (Point)GetValue(PointProperty);
		set => SetValue(PointProperty, value);
	}

	public double RotationAngle
	{
		get => (double)GetValue(RotationAngleProperty);
		set => SetValue(RotationAngleProperty, value);
	}

	public Size Size
	{
		get => (Size)GetValue(SizeProperty);
		set => SetValue(SizeProperty, value);
	}

	public SweepDirection SweepDirection
	{
		get => (SweepDirection)GetValue(SweepDirectionProperty);
		set => SetValue(SweepDirectionProperty, value);
	}

	internal override void AddTo(WpfMedia.PathFigure figure) => figure.Segments.Add(new WpfMedia.ArcSegment(
		ToWpf(Point), new global::System.Windows.Size(Size.Width, Size.Height), RotationAngle, IsLargeArc,
		SweepDirection == SweepDirection.Clockwise ? WpfMedia.SweepDirection.Clockwise : WpfMedia.SweepDirection.Counterclockwise));
}

public sealed class PolyLineSegment : PathSegment
{
	public PolyLineSegment()
	{
	}

	public static DependencyProperty PointsProperty { get; } = PolyPoints.Register(typeof(PolyLineSegment));

	public PointCollection Points
	{
		get => PolyPoints.Get(this, PointsProperty);
		set => SetValue(PointsProperty, value);
	}

	internal override void AddTo(WpfMedia.PathFigure figure)
	{
		foreach (var p in Points)
			figure.Segments.Add(new WpfMedia.LineSegment(ToWpf(p)));
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		PolyPoints.Rehook(dp == PointsProperty, oldValue, newValue, ChangeRelay.Notifier(this));
		base.OnPropertyChangedCore(dp, oldValue, newValue);
	}
}

public sealed class PolyBezierSegment : PathSegment
{
	public PolyBezierSegment()
	{
	}

	public static DependencyProperty PointsProperty { get; } = PolyPoints.Register(typeof(PolyBezierSegment));

	public PointCollection Points
	{
		get => PolyPoints.Get(this, PointsProperty);
		set => SetValue(PointsProperty, value);
	}

	/// <summary>Every three points are the two control points and the end of one cubic curve; a rest is dropped.</summary>
	internal override void AddTo(WpfMedia.PathFigure figure)
	{
		var points = Points;
		for (int i = 0; i + 2 < points.Count; i += 3)
			figure.Segments.Add(new WpfMedia.BezierSegment(ToWpf(points[i]), ToWpf(points[i + 1]), ToWpf(points[i + 2])));
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		PolyPoints.Rehook(dp == PointsProperty, oldValue, newValue, ChangeRelay.Notifier(this));
		base.OnPropertyChangedCore(dp, oldValue, newValue);
	}
}

public sealed class PolyQuadraticBezierSegment : PathSegment
{
	public PolyQuadraticBezierSegment()
	{
	}

	public static DependencyProperty PointsProperty { get; } = PolyPoints.Register(typeof(PolyQuadraticBezierSegment));

	public PointCollection Points
	{
		get => PolyPoints.Get(this, PointsProperty);
		set => SetValue(PointsProperty, value);
	}

	/// <summary>Every two points are the control point and the end of one quadratic curve; a rest is dropped.</summary>
	internal override void AddTo(WpfMedia.PathFigure figure)
	{
		var points = Points;
		for (int i = 0; i + 1 < points.Count; i += 2)
			figure.Segments.Add(new WpfMedia.QuadraticBezierSegment(ToWpf(points[i]), ToWpf(points[i + 1])));
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		PolyPoints.Rehook(dp == PointsProperty, oldValue, newValue, ChangeRelay.Notifier(this));
		base.OnPropertyChangedCore(dp, oldValue, newValue);
	}
}

static class PolyPoints
{
	public static DependencyProperty Register(Type owner) => DependencyProperty.Register(
		"Points", typeof(PointCollection), owner, new PropertyMetadata(null!));

	public static PointCollection Get(DependencyObject owner, DependencyProperty property)
	{
		var points = (PointCollection?)owner.GetValue(property);
		if (points == null)
		{
			points = new PointCollection();
			owner.SetValue(property, points);
		}
		return points;
	}

	/// <summary>The list is replaced: the new one tells the owner (through <paramref name="notify"/>) about edits.</summary>
	public static void Rehook(bool isPoints, object? oldValue, object? newValue, Action notify)
	{
		if (!isPoints)
			return;
		if (oldValue is PointCollection old) old.Changed = null;
		if (newValue is PointCollection now) now.Changed = notify;
	}
}
