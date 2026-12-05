using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// The COM objects the browser calls back into. A managed exception must never leave a callback (it would reach the
/// browser as a failed HRESULT or end the process), so every body runs through <see cref="Guard"/>.
/// </summary>
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
[SupportedOSPlatform("windows")]
sealed class EdgeCallbacks :
	ICoreWebView2NavigationStartingEventHandler,
	ICoreWebView2ContentLoadingEventHandler,
	ICoreWebView2SourceChangedEventHandler,
	ICoreWebView2HistoryChangedEventHandler,
	ICoreWebView2NavigationCompletedEventHandler,
	ICoreWebView2ProcessFailedEventHandler,
	ICoreWebView2DOMContentLoadedEventHandler,
	ICoreWebView2WebMessageReceivedEventHandler,
	ICoreWebView2DocumentTitleChangedEventHandler
{
	readonly EdgeWebViewEngine _engine;

	internal EdgeCallbacks(EdgeWebViewEngine engine) => _engine = engine;

	internal static void Guard(Action action)
	{
		try
		{
			action();
		}
		catch (Exception e)
		{
			System.Diagnostics.Debug.WriteLine("WebView2 callback failed: " + e);
		}
	}

	void ICoreWebView2NavigationStartingEventHandler.Invoke(
		ICoreWebView2 sender, ICoreWebView2NavigationStartingEventArgs args) =>
		Guard(() =>
		{
			var e = new WebViewNavigationStartingArgs(
				args.get_Uri(), args.get_IsUserInitiated(), args.get_IsRedirected(), args.get_NavigationId());
			_engine.RaiseNavigationStarting(e);
			if (e.Cancel)
				args.put_Cancel(true);
		});

	void ICoreWebView2ContentLoadingEventHandler.Invoke(
		ICoreWebView2 sender, ICoreWebView2ContentLoadingEventArgs args) =>
		Guard(() => _engine.RaiseContentLoading(
			new WebViewContentLoadingArgs(args.get_NavigationId(), args.get_IsErrorPage())));

	void ICoreWebView2SourceChangedEventHandler.Invoke(ICoreWebView2 sender, ICoreWebView2SourceChangedEventArgs args) =>
		Guard(() => _engine.RaiseSourceChanged(new WebViewSourceChangedArgs(args.get_IsNewDocument())));

	void ICoreWebView2HistoryChangedEventHandler.Invoke(ICoreWebView2 sender, object? args) =>
		Guard(_engine.RaiseHistoryChanged);

	void ICoreWebView2NavigationCompletedEventHandler.Invoke(
		ICoreWebView2 sender, ICoreWebView2NavigationCompletedEventArgs args) =>
		Guard(() =>
		{
			int status = 0;
			if (args is ICoreWebView2NavigationCompletedEventArgs2 args2)
			{
				try { status = args2.get_HttpStatusCode(); }
				catch (COMException) { }
			}
			_engine.RaiseNavigationCompleted(new WebViewNavigationCompletedArgs(
				args.get_IsSuccess(), status, args.get_WebErrorStatus(), args.get_NavigationId()));
		});

	void ICoreWebView2ProcessFailedEventHandler.Invoke(ICoreWebView2 sender, ICoreWebView2ProcessFailedEventArgs args) =>
		Guard(() =>
		{
			int kind = args.get_ProcessFailedKind();
			int reason = 0, exitCode = 0;
			string description = string.Empty;
			if (args is ICoreWebView2ProcessFailedEventArgs2 args2)
			{
				try
				{
					reason = args2.get_Reason();
					exitCode = args2.get_ExitCode();
					description = args2.get_ProcessDescription() ?? string.Empty;
				}
				catch (COMException) { }
			}
			_engine.RaiseProcessFailed(new WebViewProcessFailedArgs(kind, reason, exitCode, description));
		});

	void ICoreWebView2DOMContentLoadedEventHandler.Invoke(
		ICoreWebView2 sender, ICoreWebView2DOMContentLoadedEventArgs args) =>
		Guard(() => _engine.RaiseDomContentLoaded(new WebViewDomContentLoadedArgs(args.get_NavigationId())));

	void ICoreWebView2WebMessageReceivedEventHandler.Invoke(
		ICoreWebView2 sender, ICoreWebView2WebMessageReceivedEventArgs args) =>
		Guard(() =>
		{
			string? text = null;
			try { text = args.TryGetWebMessageAsString(); }
			catch (Exception e) when (e is COMException || e is ArgumentException) { } // not a string message
			_engine.RaiseWebMessage(new WebViewMessageArgs(args.get_Source(), args.get_WebMessageAsJson(), text));
		});

	void ICoreWebView2DocumentTitleChangedEventHandler.Invoke(ICoreWebView2 sender, object? args) =>
		Guard(_engine.RaiseTitleChanged);
}

/// <summary>A completion handler that forwards to a delegate.</summary>
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
[SupportedOSPlatform("windows")]
sealed class EdgeCompletion :
	ICoreWebView2CreateCoreWebView2EnvironmentCompletedHandler,
	ICoreWebView2CreateCoreWebView2ControllerCompletedHandler,
	ICoreWebView2ExecuteScriptCompletedHandler,
	ICoreWebView2AddScriptToExecuteOnDocumentCreatedCompletedHandler
{
	readonly Action<int, object?> _completed;

	/// <param name="completed">Receives the HRESULT and the created object or string.</param>
	internal EdgeCompletion(Action<int, object?> completed) => _completed = completed;

	void ICoreWebView2CreateCoreWebView2EnvironmentCompletedHandler.Invoke(
		int errorCode, ICoreWebView2Environment? createdEnvironment) =>
		EdgeCallbacks.Guard(() => _completed(errorCode, createdEnvironment));

	void ICoreWebView2CreateCoreWebView2ControllerCompletedHandler.Invoke(
		int errorCode, ICoreWebView2Controller? createdController) =>
		EdgeCallbacks.Guard(() => _completed(errorCode, createdController));

	void ICoreWebView2ExecuteScriptCompletedHandler.Invoke(int errorCode, string? resultObjectAsJson) =>
		EdgeCallbacks.Guard(() => _completed(errorCode, resultObjectAsJson));

	void ICoreWebView2AddScriptToExecuteOnDocumentCreatedCompletedHandler.Invoke(int errorCode, string? id) =>
		EdgeCallbacks.Guard(() => _completed(errorCode, id));
}

/// <summary>The environment options the browser reads while it creates the environment.</summary>
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
[SupportedOSPlatform("windows")]
sealed class EdgeEnvironmentOptions : ICoreWebView2EnvironmentOptions
{
	/// <summary>The oldest runtime the layer is written against; a newer API is reached by QueryInterface.</summary>
	const string TargetBrowserVersion = "86.0.616.0";

	string _arguments;
	string _language;
	string _target = TargetBrowserVersion;
	bool _sso;

	internal EdgeEnvironmentOptions(string arguments, string language)
	{
		_arguments = arguments;
		_language = language;
	}

	string ICoreWebView2EnvironmentOptions.get_AdditionalBrowserArguments() => _arguments;

	void ICoreWebView2EnvironmentOptions.put_AdditionalBrowserArguments(string value) => _arguments = value;

	string ICoreWebView2EnvironmentOptions.get_Language() => _language;

	void ICoreWebView2EnvironmentOptions.put_Language(string value) => _language = value;

	string ICoreWebView2EnvironmentOptions.get_TargetCompatibleBrowserVersion() => _target;

	void ICoreWebView2EnvironmentOptions.put_TargetCompatibleBrowserVersion(string value) => _target = value;

	bool ICoreWebView2EnvironmentOptions.get_AllowSingleSignOnUsingOSPrimaryAccount() => _sso;

	void ICoreWebView2EnvironmentOptions.put_AllowSingleSignOnUsingOSPrimaryAccount(bool value) => _sso = value;
}
