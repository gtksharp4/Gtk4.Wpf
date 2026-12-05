using System;

namespace System.Windows.Controls.Web.Engines;

/// <summary>The Edge WebView2 engine; replaced by the real one in its own lane.</summary>
internal static class EdgeWebViewEngine
{
	internal static WebViewEngineResult Create(WebViewEngineOptions options) =>
		WebViewEngineResult.Unavailable(WebViewEngines.NotImplemented("Edge WebView2"));

	internal static WebViewEngineAvailability Probe() =>
		new(false, WebViewEngines.NotImplemented("Edge WebView2"), string.Empty);
}
