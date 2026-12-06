using System;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using global::Windows.Foundation;

namespace Microsoft.Web.WebView2.Core;

/// <summary>
/// The browser behind a <c>WebView2</c> element. Offered: navigation, scripts, web messages, the history, settings,
/// virtual host mapping and the events of those. Not offered (the real class has them): cookies, downloads, printing,
/// frames, host objects, web resource interception, permissions, dialogs, profiles and the dev tools window.
/// </summary>
public sealed class CoreWebView2
{
	readonly IWebViewEngine _engine;
	bool _closed;

	internal CoreWebView2(IWebViewEngine engine, CoreWebView2Environment environment)
	{
		_engine = engine;
		Environment = environment;
		Settings = new CoreWebView2Settings(() =>
		{
			if (!_closed)
				_engine.ApplySettings(Settings!.Snapshot);
		});
		_engine.ApplySettings(Settings.Snapshot);
		_engine.NavigationStarting += OnNavigationStarting;
		_engine.ContentLoading += OnContentLoading;
		_engine.DomContentLoaded += OnDomContentLoaded;
		_engine.NavigationCompleted += OnNavigationCompleted;
		_engine.WebMessageReceived += OnWebMessageReceived;
		_engine.DocumentTitleChanged += OnDocumentTitleChanged;
		_engine.SourceChanged += OnSourceChanged;
		_engine.HistoryChanged += OnHistoryChanged;
		_engine.ProcessFailed += OnProcessFailed;
	}

	public CoreWebView2Environment Environment { get; }

	public CoreWebView2Settings Settings { get; }

	public bool CanGoBack => !_closed && _engine.CanGoBack;

	public bool CanGoForward => !_closed && _engine.CanGoForward;

	public string DocumentTitle => _closed ? string.Empty : _engine.DocumentTitle;

	/// <summary>The current document's URI; empty before the first navigation.</summary>
	public string Source => _closed ? string.Empty : _engine.Source ?? string.Empty;

	public event TypedEventHandler<CoreWebView2, CoreWebView2NavigationStartingEventArgs>? NavigationStarting;

	public event TypedEventHandler<CoreWebView2, CoreWebView2ContentLoadingEventArgs>? ContentLoading;

	public event TypedEventHandler<CoreWebView2, CoreWebView2DOMContentLoadedEventArgs>? DOMContentLoaded;

	public event TypedEventHandler<CoreWebView2, CoreWebView2NavigationCompletedEventArgs>? NavigationCompleted;

	public event TypedEventHandler<CoreWebView2, CoreWebView2WebMessageReceivedEventArgs>? WebMessageReceived;

	public event TypedEventHandler<CoreWebView2, object>? DocumentTitleChanged;

	public event TypedEventHandler<CoreWebView2, CoreWebView2SourceChangedEventArgs>? SourceChanged;

	public event TypedEventHandler<CoreWebView2, object>? HistoryChanged;

	public event TypedEventHandler<CoreWebView2, CoreWebView2ProcessFailedEventArgs>? ProcessFailed;

	/// <exception cref="ArgumentException"><paramref name="uri"/> is not an absolute URI.</exception>
	public void Navigate(string uri)
	{
		if (uri == null || !Uri.TryCreate(uri, UriKind.Absolute, out _))
			throw new ArgumentException("The URI is not an absolute URI.", nameof(uri));
		Engine().Navigate(uri);
	}

	public void NavigateToString(string htmlContent)
	{
		if (htmlContent == null) throw new ArgumentNullException(nameof(htmlContent));
		Engine().NavigateToString(htmlContent);
	}

	/// <summary>Runs the script; the result is JSON (<c>"null"</c> for undefined).</summary>
	public IAsyncOperation<string> ExecuteScriptAsync(string javaScript)
	{
		if (javaScript == null) throw new ArgumentNullException(nameof(javaScript));
		return Engine().ExecuteScriptAsync(javaScript).AsAsyncOperation();
	}

	public IAsyncOperation<string> AddScriptToExecuteOnDocumentCreatedAsync(string javaScript)
	{
		if (javaScript == null) throw new ArgumentNullException(nameof(javaScript));
		return Engine().AddScriptToExecuteOnDocumentCreatedAsync(javaScript).AsAsyncOperation();
	}

	public void RemoveScriptToExecuteOnDocumentCreated(string id) =>
		Engine().RemoveScriptToExecuteOnDocumentCreated(id ?? throw new ArgumentNullException(nameof(id)));

	public void PostWebMessageAsJson(string webMessageAsJson) =>
		Engine().PostWebMessageAsJson(webMessageAsJson ?? throw new ArgumentNullException(nameof(webMessageAsJson)));

	public void PostWebMessageAsString(string webMessageAsString) =>
		Engine().PostWebMessageAsString(
			webMessageAsString ?? throw new ArgumentNullException(nameof(webMessageAsString)));

	public void GoBack() => Engine().GoBack();

	public void GoForward() => Engine().GoForward();

	public void Reload() => Engine().Reload();

	public void Stop() => Engine().Stop();

	/// <summary>
	/// Maps <paramref name="hostName"/> to a folder so pages can load its files. On WebKitGTK and WKWebView the pages
	/// are served on a custom scheme instead of <c>https://hostName</c>; see the engine notes.
	/// </summary>
	public void SetVirtualHostNameToFolderMapping(
		string hostName, string folderPath, CoreWebView2HostResourceAccessKind accessKind) =>
		Engine().SetVirtualHostNameToFolderMapping(
			hostName ?? throw new ArgumentNullException(nameof(hostName)),
			folderPath ?? throw new ArgumentNullException(nameof(folderPath)), (int)accessKind);

	public void ClearVirtualHostNameToFolderMapping(string hostName) =>
		Engine().ClearVirtualHostNameToFolderMapping(
			hostName ?? throw new ArgumentNullException(nameof(hostName)));

	/// <summary>Stops listening to the engine; the owner disposes the engine.</summary>
	internal void Detach()
	{
		if (_closed)
			return;
		_closed = true;
		_engine.NavigationStarting -= OnNavigationStarting;
		_engine.ContentLoading -= OnContentLoading;
		_engine.DomContentLoaded -= OnDomContentLoaded;
		_engine.NavigationCompleted -= OnNavigationCompleted;
		_engine.WebMessageReceived -= OnWebMessageReceived;
		_engine.DocumentTitleChanged -= OnDocumentTitleChanged;
		_engine.SourceChanged -= OnSourceChanged;
		_engine.HistoryChanged -= OnHistoryChanged;
		_engine.ProcessFailed -= OnProcessFailed;
	}

	IWebViewEngine Engine() =>
		_closed ? throw new ObjectDisposedException(nameof(CoreWebView2), "The WebView2 was closed.") : _engine;

	void OnNavigationStarting(object? sender, WebViewNavigationStartingArgs e) =>
		NavigationStarting?.Invoke(this, new CoreWebView2NavigationStartingEventArgs(e));

	void OnContentLoading(object? sender, WebViewContentLoadingArgs e) =>
		ContentLoading?.Invoke(this, new CoreWebView2ContentLoadingEventArgs(e));

	void OnDomContentLoaded(object? sender, WebViewDomContentLoadedArgs e) =>
		DOMContentLoaded?.Invoke(this, new CoreWebView2DOMContentLoadedEventArgs(e));

	void OnNavigationCompleted(object? sender, WebViewNavigationCompletedArgs e) =>
		NavigationCompleted?.Invoke(this, new CoreWebView2NavigationCompletedEventArgs(e));

	void OnWebMessageReceived(object? sender, WebViewMessageArgs e)
	{
		if (Settings.IsWebMessageEnabled)
			WebMessageReceived?.Invoke(this, new CoreWebView2WebMessageReceivedEventArgs(e));
	}

	void OnDocumentTitleChanged(object? sender, EventArgs e) => DocumentTitleChanged?.Invoke(this, null!);

	void OnSourceChanged(object? sender, WebViewSourceChangedArgs e) =>
		SourceChanged?.Invoke(this, new CoreWebView2SourceChangedEventArgs(e));

	void OnHistoryChanged(object? sender, EventArgs e) => HistoryChanged?.Invoke(this, null!);

	void OnProcessFailed(object? sender, WebViewProcessFailedArgs e) =>
		ProcessFailed?.Invoke(this, new CoreWebView2ProcessFailedEventArgs(e));
}
