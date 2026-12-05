using System;

namespace System.Windows.Controls.Web.Engines;

/// <summary>The WKWebView engine; replaced by the real one in its own lane.</summary>
internal static class WKWebViewEngine
{
	internal static WebViewEngineResult Create(WebViewEngineOptions options) =>
		WebViewEngineResult.Unavailable(WebViewEngines.NotImplemented("WKWebView"));

	internal static WebViewEngineAvailability Probe() =>
		new(false, WebViewEngines.NotImplemented("WKWebView"), string.Empty);
}
