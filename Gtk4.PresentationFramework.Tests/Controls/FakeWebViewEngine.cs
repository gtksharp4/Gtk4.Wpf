using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>An engine that records every call and lets a test raise the engine events.</summary>
sealed class FakeWebViewEngine : IWebViewEngine
{
	readonly List<string> _history = new List<string>();
	int _index = -1;
	int _nextScriptId;
	ulong _nextNavigationId;

	public FakeWebViewEngine(WebViewEngineOptions options)
	{
		Options = options;
	}

	public WebViewEngineOptions Options { get; }

	Gtk.Widget? _widget;

	public Gtk.Widget Widget => _widget ??= new Gtk.Box(Gtk.Orientation.Vertical, 0);

	public string BrowserVersion => "1.2.3.4";

	public bool CanGoBack => _index > 0;

	public bool CanGoForward => _index >= 0 && _index < _history.Count - 1;

	public string Source => _index >= 0 ? _history[_index] : string.Empty;

	public string DocumentTitle { get; set; } = string.Empty;

	public bool Disposed { get; private set; }

	/// <summary>Whether a navigation completes by itself (loading events included).</summary>
	public bool AutoComplete { get; set; } = true;

	public List<string> Calls { get; } = new List<string>();

	public List<string> Scripts { get; } = new List<string>();

	public List<string> Posted { get; } = new List<string>();

	public Dictionary<string, string> AddedScripts { get; } = new Dictionary<string, string>();

	public WebViewEngineSettings? LastSettings { get; private set; }

	public uint? BackgroundColor { get; private set; }

	public Func<string, string> ScriptResult { get; set; } = _ => "null";

	public event EventHandler<WebViewNavigationStartingArgs>? NavigationStarting;

	public event EventHandler<WebViewContentLoadingArgs>? ContentLoading;

	public event EventHandler<WebViewDomContentLoadedArgs>? DomContentLoaded;

	public event EventHandler<WebViewNavigationCompletedArgs>? NavigationCompleted;

	public event EventHandler<WebViewMessageArgs>? WebMessageReceived;

	public event EventHandler? DocumentTitleChanged;

	public event EventHandler<WebViewSourceChangedArgs>? SourceChanged;

	public event EventHandler? HistoryChanged;

	public event EventHandler<WebViewProcessFailedArgs>? ProcessFailed;

	public void Navigate(string uri)
	{
		Calls.Add("Navigate " + uri);
		Load(uri, true);
	}

	public void NavigateToString(string html)
	{
		Calls.Add("NavigateToString " + html);
		Load("about:blank", true);
	}

	public Task<string> ExecuteScriptAsync(string javaScript)
	{
		Scripts.Add(javaScript);
		return Task.FromResult(ScriptResult(javaScript));
	}

	public void PostWebMessageAsJson(string json) => Posted.Add("json:" + json);

	public void PostWebMessageAsString(string message) => Posted.Add("string:" + message);

	/// <summary>When set, <see cref="InitializeAsync"/> completes only when the test completes this source.</summary>
	public TaskCompletionSource<object?>? InitializeGate { get; set; }

	public int InitializeCalls { get; private set; }

	public List<bool> HostLayouts { get; } = new List<bool>();

	public Task InitializeAsync()
	{
		InitializeCalls++;
		return InitializeGate?.Task ?? Task.CompletedTask;
	}

	public void OnHostLayout(bool isVisible) => HostLayouts.Add(isVisible);

	public Task<string> AddScriptToExecuteOnDocumentCreatedAsync(string javaScript)
	{
		string id = (++_nextScriptId).ToString();
		AddedScripts[id] = javaScript;
		return Task.FromResult(id);
	}

	public void RemoveScriptToExecuteOnDocumentCreated(string id) => AddedScripts.Remove(id);

	public void GoBack()
	{
		Calls.Add("GoBack");
		if (CanGoBack)
			Move(_index - 1);
	}

	public void GoForward()
	{
		Calls.Add("GoForward");
		if (CanGoForward)
			Move(_index + 1);
	}

	public void Reload()
	{
		Calls.Add("Reload");
		if (_index >= 0)
			Move(_index);
	}

	public void Stop() => Calls.Add("Stop");

	public void SetVirtualHostNameToFolderMapping(string hostName, string folderPath, int accessKind) =>
		Calls.Add($"Map {hostName} {folderPath} {accessKind}");

	public void ClearVirtualHostNameToFolderMapping(string hostName) => Calls.Add("Unmap " + hostName);

	public void ApplySettings(WebViewEngineSettings settings) => LastSettings = settings;

	public void SetDefaultBackgroundColor(uint argb) => BackgroundColor = argb;

	public void Dispose() => Disposed = true;

	public void RaiseMessage(string source, string json, string? text) =>
		WebMessageReceived?.Invoke(this, new WebViewMessageArgs(source, json, text));

	public void RaiseTitle(string title)
	{
		DocumentTitle = title;
		DocumentTitleChanged?.Invoke(this, EventArgs.Empty);
	}

	public void RaiseProcessFailed(WebViewProcessFailedArgs args) => ProcessFailed?.Invoke(this, args);

	/// <summary>Completes a navigation started with <see cref="AutoComplete"/> off.</summary>
	public void Complete(bool success = true, int status = 200, int error = 0)
	{
		ulong id = _nextNavigationId;
		ContentLoading?.Invoke(this, new WebViewContentLoadingArgs(id));
		DomContentLoaded?.Invoke(this, new WebViewDomContentLoadedArgs(id));
		NavigationCompleted?.Invoke(this, new WebViewNavigationCompletedArgs(success, status, error, id));
	}

	void Load(string uri, bool user)
	{
		var args = new WebViewNavigationStartingArgs(uri, user, false, ++_nextNavigationId);
		NavigationStarting?.Invoke(this, args);
		if (args.Cancel)
		{
			NavigationCompleted?.Invoke(this, new WebViewNavigationCompletedArgs(false, 0, 14, args.NavigationId));
			return;
		}
		if (_index < _history.Count - 1)
			_history.RemoveRange(_index + 1, _history.Count - _index - 1);
		_history.Add(uri);
		_index = _history.Count - 1;
		SourceChanged?.Invoke(this, new WebViewSourceChangedArgs(true));
		HistoryChanged?.Invoke(this, EventArgs.Empty);
		if (AutoComplete)
			Complete();
	}

	void Move(int index)
	{
		var starting = new WebViewNavigationStartingArgs(_history[index], true, false, ++_nextNavigationId);
		NavigationStarting?.Invoke(this, starting);
		if (starting.Cancel)
		{
			NavigationCompleted?.Invoke(this, new WebViewNavigationCompletedArgs(false, 0, 14, starting.NavigationId));
			return;
		}
		_index = index;
		SourceChanged?.Invoke(this, new WebViewSourceChangedArgs(true));
		HistoryChanged?.Invoke(this, EventArgs.Empty);
		if (AutoComplete)
			Complete();
	}
}
