using System;
using global::Windows.Foundation;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

/// <summary>A sub-path of a <see cref="PathGeometry"/>: a start point and the segments that follow it.</summary>
[Markup.ContentProperty(Name = "Segments")]
public sealed class PathFigure : DependencyObject
{

	public PathFigure()
	{
	}

	public static DependencyProperty IsClosedProperty { get; } = DependencyProperty.Register(
		nameof(IsClosed), typeof(bool), typeof(PathFigure), new PropertyMetadata(false));

	public static DependencyProperty IsFilledProperty { get; } = DependencyProperty.Register(
		nameof(IsFilled), typeof(bool), typeof(PathFigure), new PropertyMetadata(true));

	public static DependencyProperty SegmentsProperty { get; } = DependencyProperty.Register(
		nameof(Segments), typeof(PathSegmentCollection), typeof(PathFigure), new PropertyMetadata(null!));

	public static DependencyProperty StartPointProperty { get; } = DependencyProperty.Register(
		nameof(StartPoint), typeof(Point), typeof(PathFigure), new PropertyMetadata(default(Point)));

	public bool IsClosed
	{
		get => (bool)GetValue(IsClosedProperty);
		set => SetValue(IsClosedProperty, value);
	}

	public bool IsFilled
	{
		get => (bool)GetValue(IsFilledProperty);
		set => SetValue(IsFilledProperty, value);
	}

	public PathSegmentCollection Segments
	{
		get
		{
			var segments = (PathSegmentCollection?)GetValue(SegmentsProperty);
			if (segments == null)
			{
				segments = new PathSegmentCollection();
				SetValue(SegmentsProperty, segments);
			}
			return segments;
		}
		set => SetValue(SegmentsProperty, value);
	}

	public Point StartPoint
	{
		get => (Point)GetValue(StartPointProperty);
		set => SetValue(StartPointProperty, value);
	}

	internal override void OnPropertyChangedCore(DependencyProperty dp, object? oldValue, object? newValue)
	{
		if (dp == SegmentsProperty)
		{
			ChangeRelay.Rehook(this, oldValue, newValue);
		}
		ChangeRelay.Raise(this);
	}

	internal WpfMedia.PathFigure CreatePeer()
	{
		var figure = new WpfMedia.PathFigure
		{
			StartPoint = PathSegment.ToWpf(StartPoint), IsClosed = IsClosed, IsFilled = IsFilled,
		};
		foreach (var segment in Segments)
			segment.AddTo(figure);
		return figure;
	}

	/// <summary>The figure for a WPF figure (the path mini-language was parsed by the engine).</summary>
	internal static PathFigure FromPeer(WpfMedia.PathFigure peer)
	{
		var figure = new PathFigure
		{
			StartPoint = new Point(peer.StartPoint.X, peer.StartPoint.Y), IsClosed = peer.IsClosed,
			IsFilled = peer.IsFilled,
		};
		foreach (var segment in peer.Segments)
		{
			PathSegment? converted = segment switch
			{
				WpfMedia.LineSegment line => new LineSegment { Point = FromWpf(line.Point) },
				WpfMedia.BezierSegment bezier => new BezierSegment
				{
					Point1 = FromWpf(bezier.Point1), Point2 = FromWpf(bezier.Point2), Point3 = FromWpf(bezier.Point3),
				},
				WpfMedia.QuadraticBezierSegment quad => new QuadraticBezierSegment
				{
					Point1 = FromWpf(quad.Point1), Point2 = FromWpf(quad.Point2),
				},
				WpfMedia.ArcSegment arc => new ArcSegment
				{
					Point = FromWpf(arc.Point), Size = new Size(arc.Size.Width, arc.Size.Height),
					RotationAngle = arc.RotationAngle, IsLargeArc = arc.IsLargeArc,
					SweepDirection = arc.SweepDirection == WpfMedia.SweepDirection.Clockwise
						? SweepDirection.Clockwise : SweepDirection.Counterclockwise,
				},
				_ => null,
			};
			if (converted != null)
				figure.Segments.Add(converted);
		}
		return figure;
	}

	static Point FromWpf(global::System.Windows.Point p) => new Point(p.X, p.Y);
}
