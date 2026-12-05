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
	internal static Func<WebViewEngineOptions, WebViewEngineResult>? Factory { get; set; }

	/// <summary>Replaces the availability probe together with <see cref="Factory"/>.</summary>
	internal static Func<WebViewEngineAvailability>? ProbeOverride { get; set; }

	/// <summary>
	/// Creates the engine of this OS, or says why there is none. Never throws. The engine is not usable until its
	/// <see cref="IWebViewEngine.InitializeAsync"/> completed (after its widget is hosted in a shown window).
	/// </summary>
	public static WebViewEngineResult Create(WebViewEngineOptions options)
	{
		try
		{
			var factory = Factory;
			return factory != null ? factory(options) : CreateForOs(options);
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

	static WebViewEngineResult CreateForOs(WebViewEngineOptions options)
	{
		if (OperatingSystem.IsWindows())
			return EdgeWebViewEngine.Create(options);
		if (OperatingSystem.IsLinux())
			return WebKitGtkEngine.Create(options);
		if (OperatingSystem.IsMacOS())
			return WKWebViewEngine.Create(options);
		return WebViewEngineResult.Unavailable(NotImplemented("any browser engine"));
	}

	static WebViewEngineAvailability ProbeForOs()
	{
		if (OperatingSystem.IsWindows())
			return EdgeWebViewEngine.Probe();
		if (OperatingSystem.IsLinux())
			return WebKitGtkEngine.Probe();
		if (OperatingSystem.IsMacOS())
			return WKWebViewEngine.Probe();
		return new WebViewEngineAvailability(false, NotImplemented("any browser engine"), string.Empty);
	}

	internal static string NotImplemented(string engine) =>
		"No browser engine is available: the " + engine + " engine is not implemented yet.";
}
