using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// Reads back what the layout pass gave an element: the slot its parent arranged it into and the size its parent
/// offered when measuring it.
/// </summary>
public sealed class LayoutInformation
{
	LayoutInformation()
	{
	}

	/// <summary>
	/// The rectangle the parent arranged <paramref name="element"/> into (its layout slot, before the margin is taken
	/// off), in the coordinates of the parent. Empty before the first arrange.
	/// </summary>
	public static Rect GetLayoutSlot(FrameworkElement element)
	{
		global::System.ArgumentNullException.ThrowIfNull(element);
		var slot = element.Peer.ArrangeRect;
		return slot.IsEmpty || double.IsNegativeInfinity(slot.X) ? default : new Rect(slot.X, slot.Y, slot.Width, slot.Height);
	}

	/// <summary>The size the parent offered in the last measure of <paramref name="element"/>; 0 by 0 before it.</summary>
	public static Size GetAvailableSize(UIElement element)
	{
		global::System.ArgumentNullException.ThrowIfNull(element);
		var size = element.Peer.LastMeasureConstraint;
		return new Size(size.Width, size.Height);
	}

	/// <summary>
	/// The element that threw during the last layout pass. The layer reports a layout exception by throwing it from the
	/// pass itself and keeps no record of it, so this is always null.
	/// </summary>
	public static UIElement GetLayoutExceptionElement(object dispatcher) => null!;
}
