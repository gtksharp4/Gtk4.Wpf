using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Media;

/// <summary>Maps points and rectangles between two coordinate spaces.</summary>
public class GeneralTransform : DependencyObject
{
	protected GeneralTransform()
	{
	}

	/// <summary>The transform in the other direction, or null when this one cannot be inverted.</summary>
	public GeneralTransform Inverse => InverseCore;

	protected virtual GeneralTransform InverseCore => null!;

	/// <summary>Maps <paramref name="point"/>; throws when the transform cannot map it.</summary>
	public Point TransformPoint(Point point)
	{
		if (!TryTransform(point, out var result))
			throw new InvalidOperationException("The transform cannot be applied to the point.");
		return result;
	}

	public bool TryTransform(Point inPoint, out Point outPoint) => TryTransformCore(inPoint, out outPoint);

	/// <summary>The smallest rectangle that holds the transformed <paramref name="rect"/>.</summary>
	public Rect TransformBounds(Rect rect) => TransformBoundsCore(rect);

	protected virtual bool TryTransformCore(Point inPoint, out Point outPoint)
	{
		outPoint = default;
		return false;
	}

	protected virtual Rect TransformBoundsCore(Rect rect) => Rect.Empty;
}
