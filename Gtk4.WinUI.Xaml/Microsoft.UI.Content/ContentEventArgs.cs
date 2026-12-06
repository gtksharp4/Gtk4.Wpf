namespace Microsoft.UI.Content;

/// <summary>Tells which parts of the state of a <see cref="ContentIsland"/> changed.</summary>
public sealed class ContentIslandStateChangedEventArgs
{
	internal ContentIslandStateChangedEventArgs(IslandChanges changes)
	{
		Changes = changes;
	}

	internal IslandChanges Changes { get; }

	public bool DidActualSizeChange => (Changes & IslandChanges.ActualSize) != 0;

	public bool DidLayoutDirectionChange => (Changes & IslandChanges.LayoutDirection) != 0;

	public bool DidLocalToClientTransformMatrixChange => (Changes & IslandChanges.LocalToClient) != 0;

	public bool DidLocalToParentTransformMatrixChange => (Changes & IslandChanges.LocalToParent) != 0;

	public bool DidRasterizationScaleChange => (Changes & IslandChanges.RasterizationScale) != 0;

	public bool DidSiteEnabledChange => (Changes & IslandChanges.SiteEnabled) != 0;

	public bool DidSiteVisibleChange => (Changes & IslandChanges.SiteVisible) != 0;
}

/// <summary>Tells which parts of the environment of a <see cref="ContentIsland"/> changed.</summary>
public sealed class ContentEnvironmentStateChangedEventArgs
{
	internal ContentEnvironmentStateChangedEventArgs(bool appWindow, bool display, bool scale)
	{
		DidAppWindowIdChange = appWindow;
		DidDisplayIdChange = display;
		DidDisplayScaleChange = scale;
	}

	public bool DidAppWindowIdChange { get; }

	public bool DidDisplayIdChange { get; }

	public bool DidDisplayScaleChange { get; }
}

[global::System.Flags]
enum IslandChanges
{
	None = 0,
	ActualSize = 1,
	LayoutDirection = 2,
	RasterizationScale = 4,
	SiteEnabled = 8,
	SiteVisible = 16,
	LocalToClient = 32,
	LocalToParent = 64,
}
