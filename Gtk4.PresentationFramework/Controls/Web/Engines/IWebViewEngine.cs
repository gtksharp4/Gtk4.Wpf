using System;
using System.Threading.Tasks;

namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// One embedded browser engine (Edge WebView2, WebKitGTK or WKWebView) behind a GTK widget. Plain .NET types only, so
/// the WinUI <c>WebView2</c> element and, later, the WPF <c>WebBrowser</c> can share the engines. Every member is
/// used on the GTK/UI thread, and every event is raised there.
/// <para>
/// Lifecycle: <c>WebViewEngines.Create</c> returns the engine at once; the element hosts <see cref="Widget"/> and then
/// awaits <see cref="InitializeAsync"/>. Engines that need a realized toplevel (Edge needs its HWND, WKWebView its
/// NSWindow) complete it once the widget is in a shown window. Members other than <see cref="InitializeAsync"/> are
/// used only after it completed; disposing the engine cancels a pending one. <see cref="OnHostLayout"/> is the only
/// layout signal: engines must not poll.
/// </para>
/// <para>
/// Engines catch every exception in native callbacks (a managed exception leaving one ends the process); URIs cross
/// this interface as strings for that reason, so no callback ever parses one.
/// </para>
/// <para>
/// A canceled navigation (<see cref="WebViewNavigationStartingArgs.Cancel"/>) is followed by
/// <see cref="NavigationCompleted"/> with IsSuccess false and web error status 14 (OperationCanceled), as in WebView2.
/// </para>
/// </summary>
internal interface IWebViewEngine : IDisposable
{
	/// <summary>The widget the element hosts: the browser itself, or a placeholder that reserves its slot.</summary>
	Gtk.Widget Widget { get; }

	/// <summary>The browser version, for example <c>120.0.2210.91</c>.</summary>
	string BrowserVersion { get; }

	bool CanGoBack { get; }

	bool CanGoForward { get; }

	/// <summary>The current document URI, or empty before the first navigation.</summary>
	string Source { get; }

	string DocumentTitle { get; }

	/// <summary>Completes once the browser exists (see the lifecycle remarks); a failure faults the task.</summary>
	Task InitializeAsync();

	/// <summary>
	/// Called by the host element after each arrange, on map and unmap and when its visibility changes.
	/// <paramref name="isVisible"/> is false when the element is collapsed, hidden or unmapped.
	/// </summary>
	void OnHostLayout(bool isVisible);

	void Navigate(string uri);

	void NavigateToString(string html);

	/// <summary>Runs <paramref name="javaScript"/> and returns its result JSON-encoded (<c>"null"</c> for undefined).</summary>
	Task<string> ExecuteScriptAsync(string javaScript);

	void PostWebMessageAsJson(string json);

	void PostWebMessageAsString(string message);

	/// <summary>Registers a script that runs in every new document before its own scripts; returns its id.</summary>
	Task<string> AddScriptToExecuteOnDocumentCreatedAsync(string javaScript);

	void RemoveScriptToExecuteOnDocumentCreated(string id);

	void GoBack();

	void GoForward();

	void Reload();

	void Stop();

	/// <param name="accessKind">The <c>CoreWebView2HostResourceAccessKind</c> value: 0 deny, 1 allow, 2 deny CORS.</param>
	void SetVirtualHostNameToFolderMapping(string hostName, string folderPath, int accessKind);

	void ClearVirtualHostNameToFolderMapping(string hostName);

	void ApplySettings(WebViewEngineSettings settings);

	/// <summary>The color shown before a page paints, as ARGB.</summary>
	void SetDefaultBackgroundColor(uint argb);

	/// <summary>Raised synchronously before a navigation starts; setting Cancel stops it.</summary>
	event EventHandler<WebViewNavigationStartingArgs>? NavigationStarting;

	event EventHandler<WebViewContentLoadingArgs>? ContentLoading;

	event EventHandler<WebViewDomContentLoadedArgs>? DomContentLoaded;

	event EventHandler<WebViewNavigationCompletedArgs>? NavigationCompleted;

	event EventHandler<WebViewMessageArgs>? WebMessageReceived;

	event EventHandler? DocumentTitleChanged;

	event EventHandler<WebViewSourceChangedArgs>? SourceChanged;

	event EventHandler? HistoryChanged;

	event EventHandler<WebViewProcessFailedArgs>? ProcessFailed;
}

/// <summary>The browser settings the elements expose (the CoreWebView2Settings subset).</summary>
internal sealed record WebViewEngineSettings
{
	public bool IsScriptEnabled { get; init; } = true;

	public bool IsWebMessageEnabled { get; init; } = true;

	public bool AreDefaultContextMenusEnabled { get; init; } = true;

	public bool AreDevToolsEnabled { get; init; } = true;

	public bool IsZoomControlEnabled { get; init; } = true;

	public bool AreDefaultScriptDialogsEnabled { get; init; } = true;

	/// <summary>The user agent to send, or empty for the engine's own.</summary>
	public string UserAgent { get; init; } = string.Empty;
}

/// <summary>What the element asks of a new engine (the environment and controller options).</summary>
internal sealed record WebViewEngineOptions
{
	public string BrowserExecutableFolder { get; init; } = string.Empty;

	public string UserDataFolder { get; init; } = string.Empty;

	public string AdditionalBrowserArguments { get; init; } = string.Empty;

	public string Language { get; init; } = string.Empty;

	public uint DefaultBackgroundColor { get; init; } = 0xFFFFFFFF;

	public bool IsInPrivateModeEnabled { get; init; }

	public string ProfileName { get; init; } = string.Empty;
}

internal sealed class WebViewNavigationStartingArgs : EventArgs
{
	public WebViewNavigationStartingArgs(string uri, bool isUserInitiated, bool isRedirected, ulong navigationId)
	{
		Uri = uri;
		IsUserInitiated = isUserInitiated;
		IsRedirected = isRedirected;
		NavigationId = navigationId;
	}

	public string Uri { get; }

	public bool IsUserInitiated { get; }

	public bool IsRedirected { get; }

	public ulong NavigationId { get; }

	public bool Cancel { get; set; }
}

internal sealed class WebViewContentLoadingArgs : EventArgs
{
	public WebViewContentLoadingArgs(ulong navigationId, bool isErrorPage = false)
	{
		NavigationId = navigationId;
		IsErrorPage = isErrorPage;
	}

	public ulong NavigationId { get; }

	public bool IsErrorPage { get; }
}

internal sealed class WebViewDomContentLoadedArgs : EventArgs
{
	public WebViewDomContentLoadedArgs(ulong navigationId) => NavigationId = navigationId;

	public ulong NavigationId { get; }
}

internal sealed class WebViewNavigationCompletedArgs : EventArgs
{
	public WebViewNavigationCompletedArgs(bool isSuccess, int httpStatusCode, int webErrorStatus, ulong navigationId)
	{
		IsSuccess = isSuccess;
		HttpStatusCode = httpStatusCode;
		WebErrorStatus = webErrorStatus;
		NavigationId = navigationId;
	}

	public bool IsSuccess { get; }

	public int HttpStatusCode { get; }

	/// <summary>A <c>CoreWebView2WebErrorStatus</c> value (0 is unknown, also used for success).</summary>
	public int WebErrorStatus { get; }

	public ulong NavigationId { get; }
}

internal sealed class WebViewMessageArgs : EventArgs
{
	public WebViewMessageArgs(string source, string json, string? text)
	{
		Source = source;
		Json = json;
		Text = text;
	}

	/// <summary>The URI of the document that posted the message.</summary>
	public string Source { get; }

	/// <summary>The message as JSON.</summary>
	public string Json { get; }

	/// <summary>The message when it is a string, else <c>null</c>.</summary>
	public string? Text { get; }
}

internal sealed class WebViewSourceChangedArgs : EventArgs
{
	public WebViewSourceChangedArgs(bool isNewDocument) => IsNewDocument = isNewDocument;

	public bool IsNewDocument { get; }
}

internal sealed class WebViewProcessFailedArgs : EventArgs
{
	public WebViewProcessFailedArgs(int kind, int reason = 0, int exitCode = 0, string description = "")
	{
		Kind = kind;
		Reason = reason;
		ExitCode = exitCode;
		Description = description;
	}

	/// <summary>A <c>CoreWebView2ProcessFailedKind</c> value.</summary>
	public int Kind { get; }

	/// <summary>A <c>CoreWebView2ProcessFailedReason</c> value.</summary>
	public int Reason { get; }

	public int ExitCode { get; }

	public string Description { get; }
}
