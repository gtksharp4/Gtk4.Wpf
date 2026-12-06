using System;
using System.Numerics;
using Wpf = global::System.Windows;
using WpfMedia = global::System.Windows.Media;

namespace Microsoft.UI.Composition;

/// <summary>Animates a Vector4 property (such as a vector of a property set) through key frames.</summary>
public sealed class Vector4KeyFrameAnimation : KeyFrameAnimation
{
	internal override Type ValueType => typeof(Vector4);

	internal Vector4KeyFrameAnimation(Compositor compositor) : base(compositor)
	{
	}

	public void InsertKeyFrame(float normalizedProgressKey, Vector4 value) =>
		InsertValue(normalizedProgressKey, value, null);

	public void InsertKeyFrame(float normalizedProgressKey, Vector4 value, CompositionEasingFunction easingFunction) =>
		InsertValue(normalizedProgressKey, value, easingFunction);
}

/// <summary>Animates a Quaternion property (such as <see cref="Visual.Orientation"/>); frames blend by slerp.</summary>
public sealed class QuaternionKeyFrameAnimation : KeyFrameAnimation
{
	internal override Type ValueType => typeof(Quaternion);

	internal QuaternionKeyFrameAnimation(Compositor compositor) : base(compositor)
	{
	}

	public void InsertKeyFrame(float normalizedProgressKey, Quaternion value) =>
		InsertValue(normalizedProgressKey, value, null);

	public void InsertKeyFrame(float normalizedProgressKey, Quaternion value, CompositionEasingFunction easingFunction) =>
		InsertValue(normalizedProgressKey, value, easingFunction);
}

/// <summary>
/// Animates the <see cref="CompositionPathGeometry.Path"/> of a path geometry: between two key frames the points of
/// the paths blend. Paths blend only when they have the same figures, closing flags and segment kinds (line, Bezier,
/// quadratic Bezier or arc segments); otherwise the earlier path holds until the next key frame is reached. Only paths
/// of the layer's own geometry sources (see <see cref="CompositionPath"/>) can blend.
/// </summary>
public sealed class PathKeyFrameAnimation : KeyFrameAnimation
{
	internal override Type ValueType => typeof(CompositionPath);

	internal PathKeyFrameAnimation(Compositor compositor) : base(compositor)
	{
	}

	public void InsertKeyFrame(float normalizedProgressKey, CompositionPath path)
	{
		if (path == null)
			throw new ArgumentNullException(nameof(path));
		InsertValue(normalizedProgressKey, path, null);
	}

	public void InsertKeyFrame(float normalizedProgressKey, CompositionPath path,
		CompositionEasingFunction easingFunction)
	{
		if (path == null)
			throw new ArgumentNullException(nameof(path));
		InsertValue(normalizedProgressKey, path, easingFunction);
	}
}

public sealed partial class Compositor
{
	public Vector4KeyFrameAnimation CreateVector4KeyFrameAnimation() => new Vector4KeyFrameAnimation(this);

	public QuaternionKeyFrameAnimation CreateQuaternionKeyFrameAnimation() => new QuaternionKeyFrameAnimation(this);

	public PathKeyFrameAnimation CreatePathKeyFrameAnimation() => new PathKeyFrameAnimation(this);
}

/// <summary>Blends two paths made of the same figures and segment kinds.</summary>
static class PathMorph
{
	public static CompositionPath Lerp(CompositionPath from, CompositionPath to, float t)
	{
		if (t <= 0f)
			return from;
		if (t >= 1f)
			return to;
		if (from.PeerGeometry is WpfMedia.PathGeometry a && to.PeerGeometry is WpfMedia.PathGeometry b
			&& Blend(a, b, t) is { } blended)
			return new CompositionPath(new PeerGeometrySource(blended));
		return from;
	}

	static WpfMedia.PathGeometry? Blend(WpfMedia.PathGeometry a, WpfMedia.PathGeometry b, float t)
	{
		if (a.Figures.Count != b.Figures.Count)
			return null;
		var result = new WpfMedia.PathGeometry { FillRule = a.FillRule };
		for (int i = 0; i < a.Figures.Count; i++)
		{
			var fa = a.Figures[i];
			var fb = b.Figures[i];
			if (fa.IsClosed != fb.IsClosed || fa.Segments.Count != fb.Segments.Count)
				return null;
			var figure = new WpfMedia.PathFigure
			{
				StartPoint = Mix(fa.StartPoint, fb.StartPoint, t),
				IsClosed = fa.IsClosed,
				IsFilled = fa.IsFilled,
			};
			for (int s = 0; s < fa.Segments.Count; s++)
			{
				var segment = BlendSegment(fa.Segments[s], fb.Segments[s], t);
				if (segment == null)
					return null;
				figure.Segments.Add(segment);
			}
			result.Figures.Add(figure);
		}
		return result;
	}

	static WpfMedia.PathSegment? BlendSegment(WpfMedia.PathSegment a, WpfMedia.PathSegment b, float t)
	{
		switch (a)
		{
			case WpfMedia.LineSegment la when b is WpfMedia.LineSegment lb:
				return new WpfMedia.LineSegment(Mix(la.Point, lb.Point, t), la.IsStroked);
			case WpfMedia.BezierSegment ba when b is WpfMedia.BezierSegment bb:
				return new WpfMedia.BezierSegment
				{
					Point1 = Mix(ba.Point1, bb.Point1, t),
					Point2 = Mix(ba.Point2, bb.Point2, t),
					Point3 = Mix(ba.Point3, bb.Point3, t),
					IsStroked = ba.IsStroked,
				};
			case WpfMedia.QuadraticBezierSegment qa when b is WpfMedia.QuadraticBezierSegment qb:
				return new WpfMedia.QuadraticBezierSegment
				{
					Point1 = Mix(qa.Point1, qb.Point1, t),
					Point2 = Mix(qa.Point2, qb.Point2, t),
					IsStroked = qa.IsStroked,
				};
			case WpfMedia.ArcSegment aa when b is WpfMedia.ArcSegment ab:
				var late = t >= 0.5f ? ab : aa;
				return new WpfMedia.ArcSegment
				{
					Point = Mix(aa.Point, ab.Point, t),
					Size = new Wpf.Size(aa.Size.Width + (ab.Size.Width - aa.Size.Width) * t,
						aa.Size.Height + (ab.Size.Height - aa.Size.Height) * t),
					RotationAngle = aa.RotationAngle + (ab.RotationAngle - aa.RotationAngle) * t,
					IsLargeArc = late.IsLargeArc,
					SweepDirection = late.SweepDirection,
					IsStroked = aa.IsStroked,
				};
			default:
				return null;
		}
	}

	static Wpf.Point Mix(Wpf.Point a, Wpf.Point b, float t) => new Wpf.Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
}
