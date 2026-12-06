using System;
using System.Collections;
using System.Collections.Generic;
using Windows.Foundation;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// A shape of a path. The geometry is a snapshot when a <see cref="Shapes.Path"/> takes it: later property changes
/// of the geometry reach the path only through <see cref="Shapes.Path.Data"/> being set again.
/// </summary>
public class Geometry : DependencyObject
{
	internal Geometry()
	{
	}

	public Rect Bounds
	{
		get
		{
			var b = CreatePeerGeometry().Bounds;
			return b.IsEmpty ? new Rect(0, 0, 0, 0) : new Rect(b.X, b.Y, b.Width, b.Height);
		}
	}

	internal virtual WpfMedia.Geometry CreatePeerGeometry() => WpfMedia.Geometry.Empty;

	/// <summary>Parses the path mini-language ("M 0,0 L 10,10 Z", with an optional leading F0 or F1).</summary>
	internal static Geometry Parse(string text) => new PathGeometry { Data = text };
}

public sealed class PathGeometry : Geometry
{
	public PathGeometry()
	{
	}

	public static DependencyProperty FillRuleProperty { get; } = DependencyProperty.Register(
		nameof(FillRule), typeof(FillRule), typeof(PathGeometry), new PropertyMetadata(FillRule.EvenOdd));

	public FillRule FillRule
	{
		get => (FillRule)GetValue(FillRuleProperty);
		set => SetValue(FillRuleProperty, value);
	}

	/// <summary>The mini-language text this geometry was parsed from.</summary>
	internal string? Data { get; set; }

	internal override WpfMedia.Geometry CreatePeerGeometry()
	{
		var geometry = WpfMedia.Geometry.Parse(Data ?? string.Empty);
		if (Data != null && !HasFillRuleCommand(Data) && geometry is WpfMedia.PathGeometry path)
			path.FillRule = FillRule == FillRule.Nonzero ? global::System.Windows.Shapes.FillRule.Nonzero : global::System.Windows.Shapes.FillRule.EvenOdd;
		return geometry;
	}

	static bool HasFillRuleCommand(string data)
	{
		var t = data.TrimStart();
		return t.Length > 1 && (t[0] == 'F' || t[0] == 'f') && (t[1] == '0' || t[1] == '1');
	}
}

public sealed class EllipseGeometry : Geometry
{
	public EllipseGeometry()
	{
	}

	public static DependencyProperty CenterProperty { get; } = DependencyProperty.Register(
		nameof(Center), typeof(Point), typeof(EllipseGeometry), new PropertyMetadata(default(Point)));

	public static DependencyProperty RadiusXProperty { get; } = DependencyProperty.Register(
		nameof(RadiusX), typeof(double), typeof(EllipseGeometry), new PropertyMetadata(0.0));

	public static DependencyProperty RadiusYProperty { get; } = DependencyProperty.Register(
		nameof(RadiusY), typeof(double), typeof(EllipseGeometry), new PropertyMetadata(0.0));

	public Point Center
	{
		get => (Point)GetValue(CenterProperty);
		set => SetValue(CenterProperty, value);
	}

	public double RadiusX
	{
		get => (double)GetValue(RadiusXProperty);
		set => SetValue(RadiusXProperty, value);
	}

	public double RadiusY
	{
		get => (double)GetValue(RadiusYProperty);
		set => SetValue(RadiusYProperty, value);
	}

	internal override WpfMedia.Geometry CreatePeerGeometry() =>
		new WpfMedia.EllipseGeometry(new global::System.Windows.Point(Center.X, Center.Y), RadiusX, RadiusY);
}

public sealed class RectangleGeometry : Geometry
{
	public RectangleGeometry()
	{
	}

	public static DependencyProperty RectProperty { get; } = DependencyProperty.Register(
		nameof(Rect), typeof(Rect), typeof(RectangleGeometry), new PropertyMetadata(default(Rect)));

	public Rect Rect
	{
		get => (Rect)GetValue(RectProperty);
		set => SetValue(RectProperty, value);
	}

	internal override WpfMedia.Geometry CreatePeerGeometry() =>
		new WpfMedia.RectangleGeometry(new global::System.Windows.Rect(Rect.X, Rect.Y, Rect.Width, Rect.Height));
}

public sealed class LineGeometry : Geometry
{
	public LineGeometry()
	{
	}

	public static DependencyProperty EndPointProperty { get; } = DependencyProperty.Register(
		nameof(EndPoint), typeof(Point), typeof(LineGeometry), new PropertyMetadata(default(Point)));

	public static DependencyProperty StartPointProperty { get; } = DependencyProperty.Register(
		nameof(StartPoint), typeof(Point), typeof(LineGeometry), new PropertyMetadata(default(Point)));

	public Point EndPoint
	{
		get => (Point)GetValue(EndPointProperty);
		set => SetValue(EndPointProperty, value);
	}

	public Point StartPoint
	{
		get => (Point)GetValue(StartPointProperty);
		set => SetValue(StartPointProperty, value);
	}

	internal override WpfMedia.Geometry CreatePeerGeometry() => new WpfMedia.LineGeometry(
		new global::System.Windows.Point(StartPoint.X, StartPoint.Y), new global::System.Windows.Point(EndPoint.X, EndPoint.Y));
}

public sealed class PointCollection : IList<Point>
{
	readonly HookedList<Point> _list;

	public PointCollection()
	{
		_list = new HookedList<Point>((i, p) => Changed?.Invoke(), (i, p) => Changed?.Invoke());
	}

	internal Action? Changed { get; set; }

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	public Point this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(Point item) => _list.Add(item);

	public void Insert(int index, Point item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(Point item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(Point item) => _list.IndexOf(item);

	public bool Contains(Point item) => _list.Contains(item);

	public void CopyTo(Point[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public IEnumerator<Point> GetEnumerator() => _list.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class DoubleCollection : IList<double>
{
	readonly HookedList<double> _list;

	public DoubleCollection()
	{
		_list = new HookedList<double>((i, p) => Changed?.Invoke(), (i, p) => Changed?.Invoke());
	}

	internal Action? Changed { get; set; }

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	public double this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(double item) => _list.Add(item);

	public void Insert(int index, double item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(double item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(double item) => _list.IndexOf(item);

	public bool Contains(double item) => _list.Contains(item);

	public void CopyTo(double[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public IEnumerator<double> GetEnumerator() => _list.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
