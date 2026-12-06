using Microsoft.UI.Input;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Input;

public delegate void TappedEventHandler(object sender, TappedRoutedEventArgs e);

public delegate void DoubleTappedEventHandler(object sender, DoubleTappedRoutedEventArgs e);

public delegate void RightTappedEventHandler(object sender, RightTappedRoutedEventArgs e);

public delegate void HoldingEventHandler(object sender, HoldingRoutedEventArgs e);

/// <summary>The position of a gesture, shared by the four gesture argument types.</summary>
static class GesturePosition
{
	public static Point Of(global::System.Windows.Input.MouseEventArgs? source, UIElement? relativeTo)
	{
		if (source == null || relativeTo == null)
			return default;
		var p = source.GetPosition(relativeTo.Peer);
		return new Point(p.X, p.Y);
	}
}

public sealed class TappedRoutedEventArgs : RoutedEventArgs
{
	public TappedRoutedEventArgs()
	{
	}

	public bool Handled { get; set; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	internal global::System.Windows.Input.MouseEventArgs? Source { get; set; }

	public Point GetPosition(UIElement relativeTo) => GesturePosition.Of(Source, relativeTo);
}

public sealed class DoubleTappedRoutedEventArgs : RoutedEventArgs
{
	public DoubleTappedRoutedEventArgs()
	{
	}

	public bool Handled { get; set; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	internal global::System.Windows.Input.MouseEventArgs? Source { get; set; }

	public Point GetPosition(UIElement relativeTo) => GesturePosition.Of(Source, relativeTo);
}

public sealed class RightTappedRoutedEventArgs : RoutedEventArgs
{
	public RightTappedRoutedEventArgs()
	{
	}

	public bool Handled { get; set; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	internal global::System.Windows.Input.MouseEventArgs? Source { get; set; }

	public Point GetPosition(UIElement relativeTo) => GesturePosition.Of(Source, relativeTo);
}

/// <summary>Holding is a touch and pen gesture; a mouse never raises it, so nothing in the layer does.</summary>
public sealed class HoldingRoutedEventArgs : RoutedEventArgs
{
	public HoldingRoutedEventArgs()
	{
	}

	public bool Handled { get; set; }

	public HoldingState HoldingState => HoldingState.Started;

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Touch;

	internal global::System.Windows.Input.MouseEventArgs? Source { get; set; }

	public Point GetPosition(UIElement relativeTo) => GesturePosition.Of(Source, relativeTo);
}
