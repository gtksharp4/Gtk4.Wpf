using Microsoft.UI.Content;

namespace Microsoft.UI.Xaml;

public sealed partial class XamlRoot
{
	ContentIsland? _island;

	/// <summary>
	/// The island of the window: its size, scale, visibility and direction follow the window and the GTK surface, and
	/// it closes with the window.
	/// </summary>
	public ContentIsland ContentIsland => _island ??= ContentIsland.ForWindow(Window);

	public ContentIslandEnvironment ContentIslandEnvironment => ContentIsland.Environment;

	public ContentCoordinateConverter CoordinateConverter => ContentIsland.CoordinateConverter;
}
