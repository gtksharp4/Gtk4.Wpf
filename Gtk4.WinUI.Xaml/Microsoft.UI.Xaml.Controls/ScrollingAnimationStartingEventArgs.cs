using System.Numerics;
using Microsoft.UI.Composition;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Raised for a scroll or zoom whose animation mode is Enabled. The layer moves the view at once, so a handler sees
/// the positions and a default <see cref="CompositionAnimation"/>, and replacing <see cref="Animation"/> does not change
/// how the view moves.
/// </summary>
public sealed class ScrollingScrollAnimationStartingEventArgs
{
	internal ScrollingScrollAnimationStartingEventArgs(
		CompositionAnimation animation, int correlationId, Vector2 startPosition, Vector2 endPosition)
	{
		Animation = animation;
		CorrelationId = correlationId;
		StartPosition = startPosition;
		EndPosition = endPosition;
	}

	public CompositionAnimation Animation { get; set; }

	public int CorrelationId { get; }

	public Vector2 EndPosition { get; }

	public Vector2 StartPosition { get; }
}

/// <inheritdoc cref="ScrollingScrollAnimationStartingEventArgs"/>
public sealed class ScrollingZoomAnimationStartingEventArgs
{
	internal ScrollingZoomAnimationStartingEventArgs(CompositionAnimation animation, Vector2 centerPoint,
		int correlationId, float startZoomFactor, float endZoomFactor)
	{
		Animation = animation;
		CenterPoint = centerPoint;
		CorrelationId = correlationId;
		StartZoomFactor = startZoomFactor;
		EndZoomFactor = endZoomFactor;
	}

	public CompositionAnimation Animation { get; set; }

	public Vector2 CenterPoint { get; }

	public int CorrelationId { get; }

	public float EndZoomFactor { get; }

	public float StartZoomFactor { get; }
}
