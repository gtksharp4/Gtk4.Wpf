using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading.Tasks;

namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// The Edge WebView2 engine. The browser is a child window of the GTK toplevel's HWND, kept over the element's slot by
/// <see cref="OnHostLayout"/>; the widget it hosts is an empty placeholder that reserves the slot. Because the browser
/// is a separate native window, it draws above GTK content in the same surface (no GTK widget can overlap it).
/// </summary>
[SupportedOSPlatform("windows")]
sealed class EdgeWebViewEngine : IWebViewEngine
{
	const int ErrorFileNotFound = unchecked((int)0x80070002);

	readonly WebViewEngineOptions _options;
	readonly Gtk.Box _placeholder = new Gtk.Box(Gtk.Orientation.Vertical, 0);
	readonly EdgeCallbacks _callbacks;
	readonly TaskCompletionSource<object?> _initialized = new TaskCompletionSource<object?>();
	readonly string _browserVersion;
	ICoreWebView2Environment? _environment;
	ICoreWebView2Controller? _controller;
	ICoreWebView2? _core;
	IntPtr _hwnd;
	IntPtr _clipHwnd;
	EdgeNative.SubclassProc? _subclass;
	bool _minimized;
	bool _clipShown;
	NativeRect _clipBounds;
	bool _started;
	bool _disposed;
	bool _hostVisible;
	Gdk.FrameClock? _clock;
	NativeRect _bounds;
	bool _boundsKnown;
	bool _controllerVisible = true;
	WebViewEngineSettings? _settings;
	uint? _background;

	EdgeWebViewEngine(WebViewEngineOptions options, string browserVersion)
	{
		_options = options;
		_browserVersion = browserVersion;
		_callbacks = new EdgeCallbacks(this);
		_placeholder.Mapped += (s, e) =>
		{
			AttachClock();
			TryStart();
			FollowToplevel();
		};
		_placeholder.Unmapped += (s, e) =>
		{
			DetachClock();
			UpdateBounds();
		};
	}

	internal static WebViewEngineResult Create(WebViewEngineOptions options)
	{
		var availability = Probe();
		if (!availability.IsAvailable)
			return WebViewEngineResult.Unavailable(availability.Reason);
		return WebViewEngineResult.Available(new EdgeWebViewEngine(options, availability.BrowserVersion));
	}

	/// <summary>Whether the WebView2 runtime is installed and the loader can be reached; never throws.</summary>
	internal static WebViewEngineAvailability Probe()
	{
		try
		{
			int hr = EdgeNative.GetAvailableCoreWebView2BrowserVersionString(null, out IntPtr version);
			if (hr < 0 || version == IntPtr.Zero)
			{
				return new WebViewEngineAvailability(
					false, "The WebView2 runtime is not installed (HRESULT 0x" + hr.ToString("X8") + ").", string.Empty);
			}
			try
			{
				return new WebViewEngineAvailability(true, string.Empty, Marshal.PtrToStringUni(version) ?? string.Empty);
			}
			finally
			{
				Marshal.FreeCoTaskMem(version);
			}
		}
		catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException
			|| e is BadImageFormatException)
		{
			return new WebViewEngineAvailability(false, "WebView2Loader.dll could not be loaded: " + e.Message, string.Empty);
		}
		catch (Exception e)
		{
			return new WebViewEngineAvailability(false, e.Message, string.Empty);
		}
	}

	public Gtk.Widget Widget => _placeholder;

	public string BrowserVersion => _browserVersion;

	public bool CanGoBack => _core != null && _core.get_CanGoBack();

	public bool CanGoForward => _core != null && _core.get_CanGoForward();

	public string Source => _core?.get_Source() ?? string.Empty;

	public string DocumentTitle => _core?.get_DocumentTitle() ?? string.Empty;

	public event EventHandler<WebViewNavigationStartingArgs>? NavigationStarting;

	public event EventHandler<WebViewContentLoadingArgs>? ContentLoading;

	public event EventHandler<WebViewDomContentLoadedArgs>? DomContentLoaded;

	public event EventHandler<WebViewNavigationCompletedArgs>? NavigationCompleted;

	public event EventHandler<WebViewMessageArgs>? WebMessageReceived;

	public event EventHandler? DocumentTitleChanged;

	public event EventHandler<WebViewSourceChangedArgs>? SourceChanged;

	public event EventHandler? HistoryChanged;

	public event EventHandler<WebViewProcessFailedArgs>? ProcessFailed;

	internal void RaiseNavigationStarting(WebViewNavigationStartingArgs e) => NavigationStarting?.Invoke(this, e);

	internal void RaiseContentLoading(WebViewContentLoadingArgs e) => ContentLoading?.Invoke(this, e);

	internal void RaiseDomContentLoaded(WebViewDomContentLoadedArgs e) => DomContentLoaded?.Invoke(this, e);

	internal void RaiseNavigationCompleted(WebViewNavigationCompletedArgs e) => NavigationCompleted?.Invoke(this, e);

	internal void RaiseWebMessage(WebViewMessageArgs e) => WebMessageReceived?.Invoke(this, e);

	internal void RaiseTitleChanged() => DocumentTitleChanged?.Invoke(this, EventArgs.Empty);

	internal void RaiseSourceChanged(WebViewSourceChangedArgs e) => SourceChanged?.Invoke(this, e);

	internal void RaiseHistoryChanged() => HistoryChanged?.Invoke(this, EventArgs.Empty);

	internal void RaiseProcessFailed(WebViewProcessFailedArgs e) => ProcessFailed?.Invoke(this, e);

	public Task InitializeAsync()
	{
		TryStart();
		return _initialized.Task;
	}

	// The browser needs the toplevel's HWND: wait until the placeholder is mapped in a shown window.
	void TryStart()
	{
		if (_started || _disposed)
			return;
		try
		{
			_hwnd = FindWindowHandle();
			if (_hwnd == IntPtr.Zero)
				return;
			_started = true;
			CreateClipWindow();
			var environmentOptions = new EdgeEnvironmentOptions(_options.AdditionalBrowserArguments, _options.Language);
			var completion = new EdgeCompletion(OnEnvironmentCreated);
			int hr = EdgeNative.CreateCoreWebView2EnvironmentWithOptions(
				NullIfEmpty(_options.BrowserExecutableFolder), UserDataFolder(_options.UserDataFolder),
				environmentOptions, completion);
			if (hr < 0)
				Fail(hr);
		}
		catch (Exception e)
		{
			_started = true;
			_initialized.TrySetException(e);
		}
	}

	const uint WsChild = 0x40000000, WsClipChildren = 0x02000000;
	const uint SwpNoZOrder = 0x0004, SwpNoActivate = 0x0010, SwpShowWindow = 0x0040;

	// The controller lives in a plain child window of the toplevel that is sized to the visible part of the element:
	// the browser is clipped by that window when an ancestor (a ScrollViewer) hides part of the element.
	void CreateClipWindow()
	{
		_clipHwnd = EdgeNative.CreateWindowExW(
			0, "Static", null, WsChild | WsClipChildren, 0, 0, 1, 1, _hwnd, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
		if (_clipHwnd == IntPtr.Zero)
			throw new COMException("The WebView2 host window could not be created.", Marshal.GetHRForLastWin32Error());
		InstallSubclass();
	}

	void InstallSubclass()
	{
		_subclass ??= OnToplevelMessage;
		EdgeNative.SetWindowSubclass(_hwnd, _subclass, (UIntPtr)1, UIntPtr.Zero);
	}

	// When the element is mapped under another window, the host window and the subclass move with it.
	void FollowToplevel()
	{
		if (_clipHwnd == IntPtr.Zero || _disposed)
			return;
		IntPtr current = FindWindowHandle();
		if (current == IntPtr.Zero || current == _hwnd)
			return;
		if (_subclass != null)
			EdgeNative.RemoveWindowSubclass(_hwnd, _subclass, (UIntPtr)1);
		_hwnd = current;
		EdgeNative.SetParent(_clipHwnd, _hwnd);
		InstallSubclass();
		_boundsKnown = false;
		UpdateBounds();
		_controller?.NotifyParentWindowPositionChanged();
	}

	const uint WmMove = 0x0003, WmSize = 0x0005, WmWindowPosChanged = 0x0047;
	const uint WmLButtonDown = 0x0201, WmRButtonDown = 0x0204, WmMButtonDown = 0x0207, WmPointerDown = 0x0246;

	// WebView2 needs to know when the parent moves (its own popups, accessibility), is minimized, and a click on GTK
	// content must take the keyboard focus back from the browser window, which GDK does not do.
	IntPtr OnToplevelMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, UIntPtr id, UIntPtr refData)
	{
		switch (message)
		{
			case WmMove:
			case WmWindowPosChanged:
				EdgeCallbacks.Guard(() => _controller?.NotifyParentWindowPositionChanged());
				break;
			case WmSize:
				bool minimized = wParam == (IntPtr)1;
				if (minimized != _minimized)
				{
					_minimized = minimized;
					EdgeCallbacks.Guard(UpdateBounds);
				}
				break;
			case WmLButtonDown:
			case WmRButtonDown:
			case WmMButtonDown:
			case WmPointerDown:
				IntPtr focus = EdgeNative.GetFocus();
				if (focus != hwnd && focus != IntPtr.Zero && EdgeNative.IsChild(_clipHwnd, focus))
					EdgeNative.SetFocus(hwnd);
				break;
		}
		return EdgeNative.DefSubclassProc(hwnd, message, wParam, lParam);
	}

	static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

	// An empty folder defaults to "<exe>.WebView2" beside the executable, which fails below Program Files;
	// the environment variable, when set, overrides whatever is passed.
	static string? UserDataFolder(string configured)
	{
		if (configured.Length != 0)
			return configured;
		if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER")))
			return null;
		try
		{
			string? exe = Environment.ProcessPath;
			if (exe == null)
				return null;
			string beside = exe + ".WebView2";
			Directory.CreateDirectory(beside);
			string probe = Path.Combine(beside, Path.GetRandomFileName());
			File.WriteAllBytes(probe, Array.Empty<byte>());
			File.Delete(probe);
			return null;
		}
		catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
		{
			return Path.Combine(
				Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				Path.GetFileName(Environment.ProcessPath ?? "app") + ".WebView2");
		}
	}

	IntPtr FindWindowHandle()
	{
		if (!_placeholder.IsMapped)
			return IntPtr.Zero;
		IntPtr native = EdgeNative.WidgetGetNative(_placeholder.Handle);
		if (native == IntPtr.Zero)
			return IntPtr.Zero;
		IntPtr surface = EdgeNative.NativeGetSurface(native);
		return surface == IntPtr.Zero ? IntPtr.Zero : EdgeNative.SurfaceGetHandle(surface);
	}

	void Fail(int hr) => _initialized.TrySetException(
		Marshal.GetExceptionForHR(hr) ?? new COMException("WebView2 initialization failed.", hr));

	void OnEnvironmentCreated(int hr, object? environment)
	{
		if (_disposed)
			return;
		if (hr < 0 || environment is not ICoreWebView2Environment env)
		{
			Fail(hr < 0 ? hr : ErrorFileNotFound);
			return;
		}
		_environment = env;
		var completion = new EdgeCompletion(OnControllerCreated);
		bool isolated = _options.IsInPrivateModeEnabled || _options.ProfileName.Length != 0;
		if (isolated && env is ICoreWebView2Environment10 env10)
		{
			var controllerOptions = env10.CreateCoreWebView2ControllerOptions();
			if (_options.ProfileName.Length != 0)
				controllerOptions.put_ProfileName(_options.ProfileName);
			controllerOptions.put_IsInPrivateModeEnabled(_options.IsInPrivateModeEnabled);
			env10.CreateCoreWebView2ControllerWithOptions(_clipHwnd, controllerOptions, completion);
		}
		else
		{
			env.CreateCoreWebView2Controller(_clipHwnd, completion);
		}
	}

	void OnControllerCreated(int hr, object? controller)
	{
		if (_disposed)
		{
			CloseController(controller as ICoreWebView2Controller);
			return;
		}
		if (hr < 0 || controller is not ICoreWebView2Controller created)
		{
			Fail(hr < 0 ? hr : ErrorFileNotFound);
			return;
		}
		_controller = created;
		_core = created.get_CoreWebView2();
		_core.add_NavigationStarting(_callbacks);
		_core.add_ContentLoading(_callbacks);
		_core.add_SourceChanged(_callbacks);
		_core.add_HistoryChanged(_callbacks);
		_core.add_NavigationCompleted(_callbacks);
		_core.add_ProcessFailed(_callbacks);
		((ICoreWebView2_2)_core).add_DOMContentLoaded(_callbacks);
		_core.add_WebMessageReceived(_callbacks);
		_core.add_DocumentTitleChanged(_callbacks);
		ApplyBackground(_background ?? _options.DefaultBackgroundColor);
		if (_settings != null)
			ApplySettings(_settings);
		UpdateBounds();
		_initialized.TrySetResult(null);
	}

	public void OnHostLayout(bool isVisible)
	{
		_hostVisible = isVisible;
		UpdateBounds();
	}

	// GTK 4 has no size-allocate signal and a tick callback would keep the frame clock running: the toplevel's
	// clock raises "layout" on exactly the frames that laid something out, which is when the slot can have moved.
	void AttachClock()
	{
		DetachClock();
		_clock = _placeholder.FrameClock;
		if (_clock != null)
			_clock.Layout += OnFrameLayout;
	}

	void DetachClock()
	{
		if (_clock == null)
			return;
		_clock.Layout -= OnFrameLayout;
		_clock = null;
	}

	void OnFrameLayout(object? sender, EventArgs e) => EdgeCallbacks.Guard(UpdateBounds);

	void UpdateBounds()
	{
		var controller = _controller;
		if (controller == null || _disposed)
			return;
		var full = default(NativeRect);
		var clip = default(NativeRect);
		bool visible = _hostVisible && !_minimized && TryComputeBounds(out full, out clip);
		if (!visible)
		{
			SetControllerVisible(false);
			if (_clipShown)
			{
				_clipShown = false;
				EdgeNative.ShowWindow(_clipHwnd, 0);
			}
			return;
		}
		// The controller keeps the element's full size, offset inside the host window by what is clipped away.
		var inside = new NativeRect
		{
			Left = full.Left - clip.Left, Top = full.Top - clip.Top,
			Right = full.Right - clip.Left, Bottom = full.Bottom - clip.Top,
		};
		if (!_boundsKnown || !clip.Equals(_clipBounds) || !_clipShown)
		{
			_clipBounds = clip;
			EdgeNative.SetWindowPos(
				_clipHwnd, IntPtr.Zero, clip.Left, clip.Top, clip.Right - clip.Left, clip.Bottom - clip.Top,
				SwpNoZOrder | SwpNoActivate | SwpShowWindow);
			_clipShown = true;
		}
		if (!_boundsKnown || !inside.Equals(_bounds))
		{
			_bounds = inside;
			_boundsKnown = true;
			controller.put_Bounds(inside);
		}
		SetControllerVisible(true);
	}

	void SetControllerVisible(bool visible)
	{
		if (visible == _controllerVisible || _controller == null)
			return;
		_controllerVisible = visible;
		_controller.put_IsVisible(visible);
	}

	// The element's rectangle in the HWND's client pixels: GTK widget bounds in the native, plus the offset of the
	// surface inside the native (client-side shadows), times the surface scale.
	// "clip" is the part of it that no ancestor with hidden overflow (ScrolledWindow, Viewport, ...) cuts off.
	bool TryComputeBounds(out NativeRect bounds, out NativeRect clip)
	{
		bounds = default;
		clip = default;
		IntPtr widget = _placeholder.Handle;
		IntPtr native = EdgeNative.WidgetGetNative(widget);
		if (native == IntPtr.Zero || !_placeholder.IsMapped)
			return false;
		IntPtr surface = EdgeNative.NativeGetSurface(native);
		if (surface == IntPtr.Zero || !EdgeNative.WidgetComputeBounds(widget, native, out var rect))
			return false;
		EdgeNative.NativeGetSurfaceTransform(native, out double tx, out double ty);
		double scale = EdgeNative.SurfaceGetScale(surface);
		if (scale <= 0)
			scale = 1;
		bounds = ToPixels(rect, tx, ty, scale);
		clip = bounds;
		for (IntPtr parent = EdgeNative.WidgetGetParent(widget); parent != IntPtr.Zero && parent != native;
			parent = EdgeNative.WidgetGetParent(parent))
		{
			const int OverflowHidden = 1;
			if (EdgeNative.WidgetGetOverflow(parent) != OverflowHidden
				|| !EdgeNative.WidgetComputeBounds(parent, native, out var ancestor))
				continue;
			var cut = ToPixels(ancestor, tx, ty, scale);
			clip = new NativeRect
			{
				Left = Math.Max(clip.Left, cut.Left), Top = Math.Max(clip.Top, cut.Top),
				Right = Math.Min(clip.Right, cut.Right), Bottom = Math.Min(clip.Bottom, cut.Bottom),
			};
		}
		return bounds.Right > bounds.Left && bounds.Bottom > bounds.Top
			&& clip.Right > clip.Left && clip.Bottom > clip.Top;
	}

	static NativeRect ToPixels(EdgeNative.GrapheneRect rect, double tx, double ty, double scale) => new NativeRect
	{
		Left = (int)Math.Round((rect.X + tx) * scale),
		Top = (int)Math.Round((rect.Y + ty) * scale),
		Right = (int)Math.Round((rect.X + rect.Width + tx) * scale),
		Bottom = (int)Math.Round((rect.Y + rect.Height + ty) * scale),
	};

	public void Navigate(string uri) => _core!.Navigate(uri);

	public void NavigateToString(string html) => _core!.NavigateToString(html);

	public Task<string> ExecuteScriptAsync(string javaScript)
	{
		var source = new TaskCompletionSource<string>();
		_core!.ExecuteScript(javaScript, new EdgeCompletion((hr, json) =>
		{
			if (hr < 0)
				source.TrySetException(Marshal.GetExceptionForHR(hr) ?? new COMException("ExecuteScript failed.", hr));
			else
				source.TrySetResult(json as string ?? "null");
		}));
		return source.Task;
	}

	public void PostWebMessageAsJson(string json) => _core!.PostWebMessageAsJson(json);

	public void PostWebMessageAsString(string message) => _core!.PostWebMessageAsString(message);

	public Task<string> AddScriptToExecuteOnDocumentCreatedAsync(string javaScript)
	{
		var source = new TaskCompletionSource<string>();
		_core!.AddScriptToExecuteOnDocumentCreated(javaScript, new EdgeCompletion((hr, id) =>
		{
			if (hr < 0)
				source.TrySetException(Marshal.GetExceptionForHR(hr) ?? new COMException("AddScript failed.", hr));
			else
				source.TrySetResult(id as string ?? string.Empty);
		}));
		return source.Task;
	}

	public void RemoveScriptToExecuteOnDocumentCreated(string id) => _core!.RemoveScriptToExecuteOnDocumentCreated(id);

	public void GoBack() => _core!.GoBack();

	public void GoForward() => _core!.GoForward();

	public void Reload() => _core!.Reload();

	public void Stop() => _core!.Stop();

	public void SetVirtualHostNameToFolderMapping(string hostName, string folderPath, int accessKind) =>
		((ICoreWebView2_3)_core!).SetVirtualHostNameToFolderMapping(hostName, folderPath, accessKind);

	public void ClearVirtualHostNameToFolderMapping(string hostName) =>
		((ICoreWebView2_3)_core!).ClearVirtualHostNameToFolderMapping(hostName);

	public void ApplySettings(WebViewEngineSettings settings)
	{
		_settings = settings;
		if (_core == null)
			return;
		var s = _core.get_Settings();
		s.put_IsScriptEnabled(settings.IsScriptEnabled);
		s.put_IsWebMessageEnabled(settings.IsWebMessageEnabled);
		s.put_AreDefaultContextMenusEnabled(settings.AreDefaultContextMenusEnabled);
		s.put_AreDevToolsEnabled(settings.AreDevToolsEnabled);
		s.put_IsZoomControlEnabled(settings.IsZoomControlEnabled);
		s.put_AreDefaultScriptDialogsEnabled(settings.AreDefaultScriptDialogsEnabled);
		if (settings.UserAgent.Length != 0 && s is ICoreWebView2Settings2 s2)
			s2.put_UserAgent(settings.UserAgent);
	}

	public void SetDefaultBackgroundColor(uint argb)
	{
		_background = argb;
		ApplyBackground(argb);
	}

	// WebView2 accepts only an alpha of 0 or 255.
	void ApplyBackground(uint argb)
	{
		if (_controller is not ICoreWebView2Controller2 controller)
			return;
		try
		{
			controller.put_DefaultBackgroundColor(new CoreWebView2Color
			{
				A = (byte)(argb >> 24), R = (byte)(argb >> 16), G = (byte)(argb >> 8), B = (byte)argb,
			});
		}
		catch (Exception e) when (e is COMException || e is ArgumentException)
		{
			System.Diagnostics.Debug.WriteLine("WebView2 rejected the background color: " + e.Message);
		}
	}

	static void CloseController(ICoreWebView2Controller? controller)
	{
		if (controller == null)
			return;
		try
		{
			controller.Close();
		}
		catch (COMException)
		{
		}
		Marshal.FinalReleaseComObject(controller);
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		DetachClock();
		_initialized.TrySetCanceled();
		var controller = _controller;
		var core = _core;
		var environment = _environment;
		_controller = null;
		_core = null;
		_environment = null;
		CloseController(controller);
		if (core != null)
			Marshal.FinalReleaseComObject(core);
		if (environment != null)
			Marshal.FinalReleaseComObject(environment);
		if (_hwnd != IntPtr.Zero && _subclass != null)
			EdgeNative.RemoveWindowSubclass(_hwnd, _subclass, (UIntPtr)1);
		if (_clipHwnd != IntPtr.Zero)
		{
			EdgeNative.DestroyWindow(_clipHwnd);
			_clipHwnd = IntPtr.Zero;
		}
	}
}
