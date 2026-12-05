using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;

namespace HelloWinUI;

/// <summary>
/// Uses WebView2 the way a WinUI app does: the control from Microsoft.WinUI and the core types from
/// Microsoft.Web.WebView2.Core. Under Gtk4.WinUI both namespaces must resolve to the layer's own types.
/// </summary>
static class WebViewProbe
{
    public static string Describe()
    {
        var view = new WebView2();
        CoreWebView2? core = view.CoreWebView2;
        string version = CoreWebView2Environment.GetAvailableBrowserVersionString();
        return "GTK4-WEBVIEW2 version=" + version + " core=" + (core == null ? "none" : "set");
    }
}
