namespace Microsoft.UI.Content;

/// <summary>
/// The environment a site tells its content about: the window and display it is on and the display scale. A site that
/// sets it overrides what the island would otherwise see from its parent; <see cref="NotifySettingChanged"/> raises
/// <see cref="ContentIslandEnvironment.SettingChanged"/> on the content's side.
/// </summary>
public class ContentSiteEnvironment
{
	readonly ContentIslandEnvironment _island = new ContentIslandEnvironment();
	ContentSiteEnvironmentView? _view;
	WindowId _windowId;
	DisplayId _displayId;
	float _displayScale = 1f;

	internal ContentSiteEnvironment(ContentIslandEnvironment seed)
	{
		_windowId = seed.AppWindowId;
		_displayId = seed.DisplayId;
		_displayScale = seed.DisplayScale;
		_island.Update(_windowId, _displayId, _displayScale);
	}

	/// <summary>What the content sees.</summary>
	internal ContentIslandEnvironment Island => _island;

	/// <summary>Set by the site: runs after a value changed.</summary>
	internal global::System.Action? Changed { get; set; }

	/// <summary>Set by the site: delivers a changed setting to the content.</summary>
	internal global::System.Action<string>? SettingNotifier { get; set; }

	public WindowId AppWindowId
	{
		get => _windowId;
		set
		{
			_windowId = value;
			_island.Update(_windowId, _displayId, _displayScale);
			Changed?.Invoke();
		}
	}

	public DisplayId DisplayId
	{
		get => _displayId;
		set
		{
			_displayId = value;
			_island.Update(_windowId, _displayId, _displayScale);
			Changed?.Invoke();
		}
	}

	public float DisplayScale
	{
		get => _displayScale;
		set
		{
			_displayScale = value;
			_island.Update(_windowId, _displayId, _displayScale);
			Changed?.Invoke();
		}
	}

	public ContentSiteEnvironmentView View => _view ??= new ContentSiteEnvironmentView(_island);

	public void NotifySettingChanged(string setting) => SettingNotifier?.Invoke(setting);
}
