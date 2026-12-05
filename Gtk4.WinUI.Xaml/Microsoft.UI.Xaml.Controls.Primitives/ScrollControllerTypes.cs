using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Input;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// A control that scrolls a <see cref="ScrollPresenter"/> from outside (a scroll bar). The presenter calls
/// <see cref="SetValues"/> and <see cref="SetIsScrollable"/> as its extent and offset change, answers the scroll
/// requests the controller raises, and calls <see cref="NotifyRequestedScrollCompleted"/> when a request is done.
/// The layer moves the view at once, so <see cref="GetScrollAnimation"/> is never called.
/// </summary>
public interface IScrollController
{
	bool CanScroll { get; }

	bool IsScrollingWithMouse { get; }

	IScrollControllerPanningInfo PanningInfo { get; }

	event TypedEventHandler<IScrollController, ScrollControllerAddScrollVelocityRequestedEventArgs>
		AddScrollVelocityRequested;

	event TypedEventHandler<IScrollController, object> CanScrollChanged;

	event TypedEventHandler<IScrollController, object> IsScrollingWithMouseChanged;

	event TypedEventHandler<IScrollController, ScrollControllerScrollByRequestedEventArgs> ScrollByRequested;

	event TypedEventHandler<IScrollController, ScrollControllerScrollToRequestedEventArgs> ScrollToRequested;

	CompositionAnimation GetScrollAnimation(
		int correlationId, Vector2 startPosition, Vector2 endPosition, CompositionAnimation defaultAnimation);

	void NotifyRequestedScrollCompleted(int correlationId);

	void SetIsScrollable(bool isScrollable);

	void SetValues(double minOffset, double maxOffset, double offset, double viewportLength);
}

/// <summary>The panning element of a scroll controller, for a controller that is panned by touch or pen.</summary>
public interface IScrollControllerPanningInfo
{
	bool IsRailEnabled { get; }

	Orientation PanOrientation { get; }

	UIElement PanningElementAncestor { get; }

	event TypedEventHandler<IScrollControllerPanningInfo, object> Changed;

	event TypedEventHandler<IScrollControllerPanningInfo, ScrollControllerPanRequestedEventArgs> PanRequested;

	void SetPanningElementExpressionAnimationSources(
		CompositionPropertySet propertySet, string minOffsetPropertyName, string maxOffsetPropertyName,
		string offsetPropertyName, string multiplierPropertyName);
}

public sealed class ScrollControllerScrollToRequestedEventArgs
{
	public ScrollControllerScrollToRequestedEventArgs(double offset, ScrollingScrollOptions options)
	{
		Offset = offset;
		Options = options;
	}

	/// <summary>The id of the request, set by the presenter that answers it.</summary>
	public int CorrelationId { get; set; }

	public double Offset { get; }

	public ScrollingScrollOptions Options { get; }
}

public sealed class ScrollControllerScrollByRequestedEventArgs
{
	public ScrollControllerScrollByRequestedEventArgs(double offsetDelta, ScrollingScrollOptions options)
	{
		OffsetDelta = offsetDelta;
		Options = options;
	}

	public int CorrelationId { get; set; }

	public double OffsetDelta { get; }

	public ScrollingScrollOptions Options { get; }
}

public sealed class ScrollControllerAddScrollVelocityRequestedEventArgs
{
	public ScrollControllerAddScrollVelocityRequestedEventArgs(float offsetVelocity, float? inertiaDecayRate)
	{
		OffsetVelocity = offsetVelocity;
		InertiaDecayRate = inertiaDecayRate;
	}

	public int CorrelationId { get; set; }

	public float? InertiaDecayRate { get; }

	public float OffsetVelocity { get; }
}

public sealed class ScrollControllerPanRequestedEventArgs
{
	public ScrollControllerPanRequestedEventArgs(PointerPoint pointerPoint)
	{
		PointerPoint = pointerPoint;
	}

	public bool Handled { get; set; }

	public PointerPoint PointerPoint { get; }
}
