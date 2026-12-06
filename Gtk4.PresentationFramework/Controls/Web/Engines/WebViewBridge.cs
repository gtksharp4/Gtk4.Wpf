namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// The <c>window.chrome.webview</c> object WebView2 provides natively, for the engines that have none (WebKitGTK,
/// WKWebView). An engine injects the result of <see cref="Build"/> as a document-created script whose host call posts
/// to its script message handler named <see cref="HandlerName"/>; to deliver a message to the page it evaluates
/// <see cref="DeliverJson"/> or <see cref="DeliverString"/>.
/// </summary>
internal static class WebViewBridge
{
	/// <summary>The name of the script message handler the page posts to.</summary>
	public const string HandlerName = "gtk4webview";

	/// <summary>
	/// Defines <c>window.chrome.webview</c>: <c>postMessage(any)</c> sends <c>JSON.stringify(data)</c> to the host;
	/// <c>addEventListener</c>/<c>removeEventListener</c> take <c>'message'</c> handlers that receive <c>{ data }</c>.
	/// <c>%POST%</c> is replaced with the engine's way of reaching the host (see <see cref="Build"/>).
	/// </summary>
	const string Template = @"(function () {
  if (window.chrome && window.chrome.webview) { return; }
  var listeners = [];
  var webview = {
    postMessage: function (data) {
      var text = JSON.stringify(data);
      if (text === undefined) { text = 'null'; }
      %POST%
    },
    addEventListener: function (type, handler) {
      if (type === 'message' && typeof handler === 'function' && listeners.indexOf(handler) < 0) { listeners.push(handler); }
    },
    removeEventListener: function (type, handler) {
      var i = listeners.indexOf(handler);
      if (type === 'message' && i >= 0) { listeners.splice(i, 1); }
    },
    __deliver: function (data) {
      var event = { data: data, type: 'message', target: webview, source: webview };
      listeners.slice().forEach(function (h) { try { h.call(webview, event); } catch (e) { setTimeout(function () { throw e; }); } });
    }
  };
  if (!window.chrome) { window.chrome = {}; }
  Object.defineProperty(window.chrome, 'webview', { value: webview, enumerable: true });
})();";

	/// <summary>The shim with <paramref name="postStatement"/> (JavaScript using the local <c>text</c>) as the host call.</summary>
	public static string Build(string postStatement) => Template.Replace("%POST%", postStatement);

	/// <summary>The script that delivers a JSON message (the parsed value becomes <c>event.data</c>).</summary>
	public static string DeliverJson(string json) =>
		"window.chrome.webview.__deliver(" + json + ");";

	/// <summary>The script that delivers a string message (<c>event.data</c> is the string).</summary>
	public static string DeliverString(string message) =>
		"window.chrome.webview.__deliver(" + QuoteJs(message) + ");";

	/// <summary>A JavaScript string literal for <paramref name="value"/>.</summary>
	public static string QuoteJs(string value)
	{
		var sb = new System.Text.StringBuilder(value.Length + 2);
		sb.Append('"');
		foreach (char c in value)
		{
			switch (c)
			{
				case '"': sb.Append("\\\""); break;
				case '\\': sb.Append("\\\\"); break;
				case '\n': sb.Append("\\n"); break;
				case '\r': sb.Append("\\r"); break;
				case '\t': sb.Append("\\t"); break;
				case '\u2028': sb.Append("\\u2028"); break;
				case '\u2029': sb.Append("\\u2029"); break;
				default:
					if (c < ' ')
						sb.Append("\\u").Append(((int)c).ToString("x4"));
					else
						sb.Append(c);
					break;
			}
		}
		return sb.Append('"').ToString();
	}
}
