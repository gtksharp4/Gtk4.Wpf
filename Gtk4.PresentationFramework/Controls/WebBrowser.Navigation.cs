using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Controls.Web.Engines;
using System.Windows.Navigation;

namespace System.Windows.Controls;

public partial class WebBrowser
{
	const int EFail = unchecked((int)0x80004005);
	const string AboutBlank = "about:blank";

	// ── Events ────────────────────────────────────────────────────────────────

	/// <summary>Raised before a navigation starts; set <c>Cancel</c> to stop it (nothing else is raised then).</summary>
	public event NavigatingCancelEventHandler? Navigating;

	/// <summary>Raised once the browser has started to load the new document.</summary>
	public event NavigatedEventHandler? Navigated;

	/// <summary>Raised when the document has finished loading.</summary>
	public event LoadCompletedEventHandler? LoadCompleted;

	// ── Navigate ──────────────────────────────────────────────────────────────

	/// <summary>Navigates to <paramref name="source"/>; <c>null</c> navigates to <c>about:blank</c>.</summary>
	/// <exception cref="ArgumentException"><paramref name="source"/> is not an absolute URI.</exception>
	public void Navigate(Uri? source) => Navigate(source, null, null, null);

	/// <summary>Navigates to the absolute URI <paramref name="source"/>.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
	/// <exception cref="UriFormatException"><paramref name="source"/> is not a valid absolute URI.</exception>
	public void Navigate(string source) => Navigate(source, null, null, null);

	/// <summary>
	/// Navigates to <paramref name="source"/>. <paramref name="targetFrameName"/>, <paramref name="postData"/> and
	/// <paramref name="additionalHeaders"/> are accepted and ignored: the engines navigate the top-level document
	/// by URI only (see <c>docs/wpf-webbrowser.md</c>).
	/// </summary>
	public void Navigate(Uri? source, string? targetFrameName, byte[]? postData, string? additionalHeaders)
	{
		ThrowIfDisposed();
		string target = AboutBlank;
		if (source != null)
		{
			if (!source.IsAbsoluteUri)
				throw new ArgumentException("The URI must be absolute.", nameof(source));
			target = source.AbsoluteUri;
		}
		WhenReady(engine =>
		{
			_pendingBlank = source == null;
			engine.Navigate(target);
		});
	}

	/// <summary>See <see cref="Navigate(Uri, string, byte[], string)"/>; <paramref name="source"/> is parsed as an absolute URI.</summary>
	public void Navigate(string source, string? targetFrameName, byte[]? postData, string? additionalHeaders) =>
		Navigate(new Uri(source), targetFrameName, postData, additionalHeaders);

	/// <summary>Loads <paramref name="text"/> as an HTML document; <see cref="Source"/> is <c>null</c> afterwards.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="text"/> is null or empty.</exception>
	public void NavigateToString(string text)
	{
		if (string.IsNullOrEmpty(text))
			throw new ArgumentNullException(nameof(text));
		ThrowIfDisposed();
		WhenReady(engine =>
		{
			_pendingBlank = true;
			engine.NavigateToString(text);
		});
	}

	/// <summary>
	/// Loads the HTML in <paramref name="stream"/>, from its current position to its end. The encoding is taken from
	/// a byte order mark, else from a <c>&lt;meta charset&gt;</c> in the first KB, else UTF-8.
	/// </summary>
	public void NavigateToStream(Stream stream)
	{
		if (stream == null)
			throw new ArgumentNullException(nameof(stream));
		ThrowIfDisposed();
		var buffer = new MemoryStream();
		stream.CopyTo(buffer);
		string text = DecodeHtml(buffer.ToArray());
		if (text.Length == 0)
			Navigate((Uri?)null);
		else
			NavigateToString(text);
	}

	/// <summary>Navigates back.</summary>
	/// <exception cref="COMException">There is no document to go back to.</exception>
	public void GoBack()
	{
		ThrowIfDisposed();
		if (!CanGoBack)
			throw new COMException("There is no document to navigate back to.", EFail);
		_nextMode = NavigationMode.Back;
		WhenReady(engine => engine.GoBack());
	}

	/// <summary>Navigates forward.</summary>
	/// <exception cref="COMException">There is no document to go forward to.</exception>
	public void GoForward()
	{
		ThrowIfDisposed();
		if (!CanGoForward)
			throw new COMException("There is no document to navigate forward to.", EFail);
		_nextMode = NavigationMode.Forward;
		WhenReady(engine => engine.GoForward());
	}

	/// <summary>Reloads the current document.</summary>
	public void Refresh() => Refresh(false);

	/// <summary>
	/// Reloads the current document. <paramref name="noCache"/> is accepted and ignored: the engines have no
	/// cache-bypassing reload. Does nothing before a document is loaded.
	/// </summary>
	public void Refresh(bool noCache)
	{
		ThrowIfDisposed();
		if (!_hasDocument)
			return;
		_nextMode = NavigationMode.Refresh;
		WhenReady(engine => engine.Reload());
	}

	// ── Engine events ─────────────────────────────────────────────────────────

	// Navigated and LoadCompleted are raised after the engine callback returned: a handler that calls InvokeScript
	// pumps the main loop, which the engines do not allow inside their own callbacks. Navigating stays synchronous
	// (it has to cancel).
	internal static Action<Action> Scheduler { get; set; } = action => GLib.Idle.Add(() =>
	{
		action();
		return false;
	});

	void Defer(Action action) => Scheduler(() => RunDeferred(action));

	// A deferred call reached while a synchronous script call pumps the loop (a window.external message or a load
	// event arriving during InvokeScript or a Document read) waits until that call returned, so its handler may
	// call InvokeScript itself instead of hitting the re-entrancy guard.
	void RunDeferred(Action action)
	{
		if (_disposed)
			return;
		if (_evaluating)
		{
			_postponed.Add(action);
			return;
		}
		action();
	}

	void ReschedulePostponed()
	{
		if (_postponed.Count == 0)
			return;
		var actions = _postponed.ToArray();
		_postponed.Clear();
		foreach (var action in actions)
			Scheduler(() => RunDeferred(action));
	}

	void OnNavigationStarting(object? sender, WebViewNavigationStartingArgs e)
	{
		Uri.TryCreate(e.Uri, UriKind.Absolute, out Uri? uri);
		_reportBlank = _pendingBlank;
		_pendingBlank = false;
		var args = new NavigatingCancelEventArgs(null, _reportBlank ? null : uri, _nextMode);
		_nextMode = NavigationMode.New;
		InNavigating = true;
		try
		{
			Navigating?.Invoke(this, args);
		}
		catch (Exception)
		{
			// As WPF's BeforeNavigate2: a throwing handler cancels the navigation.
			args.Cancel = true;
		}
		finally
		{
			InNavigating = false;
		}
		if (args.Cancel)
		{
			e.Cancel = true;
			_reportBlank = false;
		}
		else
			_navigatedRaised = false;
	}

	void OnContentLoading(object? sender, WebViewContentLoadingArgs e) => RaiseNavigated();

	void OnNavigationCompleted(object? sender, WebViewNavigationCompletedArgs e)
	{
		_nextMode = NavigationMode.New;
		SyncHistory();
		if (!e.IsSuccess && e.WebErrorStatus == 14)
		{
			// Cancelled: only Navigating was raised; Source returns to the document that is still shown.
			SyncSource();
			return;
		}
		RaiseNavigated();
		_navigatedRaised = false;
		var completed = new NavigationEventArgs(EventUri(), null, null, this, true);
		Defer(() => LoadCompleted?.Invoke(this, completed));
	}

	void OnHistoryChanged(object? sender, EventArgs e) => SyncHistory();

	void RaiseNavigated()
	{
		if (_navigatedRaised)
			return;
		_navigatedRaised = true;
		_hasDocument = true;
		SyncSource();
		var navigated = new NavigationEventArgs(EventUri(), null, null, this, true);
		Defer(() => Navigated?.Invoke(this, navigated));
	}

	// WPF reports a null Uri for about:blank navigations started by Navigate(null) and the string/stream overloads.
	Uri? EventUri() => _reportBlank ? null : CurrentUri();

	Uri? CurrentUri() =>
		Uri.TryCreate(_engine?.Source, UriKind.Absolute, out Uri? uri) ? uri : null;

	void SyncHistory()
	{
		if (_engine == null)
			return;
		SetValue(CanGoBackPropertyKey, _engine.CanGoBack);
		SetValue(CanGoForwardPropertyKey, _engine.CanGoForward);
	}

	void SyncSource()
	{
		var uri = CurrentUri();
		if (uri != null && (uri.Scheme == "about" || uri.Scheme == "data"))
			uri = null;
		_syncingSource = true;
		try
		{
			SetValue(SourceProperty, uri);
		}
		finally
		{
			_syncingSource = false;
		}
	}

	// ── Stream decoding ───────────────────────────────────────────────────────

	static readonly Regex MetaCharset = new Regex(
		@"<meta[^>]+charset\s*=\s*[""']?\s*([A-Za-z0-9_\-:.]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	static string DecodeHtml(byte[] bytes)
	{
		if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0 && bytes[3] == 0)
			return new UTF32Encoding(false, true).GetString(bytes, 4, bytes.Length - 4);
		if (bytes.Length >= 4 && bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 0xFE && bytes[3] == 0xFF)
			return new UTF32Encoding(true, true).GetString(bytes, 4, bytes.Length - 4);
		if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
			return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
		if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
			return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
		if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
			return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
		var head = Encoding.ASCII.GetString(bytes, 0, Math.Min(bytes.Length, 1024));
		var match = MetaCharset.Match(head);
		if (match.Success)
		{
			try
			{
				Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
				return Encoding.GetEncoding(match.Groups[1].Value).GetString(bytes);
			}
			catch (ArgumentException)
			{
				// Unknown or unavailable code page: fall through to UTF-8.
			}
		}
		return new UTF8Encoding(false).GetString(bytes);
	}
}
