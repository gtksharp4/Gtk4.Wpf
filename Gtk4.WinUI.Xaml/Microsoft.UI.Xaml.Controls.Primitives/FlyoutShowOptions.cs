using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public sealed class FlyoutShowOptions
{
	public FlyoutShowOptions()
	{
	}

	public Point? Position { get; set; }

	public Rect? ExclusionRect { get; set; }

	public FlyoutPlacementMode Placement { get; set; } = FlyoutPlacementMode.Auto;

	public FlyoutShowMode ShowMode { get; set; } = FlyoutShowMode.Auto;
}

public sealed class FlyoutBaseClosingEventArgs
{
	internal FlyoutBaseClosingEventArgs()
	{
	}

	public bool Cancel { get; set; }
}
