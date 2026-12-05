using System;
using System.Collections.Generic;
using System.Windows.Controls.Web.Engines;

namespace Microsoft.Web.WebView2.Core;

public sealed class CoreWebView2NavigationStartingEventArgs
{
	readonly WebViewNavigationStartingArgs _args;

	internal CoreWebView2NavigationStartingEventArgs(WebViewNavigationStartingArgs args)
	{
		_args = args;
	}

	public string Uri => _args.Uri.OriginalString;

	public bool IsUserInitiated => _args.IsUserInitiated;

	public bool IsRedirected => _args.IsRedirected;

	public ulong NavigationId => _args.NavigationId;

	/// <summary>Setting it before the handler returns stops the navigation.</summary>
	public bool Cancel
	{
		get => _args.Cancel;
		set => _args.Cancel = value;
	}
}

public sealed class CoreWebView2NavigationCompletedEventArgs
{
	readonly WebViewNavigationCompletedArgs _args;

	internal CoreWebView2NavigationCompletedEventArgs(WebViewNavigationCompletedArgs args)
	{
		_args = args;
	}

	public bool IsSuccess => _args.IsSuccess;

	public int HttpStatusCode => _args.HttpStatusCode;

	public CoreWebView2WebErrorStatus WebErrorStatus => (CoreWebView2WebErrorStatus)_args.WebErrorStatus;

	public ulong NavigationId => _args.NavigationId;
}

public sealed class CoreWebView2WebMessageReceivedEventArgs
{
	readonly WebViewMessageArgs _args;

	internal CoreWebView2WebMessageReceivedEventArgs(WebViewMessageArgs args)
	{
		_args = args;
	}

	public string Source => _args.Source;

	public string WebMessageAsJson => _args.Json;

	/// <summary>Always empty: host objects are not supported.</summary>
	public IReadOnlyList<object> AdditionalObjects { get; } = Array.Empty<object>();

	/// <exception cref="ArgumentException">The message is not a string.</exception>
	public string TryGetWebMessageAsString() =>
		_args.Text ?? throw new ArgumentException("The web message is not a string.");
}

public sealed class CoreWebView2ContentLoadingEventArgs
{
	readonly WebViewContentLoadingArgs _args;

	internal CoreWebView2ContentLoadingEventArgs(WebViewContentLoadingArgs args)
	{
		_args = args;
	}

	public bool IsErrorPage => _args.IsErrorPage;

	public ulong NavigationId => _args.NavigationId;
}

public sealed class CoreWebView2DOMContentLoadedEventArgs
{
	readonly WebViewDomContentLoadedArgs _args;

	internal CoreWebView2DOMContentLoadedEventArgs(WebViewDomContentLoadedArgs args)
	{
		_args = args;
	}

	public ulong NavigationId => _args.NavigationId;
}

public sealed class CoreWebView2SourceChangedEventArgs
{
	readonly WebViewSourceChangedArgs _args;

	internal CoreWebView2SourceChangedEventArgs(WebViewSourceChangedArgs args)
	{
		_args = args;
	}

	public bool IsNewDocument => _args.IsNewDocument;
}

public sealed class CoreWebView2ProcessFailedEventArgs
{
	readonly WebViewProcessFailedArgs _args;

	internal CoreWebView2ProcessFailedEventArgs(WebViewProcessFailedArgs args)
	{
		_args = args;
	}

	public CoreWebView2ProcessFailedKind ProcessFailedKind => (CoreWebView2ProcessFailedKind)_args.Kind;

	public CoreWebView2ProcessFailedReason Reason => (CoreWebView2ProcessFailedReason)_args.Reason;

	public int ExitCode => _args.ExitCode;

	public string ProcessDescription => _args.Description;

	/// <summary>Always empty: the module is not reported.</summary>
	public string FailureSourceModulePath => string.Empty;
}
