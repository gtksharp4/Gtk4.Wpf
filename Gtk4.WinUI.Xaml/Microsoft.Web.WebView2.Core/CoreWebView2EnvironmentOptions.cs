namespace Microsoft.Web.WebView2.Core;

/// <summary>
/// The options of a <see cref="CoreWebView2Environment"/>. Only the string and Boolean options are offered; they are
/// stored, and the engine uses what its browser supports (<see cref="AdditionalBrowserArguments"/> and
/// <see cref="Language"/> on Edge WebView2).
/// </summary>
public sealed class CoreWebView2EnvironmentOptions
{
	public CoreWebView2EnvironmentOptions()
	{
	}

	public string AdditionalBrowserArguments { get; set; } = string.Empty;

	public bool AllowSingleSignOnUsingOSPrimaryAccount { get; set; }

	public bool AreBrowserExtensionsEnabled { get; set; }

	public bool EnableTrackingPrevention { get; set; } = true;

	public bool ExclusiveUserDataFolderAccess { get; set; }

	public bool IsCustomCrashReportingEnabled { get; set; }

	public string Language { get; set; } = string.Empty;

	public string TargetCompatibleBrowserVersion { get; set; } = string.Empty;
}

/// <summary>
/// The options a control is created with (<c>EnsureCoreWebView2Async(environment, options)</c>); get them from
/// <see cref="CoreWebView2Environment.CreateCoreWebView2ControllerOptions"/>.
/// </summary>
public sealed class CoreWebView2ControllerOptions
{
	internal CoreWebView2ControllerOptions()
	{
	}

	public bool AllowHostInputProcessing { get; set; }

	public global::Windows.UI.Color DefaultBackgroundColor { get; set; } =
		global::Windows.UI.Color.FromArgb(255, 255, 255, 255);

	public bool IsInPrivateModeEnabled { get; set; }

	public string ProfileName { get; set; } = string.Empty;

	public string ScriptLocale { get; set; } = string.Empty;
}
