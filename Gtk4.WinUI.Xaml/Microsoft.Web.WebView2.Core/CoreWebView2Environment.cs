using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using global::Windows.Foundation;

namespace Microsoft.Web.WebView2.Core;

/// <summary>
/// The browser environment a <see cref="CoreWebView2"/> lives in. The engine is Edge WebView2 on Windows, WebKitGTK on
/// Linux and WKWebView on macOS; where none is available <see cref="CreateAsync"/> fails like the real one does when
/// the WebView2 runtime is not installed.
/// </summary>
public sealed class CoreWebView2Environment
{
	internal const int ErrorFileNotFound = unchecked((int)0x80070002);

	internal CoreWebView2Environment(
		string browserExecutableFolder, string userDataFolder, CoreWebView2EnvironmentOptions? options, string version)
	{
		BrowserExecutableFolder = browserExecutableFolder ?? string.Empty;
		UserDataFolder = userDataFolder ?? string.Empty;
		Options = options;
		BrowserVersionString = version;
	}

	internal string BrowserExecutableFolder { get; }

	internal CoreWebView2EnvironmentOptions? Options { get; }

	public string BrowserVersionString { get; }

	public string UserDataFolder { get; }

	public static IAsyncOperation<CoreWebView2Environment> CreateAsync() =>
		CreateWithOptionsAsync(string.Empty, string.Empty, null!);

	/// <exception cref="COMException">There is no browser engine (HRESULT 0x80070002, as when the runtime is missing).</exception>
	public static IAsyncOperation<CoreWebView2Environment> CreateWithOptionsAsync(
		string browserExecutableFolder, string userDataFolder, CoreWebView2EnvironmentOptions options)
	{
		var availability = WebViewEngines.Probe();
		Task<CoreWebView2Environment> task = availability.IsAvailable
			? Task.FromResult(new CoreWebView2Environment(
				browserExecutableFolder, userDataFolder, options, availability.BrowserVersion))
			: Task.FromException<CoreWebView2Environment>(RuntimeNotFound(availability.Reason, null));
		return task.AsAsyncOperation();
	}

	/// <summary>The version of the installed browser, or an empty string when there is none.</summary>
	public static string GetAvailableBrowserVersionString() => WebViewEngines.Probe().BrowserVersion;

	public static string GetAvailableBrowserVersionString(string browserExecutableFolder) =>
		GetAvailableBrowserVersionString();

	public static string GetAvailableBrowserVersionString(
		string browserExecutableFolder, CoreWebView2EnvironmentOptions options) =>
		GetAvailableBrowserVersionString();

	/// <summary>Compares two dotted version strings: negative, zero or positive.</summary>
	public static int CompareBrowserVersionString(string browserVersionString1, string browserVersionString2)
	{
		if (browserVersionString1 == null) throw new ArgumentNullException(nameof(browserVersionString1));
		if (browserVersionString2 == null) throw new ArgumentNullException(nameof(browserVersionString2));
		string[] a = browserVersionString1.Split('.');
		string[] b = browserVersionString2.Split('.');
		for (int i = 0; i < Math.Max(a.Length, b.Length); i++)
		{
			long x = i < a.Length && long.TryParse(a[i], out long px) ? px : 0;
			long y = i < b.Length && long.TryParse(b[i], out long py) ? py : 0;
			if (x != y)
				return x < y ? -1 : 1;
		}
		return 0;
	}

	public CoreWebView2ControllerOptions CreateCoreWebView2ControllerOptions() => new CoreWebView2ControllerOptions();

	internal WebViewEngineOptions ToEngineOptions(CoreWebView2ControllerOptions? controller, uint defaultBackground)
	{
		var color = controller?.DefaultBackgroundColor;
		return new WebViewEngineOptions
		{
			BrowserExecutableFolder = BrowserExecutableFolder,
			UserDataFolder = UserDataFolder,
			AdditionalBrowserArguments = Options?.AdditionalBrowserArguments ?? string.Empty,
			Language = Options?.Language ?? string.Empty,
			DefaultBackgroundColor = color.HasValue
				? ToArgb(color.Value)
				: defaultBackground,
			IsInPrivateModeEnabled = controller?.IsInPrivateModeEnabled ?? false,
			ProfileName = controller?.ProfileName ?? string.Empty,
		};
	}

	internal static uint ToArgb(global::Windows.UI.Color c) => (uint)((c.A << 24) | (c.R << 16) | (c.G << 8) | c.B);

	/// <summary>The failure of the real control when the WebView2 runtime is not installed.</summary>
	internal static COMException RuntimeNotFound(string reason, Exception? inner)
	{
		string cause = inner != null && inner.Message != reason ? " (" + inner.Message + ")" : string.Empty;
		return new COMException("The WebView2 runtime could not be found. " + reason + cause, ErrorFileNotFound);
	}
}
