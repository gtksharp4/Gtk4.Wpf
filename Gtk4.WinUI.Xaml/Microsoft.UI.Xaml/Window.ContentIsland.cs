namespace Microsoft.UI.Xaml;

public partial class Window
{
	/// <summary>Whether the window was closed.</summary>
	internal bool IsClosedWindow => _closed;

	/// <summary>The GTK scale factor of the window surface: device pixels per device-independent pixel.</summary>
	internal float DisplayScale => (float)global::System.Windows.Media.VisualTreeHelper.GetDpi(_peer).PixelsPerDip;
}
