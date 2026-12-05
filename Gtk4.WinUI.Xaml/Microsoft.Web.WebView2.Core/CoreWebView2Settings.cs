using System;
using System.Windows.Controls.Web.Engines;

namespace Microsoft.Web.WebView2.Core;

/// <summary>
/// The settings of a <see cref="CoreWebView2"/>; a change applies at once. Only the settings listed here exist: the
/// others of the real class (host objects, autofill, swipe navigation, PDF toolbar, ...) are not offered.
/// </summary>
public sealed class CoreWebView2Settings
{
	readonly Action _changed;
	WebViewEngineSettings _settings = new WebViewEngineSettings();

	internal CoreWebView2Settings(Action changed)
	{
		_changed = changed;
	}

	internal WebViewEngineSettings Snapshot => _settings;

	public bool IsScriptEnabled
	{
		get => _settings.IsScriptEnabled;
		set => Update(_settings with { IsScriptEnabled = value });
	}

	public bool IsWebMessageEnabled
	{
		get => _settings.IsWebMessageEnabled;
		set => Update(_settings with { IsWebMessageEnabled = value });
	}

	public bool AreDefaultContextMenusEnabled
	{
		get => _settings.AreDefaultContextMenusEnabled;
		set => Update(_settings with { AreDefaultContextMenusEnabled = value });
	}

	public bool AreDevToolsEnabled
	{
		get => _settings.AreDevToolsEnabled;
		set => Update(_settings with { AreDevToolsEnabled = value });
	}

	public bool IsZoomControlEnabled
	{
		get => _settings.IsZoomControlEnabled;
		set => Update(_settings with { IsZoomControlEnabled = value });
	}

	public bool AreDefaultScriptDialogsEnabled
	{
		get => _settings.AreDefaultScriptDialogsEnabled;
		set => Update(_settings with { AreDefaultScriptDialogsEnabled = value });
	}

	/// <summary>The user agent to send; empty (the default) keeps the engine's own.</summary>
	public string UserAgent
	{
		get => _settings.UserAgent;
		set => Update(_settings with { UserAgent = value ?? string.Empty });
	}

	void Update(WebViewEngineSettings settings)
	{
		_settings = settings;
		_changed();
	}
}
