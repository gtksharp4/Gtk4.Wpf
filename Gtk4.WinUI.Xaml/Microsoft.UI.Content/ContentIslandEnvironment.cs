using global::Windows.Foundation;

namespace Microsoft.UI.Content;

/// <summary>
/// The window and display an island is shown on. For the island of a window these follow the window and the GTK
/// surface; an island that is not connected has an empty window id and display id and a scale of 1.
/// </summary>
public partial class ContentIslandEnvironment
{
	WindowId _appWindowId;
	DisplayId _displayId;
	float _displayScale = 1f;
	TypedEventHandler<ContentIslandEnvironment, ContentEnvironmentStateChangedEventArgs>? _stateChanged;

	internal ContentIslandEnvironment()
	{
	}

	public WindowId AppWindowId => _appWindowId;

	public DisplayId DisplayId => _displayId;

	/// <summary>The scale of the display the island is on (the GTK scale factor of the window).</summary>
	public float DisplayScale => _displayScale;

	public event TypedEventHandler<ContentIslandEnvironment, ContentEnvironmentStateChangedEventArgs> StateChanged
	{
		add => _stateChanged += value;
		remove => _stateChanged -= value;
	}

	internal void Update(WindowId appWindowId, DisplayId displayId, float displayScale)
	{
		bool window = appWindowId.Value != _appWindowId.Value;
		bool display = displayId.Value != _displayId.Value;
		bool scale = displayScale != _displayScale;
		if (!window && !display && !scale)
			return;
		_appWindowId = appWindowId;
		_displayId = displayId;
		_displayScale = displayScale;
		_stateChanged?.Invoke(this, new ContentEnvironmentStateChangedEventArgs(window, display, scale));
	}
}

/// <summary>The environment of a site, as the content on it sees it.</summary>
public class ContentSiteEnvironmentView
{
	readonly ContentIslandEnvironment _source;

	internal ContentSiteEnvironmentView(ContentIslandEnvironment source)
	{
		_source = source;
	}

	public WindowId AppWindowId => _source.AppWindowId;

	public DisplayId DisplayId => _source.DisplayId;

	public float DisplayScale => _source.DisplayScale;
}
