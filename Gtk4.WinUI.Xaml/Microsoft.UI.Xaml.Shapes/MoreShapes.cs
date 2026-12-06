using System;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfS = System.Windows.Shapes;

namespace Microsoft.UI.Xaml.Shapes;

public sealed class Ellipse : Shape
{
	public Ellipse()
	{
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfS.Ellipse();
}

public sealed class Line : Shape
{
	public Line()
	{
	}

	public static DependencyProperty X1Property { get; } = DependencyProperty.Register(
		nameof(X1), typeof(double), typeof(Line), new PropertyMetadata(0.0));

	public static DependencyProperty X2Property { get; } = DependencyProperty.Register(
		nameof(X2), typeof(double), typeof(Line), new PropertyMetadata(0.0));

	public static DependencyProperty Y1Property { get; } = DependencyProperty.Register(
		nameof(Y1), typeof(double), typeof(Line), new PropertyMetadata(0.0));

	public static DependencyProperty Y2Property { get; } = DependencyProperty.Register(
		nameof(Y2), typeof(double), typeof(Line), new PropertyMetadata(0.0));

	public double X1
	{
		get => (double)GetValue(X1Property);
		set => SetValue(X1Property, value);
	}

	public double X2
	{
		get => (double)GetValue(X2Property);
		set => SetValue(X2Property, value);
	}

	public double Y1
	{
		get => (double)GetValue(Y1Property);
		set => SetValue(Y1Property, value);
	}

	public double Y2
	{
		get => (double)GetValue(Y2Property);
		set => SetValue(Y2Property, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfS.Line();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		var peer = (WpfS.Line)Peer;
		if (dp == X1Property) peer.X1 = (double)value!;
		else if (dp == X2Property) peer.X2 = (double)value!;
		else if (dp == Y1Property) peer.Y1 = (double)value!;
		else if (dp == Y2Property) peer.Y2 = (double)value!;
	}
}

/// <summary>Takes the points and fill rule of a Polygon or Polyline, which have the same members.</summary>
static class PolyPeer
{
	public static void Apply(Wpf.FrameworkElement peer, PointCollection? points)
	{
		var wpf = new global::System.Windows.Shapes.PointCollection();
		if (points != null)
			foreach (var p in points)
				wpf.Add(new Wpf.Point(p.X, p.Y));
		if (peer is WpfS.Polygon polygon) polygon.Points = wpf;
		else ((WpfS.Polyline)peer).Points = wpf;
	}

	public static void ApplyFillRule(Wpf.FrameworkElement peer, FillRule rule)
	{
		var wpf = rule == FillRule.Nonzero ? global::System.Windows.Shapes.FillRule.Nonzero : global::System.Windows.Shapes.FillRule.EvenOdd;
		if (peer is WpfS.Polygon polygon) polygon.FillRule = wpf;
		else ((WpfS.Polyline)peer).FillRule = wpf;
	}
}

public sealed class Polygon : Shape
{
	public Polygon()
	{
	}

	public static DependencyProperty FillRuleProperty { get; } = DependencyProperty.Register(
		nameof(FillRule), typeof(FillRule), typeof(Polygon), new PropertyMetadata(FillRule.EvenOdd));

	public static DependencyProperty PointsProperty { get; } = DependencyProperty.Register(
		nameof(Points), typeof(PointCollection), typeof(Polygon), new PropertyMetadata(null!));

	public FillRule FillRule
	{
		get => (FillRule)GetValue(FillRuleProperty);
		set => SetValue(FillRuleProperty, value);
	}

	public PointCollection Points
	{
		get
		{
			var points = (PointCollection?)GetValue(PointsProperty);
			if (points == null)
			{
				points = new PointCollection();
				SetValue(PointsProperty, points);
			}
			return points;
		}
		set => SetValue(PointsProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfS.Polygon();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == FillRuleProperty) PolyPeer.ApplyFillRule(Peer, (FillRule)value!);
		else if (dp == PointsProperty)
		{
			var points = (PointCollection?)value;
			if (points != null) points.Changed = () => PolyPeer.Apply(Peer, points);
			PolyPeer.Apply(Peer, points);
		}
	}
}

public sealed class Polyline : Shape
{
	public Polyline()
	{
	}

	public static DependencyProperty FillRuleProperty { get; } = DependencyProperty.Register(
		nameof(FillRule), typeof(FillRule), typeof(Polyline), new PropertyMetadata(FillRule.EvenOdd));

	public static DependencyProperty PointsProperty { get; } = DependencyProperty.Register(
		nameof(Points), typeof(PointCollection), typeof(Polyline), new PropertyMetadata(null!));

	public FillRule FillRule
	{
		get => (FillRule)GetValue(FillRuleProperty);
		set => SetValue(FillRuleProperty, value);
	}

	public PointCollection Points
	{
		get
		{
			var points = (PointCollection?)GetValue(PointsProperty);
			if (points == null)
			{
				points = new PointCollection();
				SetValue(PointsProperty, points);
			}
			return points;
		}
		set => SetValue(PointsProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfS.Polyline();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == FillRuleProperty) PolyPeer.ApplyFillRule(Peer, (FillRule)value!);
		else if (dp == PointsProperty)
		{
			var points = (PointCollection?)value;
			if (points != null) points.Changed = () => PolyPeer.Apply(Peer, points);
			PolyPeer.Apply(Peer, points);
		}
	}
}

public class Path : Shape
{
	public Path()
	{
	}

	public static DependencyProperty DataProperty { get; } = DependencyProperty.Register(
		nameof(Data), typeof(Geometry), typeof(Path), new PropertyMetadata(null!));

	public Geometry Data
	{
		get => (Geometry)GetValue(DataProperty);
		set => SetValue(DataProperty, value);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfS.Path();

	Geometry? _watched;
	Action? _unwatch;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp != DataProperty)
			return;
		_unwatch?.Invoke();
		_watched = (Geometry?)value;
		_unwatch = _watched != null ? ChangeRelay.WatchWeak(_watched, this, p => p.RefreshData()) : null;
		RefreshData();
	}

	/// <summary>The geometry (or a figure, segment or transform of it) changed: the peer draws the new shape.</summary>
	void RefreshData() => ((WpfS.Path)Peer).Data = _watched?.CreatePeerGeometry()!;
}
