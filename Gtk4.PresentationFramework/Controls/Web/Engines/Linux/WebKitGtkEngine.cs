using System;

namespace System.Windows.Controls.Web.Engines;

/// <summary>The WebKitGTK engine; replaced by the real one in its own lane.</summary>
internal static class WebKitGtkEngine
{
	internal static WebViewEngineResult Create(WebViewEngineOptions options) =>
		WebViewEngineResult.Unavailable(WebViewEngines.NotImplemented("WebKitGTK"));

	internal static WebViewEngineAvailability Probe() =>
		new(false, WebViewEngines.NotImplemented("WebKitGTK"), string.Empty);
}
