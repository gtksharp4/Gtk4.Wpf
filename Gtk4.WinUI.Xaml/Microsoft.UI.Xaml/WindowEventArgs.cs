using Windows.Foundation;

namespace Microsoft.UI.Xaml;

public sealed class WindowVisibilityChangedEventArgs
{
	internal WindowVisibilityChangedEventArgs(bool visible)
	{
		Visible = visible;
	}

	public bool Handled { get; set; }

	public bool Visible { get; }
}

public sealed class WindowSizeChangedEventArgs
{
	internal WindowSizeChangedEventArgs(Size size)
	{
		Size = size;
	}

	public bool Handled { get; set; }

	public Size Size { get; }
}
