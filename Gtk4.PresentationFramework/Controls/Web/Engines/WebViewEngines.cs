using System;
using System.Threading.Tasks;

namespace System.Windows.Controls.Web.Engines;

/// <summary>The outcome of creating an engine: the engine, or why there is none.</summary>
internal sealed class WebViewEngineResult
{
	WebViewEngineResult(IWebViewEngine? engine, string reason, Exception? error)
	{
		Engine = engine;
		Reason = reason;
		Error = error;
	}

	public IWebViewEngine? Engine { get; }

	public bool IsAvailable => Engine != null;

	/// <summary>Why no engine exists; empty when one does.</summary>
	public string Reason { get; }

	public Exception? Error { get; }

	public static WebViewEngineResult Available(IWebViewEngine engine) => new(engine, string.Empty, null);

	public static WebViewEngineResult Unavailable(string reason, Exception? error = null) => new(null, reason, error);
}

/// <summary>Whether an engine can be created here, and its version; never throws.</summary>
internal readonly struct WebViewEngineAvailability
{
	public WebViewEngineAvailability(bool isAvailable, string reason, string browserVersion)
	{
		IsAvailable = isAvailable;
		Reason = reason;
		BrowserVersion = browserVersion;
	}

	public bool IsAvailable { get; }

	public string Reason { get; }

	/// <summary>The installed browser's version, or empty.</summary>
	public string BrowserVersion { get; }
}

/// <summary>Picks the browser engine of the operating system: WebView2, WebKitGTK or WKWebView.</summary>
internal static class WebViewEngines
{
	/// <summary>Replaces the OS engines (tests); <c>null</c> restores them.</summary>
	internal static Func<WebViewEngineOptions, Task<WebViewEngineResult>>? Factory { get; set; }

	/// <summary>Replaces the availability probe together with <see cref="Factory"/>.</summary>
	internal static Func<WebViewEngineAvailability>? ProbeOverride { get; set; }

	/// <summary>
	/// Creates the engine of this OS, or says why there is none. Never throws. The task of a real engine completes on
	/// the GTK/UI thread: the element continues on whatever thread completes it, and no synchronization context exists.
	/// </summary>
	public static async Task<WebViewEngineResult> CreateAsync(WebViewEngineOptions options)
	{
		try
		{
			var factory = Factory;
			return await (factory != null ? factory(options) : CreateForOs(options)).ConfigureAwait(true);
		}
		catch (Exception e)
		{
			return WebViewEngineResult.Unavailable(e.Message, e);
		}
	}

	/// <summary>Checks whether an engine exists without creating one. Never throws.</summary>
	public static WebViewEngineAvailability Probe()
	{
		try
		{
			var probe = ProbeOverride;
			if (probe != null)
				return probe();
			return ProbeForOs();
		}
		catch (Exception e)
		{
			return new WebViewEngineAvailability(false, e.Message, string.Empty);
		}
	}

	// Each OS lane adds its one line here.
	static Task<WebViewEngineResult> CreateForOs(WebViewEngineOptions options)
	{
		if (OperatingSystem.IsWindows())
			return Task.FromResult(NoEngine("Edge WebView2"));
		if (OperatingSystem.IsLinux())
			return Task.FromResult(NoEngine("WebKitGTK"));
		if (OperatingSystem.IsMacOS())
			return Task.FromResult(NoEngine("WKWebView"));
		return Task.FromResult(NoEngine("any browser engine"));
	}

	static WebViewEngineAvailability ProbeForOs()
	{
		if (OperatingSystem.IsWindows())
			return Unavailable("Edge WebView2");
		if (OperatingSystem.IsLinux())
			return Unavailable("WebKitGTK");
		if (OperatingSystem.IsMacOS())
			return Unavailable("WKWebView");
		return Unavailable("any browser engine");
	}

	static WebViewEngineResult NoEngine(string engine) => WebViewEngineResult.Unavailable(Reason(engine));

	static WebViewEngineAvailability Unavailable(string engine) =>
		new(false, Reason(engine), string.Empty);

	static string Reason(string engine) => "No browser engine is available: the " + engine + " engine is not implemented yet.";
}
