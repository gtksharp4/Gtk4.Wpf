using System;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

public sealed partial class PointerPointProperties
{
	/// <summary>The properties of the mouse now, from the engine's tracked button state.</summary>
	internal static PointerPointProperties OfMouseNow() => new PointerPointProperties(
		WpfInput.Mouse.LeftButton == WpfInput.MouseButtonState.Pressed,
		WpfInput.Mouse.RightButton == WpfInput.MouseButtonState.Pressed,
		WpfInput.Mouse.MiddleButton == WpfInput.MouseButtonState.Pressed,
		WpfInput.Mouse.XButton1 == WpfInput.MouseButtonState.Pressed,
		WpfInput.Mouse.XButton2 == WpfInput.MouseButtonState.Pressed);
}

public sealed partial class PointerPoint
{
	/// <summary>The pointer id of the mouse: the only pointer the layer has.</summary>
	internal const uint MousePointerId = 1;

	/// <summary>
	/// The mouse now: its position in the window the pointer was last over (device-independent pixels from the
	/// window's top-left corner), and its buttons. The layer has no other pointer, so any id but 1 throws
	/// <see cref="ArgumentException"/>; before the pointer has moved over a window the position is the origin.
	/// </summary>
	public static PointerPoint GetCurrentPoint(uint pointerId)
	{
		if (pointerId != MousePointerId)
			throw new ArgumentException("There is no pointer with this id.", nameof(pointerId));
		var properties = PointerPointProperties.OfMouseNow();
		var position = default(Point);
		if (WpfInput.Mouse._lastPositionSource is { } source && Wpf.Window.GetWindow(source) is { } window)
		{
			var p = WpfInput.Mouse.GetPosition(window);
			position = new Point(p.X, p.Y);
		}
		return new PointerPoint(position, properties, properties.IsLeftButtonPressed || properties.IsRightButtonPressed
			|| properties.IsMiddleButtonPressed, 0);
	}

	/// <summary>
	/// The point with its position run through <paramref name="transform"/>; the same position when the transform fails.
	/// </summary>
	public PointerPoint GetTransformedPoint(IPointerPointTransform transform)
	{
		if (transform == null)
			throw new ArgumentNullException(nameof(transform));
		var position = transform.TryTransform(Position, out var moved) ? moved : Position;
		return new PointerPoint(position, Properties, IsInContact, FrameId);
	}
}
