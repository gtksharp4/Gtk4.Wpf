using Windows.Foundation;

namespace Microsoft.UI.Xaml.Input;

public delegate void TappedEventHandler(object sender, TappedRoutedEventArgs e);

public sealed class TappedRoutedEventArgs : RoutedEventArgs
{
	public TappedRoutedEventArgs()
	{
	}

	public bool Handled { get; set; }

	internal System.Windows.Input.MouseEventArgs? Source { get; set; }

	public Point GetPosition(UIElement relativeTo)
	{
		if (Source == null || relativeTo == null)
			return default;
		var p = Source.GetPosition(relativeTo.Peer);
		return new Point(p.X, p.Y);
	}
}
