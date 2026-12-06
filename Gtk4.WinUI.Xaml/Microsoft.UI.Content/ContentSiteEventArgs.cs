namespace Microsoft.UI.Content;

/// <summary>Raised on a site when a setting of its environment changed (<c>ContentSiteEnvironment.NotifySettingChanged</c>).</summary>
public sealed class ContentEnvironmentSettingChangedEventArgs
{
	internal ContentEnvironmentSettingChangedEventArgs(string settingName)
	{
		SettingName = settingName;
	}

	public string SettingName { get; }
}

/// <summary>What the content asked its site for since the last notification.</summary>
public sealed class ContentSiteRequestedStateChangedEventArgs
{
	internal ContentSiteRequestedStateChangedEventArgs(bool didRequestedSizeChange)
	{
		DidRequestedSizeChange = didRequestedSizeChange;
	}

	public bool DidRequestedSizeChange { get; }
}

/// <summary>
/// The island asks its handlers for the automation provider it offers its site; a handler sets
/// <see cref="AutomationProvider"/> and <see cref="Handled"/>.
/// </summary>
public sealed class ContentIslandAutomationProviderRequestedEventArgs
{
	internal ContentIslandAutomationProviderRequestedEventArgs()
	{
	}

	public object AutomationProvider { get; set; } = null!;

	public bool Handled { get; set; }
}

/// <summary>
/// The island asks the site for the provider of its parent, siblings or fragment root; a handler sets
/// <see cref="AutomationProvider"/> and <see cref="Handled"/>.
/// </summary>
public sealed class ContentSiteAutomationProviderRequestedEventArgs
{
	internal ContentSiteAutomationProviderRequestedEventArgs()
	{
	}

	public object AutomationProvider { get; set; } = null!;

	public bool Handled { get; set; }
}
