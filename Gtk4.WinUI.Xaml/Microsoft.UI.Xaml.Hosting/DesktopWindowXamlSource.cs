using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Composition;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using global::Windows.Foundation;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Hosting;

/// <summary>
/// Hosts XAML content in a window identified by a <see cref="WindowId"/>. On this layer the id must be that of a
/// <see cref="Window"/> (or its <c>AppWindow</c>): the content is shown in that window's overlay, at the place and size
/// the <see cref="SiteBridge"/> is given with <c>MoveAndResize</c> (device pixels in the client area) and while it is
/// shown with <c>Show</c>; the window's own content stays below it. An id that is not a window of the layer makes
/// <see cref="Initialize"/> throw <see cref="ArgumentException"/>. Content set before <see cref="Initialize"/> is kept
/// and shown after it.
/// <see cref="NavigateFocus"/> moves focus into the content; <see cref="TakeFocusRequested"/> is raised when Tab,
/// Shift+Tab or an arrow key would leave the content (and is handled so focus stays until the host moves it).
/// <see cref="SystemBackdrop"/> and <see cref="ShouldConstrainPopupsToWorkArea"/> are kept and read back: the
/// backdrop needs a composition surface behind the content that the overlay host does not have, and popups are
/// constrained to their window by the layer.
/// </summary>
public class DesktopWindowXamlSource : IDisposable
{
	ContentIsland? _island;
	DesktopChildSiteBridge? _bridge;
	XamlContentHost? _host;
	UIElement? _content;
	SystemBackdrop? _backdrop;
	XamlSourceFocusNavigationRequest? _pendingRequest;
	bool _disposed;
	TypedEventHandler<DesktopWindowXamlSource, DesktopWindowXamlSourceGotFocusEventArgs>? _gotFocus;
	TypedEventHandler<DesktopWindowXamlSource, DesktopWindowXamlSourceTakeFocusRequestedEventArgs>? _takeFocusRequested;

	public DesktopWindowXamlSource()
	{
	}


	public UIElement Content
	{
		get => _content!;
		set
		{
			ThrowIfDisposed();
			_content = value;
			if (_host != null)
				_host.Content = value;
		}
	}

	/// <summary>Whether keyboard focus is inside the content.</summary>
	public bool HasFocus => _host != null && _host.Element.IsKeyboardFocusWithin;

	public bool ShouldConstrainPopupsToWorkArea { get; set; } = true;

	/// <summary>The bridge that places the content; null until <see cref="Initialize"/>.</summary>
	public DesktopChildSiteBridge SiteBridge => _bridge!;

	public SystemBackdrop SystemBackdrop
	{
		get => _backdrop!;
		set
		{
			ThrowIfDisposed();
			_backdrop = value;
		}
	}

	public event TypedEventHandler<DesktopWindowXamlSource, DesktopWindowXamlSourceGotFocusEventArgs> GotFocus
	{
		add => _gotFocus += value;
		remove => _gotFocus -= value;
	}

	public event TypedEventHandler<DesktopWindowXamlSource, DesktopWindowXamlSourceTakeFocusRequestedEventArgs>
		TakeFocusRequested
	{
		add => _takeFocusRequested += value;
		remove => _takeFocusRequested -= value;
	}

	/// <exception cref="ArgumentException">The id is not that of a window of this layer.</exception>
	/// <exception cref="InvalidOperationException">The source is already initialized.</exception>
	/// <exception cref="ObjectDisposedException">The source was disposed.</exception>
	public void Initialize(WindowId parentWindowId)
	{
		ThrowIfDisposed();
		if (_bridge != null)
			throw new InvalidOperationException("The DesktopWindowXamlSource is already initialized.");
		var compositor = Hosting.CompositorSource.Shared;
		var bridge = DesktopChildSiteBridge.Create(compositor, parentWindowId);
		var island = ContentIsland.Create(compositor.CreateContainerVisual());
		bridge.Connect(island);
		_bridge = bridge;
		_island = island;
		_host = new XamlContentHost(island) { Content = _content };
		_host.Element.GotKeyboardFocus += OnGotKeyboardFocus;
		_host.Departing += OnDeparting;
		bridge.Closed += Dispose;
		SiteBridgeZOrder.Track(bridge.Core.Window, bridge.Core, _host.Element);
	}

	/// <summary>
	/// Moves focus into the content: the first focusable element for <c>Programmatic</c>, <c>Restore</c> and
	/// <c>First</c>, the last one for <c>Last</c>, and for a direction the nearest one to <c>HintRect</c> in that
	/// direction (the first one when there is none). <see cref="GotFocus"/> is raised when focus entered.
	/// </summary>
	public XamlSourceFocusNavigationResult NavigateFocus(XamlSourceFocusNavigationRequest request)
	{
		ThrowIfDisposed();
		if (request == null)
			throw new ArgumentNullException(nameof(request));
		if (_host == null)
			return new XamlSourceFocusNavigationResult(false);
		_pendingRequest = request;
		try
		{
			var result = _host.MoveFocusInto(KindOf(request.Reason), request.HintRect);
			return new XamlSourceFocusNavigationResult(result == global::Microsoft.UI.Input.FocusNavigationResult.Moved);
		}
		finally
		{
			_pendingRequest = null;
		}
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		if (_host != null)
		{
			_host.Element.GotKeyboardFocus -= OnGotKeyboardFocus;
			_host.Departing -= OnDeparting;
			SiteBridgeZOrder.Untrack(_host.Element);
		}
		_bridge?.Dispose();
		_host?.Dispose();
		_island?.Dispose();
	}

	void ThrowIfDisposed()
	{
		if (_disposed)
			throw new ObjectDisposedException(nameof(DesktopWindowXamlSource));
	}

	void OnGotKeyboardFocus(object sender, WpfInput.KeyboardFocusChangedEventArgs e)
	{
		// Only when focus enters from outside, not on each move between the elements of the content.
		if (e.OldFocus is Wpf.DependencyObject old && _host!.Element.IsAncestorOf(old))
			return;
		_gotFocus?.Invoke(this, new DesktopWindowXamlSourceGotFocusEventArgs(
			_pendingRequest ?? new XamlSourceFocusNavigationRequest(XamlSourceFocusNavigationReason.Programmatic)));
	}

	bool OnDeparting(FocusKind kind, Rect hint)
	{
		if (_takeFocusRequested == null)
			return false;
		_takeFocusRequested(this, new DesktopWindowXamlSourceTakeFocusRequestedEventArgs(
			new XamlSourceFocusNavigationRequest(ReasonOf(kind), hint)));
		return true;
	}

	static FocusKind KindOf(XamlSourceFocusNavigationReason reason) => reason switch
	{
		XamlSourceFocusNavigationReason.Last => FocusKind.Last,
		XamlSourceFocusNavigationReason.Left => FocusKind.Left,
		XamlSourceFocusNavigationReason.Up => FocusKind.Up,
		XamlSourceFocusNavigationReason.Right => FocusKind.Right,
		XamlSourceFocusNavigationReason.Down => FocusKind.Down,
		_ => FocusKind.First,
	};

	static XamlSourceFocusNavigationReason ReasonOf(FocusKind kind) => kind switch
	{
		FocusKind.Last => XamlSourceFocusNavigationReason.Last,
		FocusKind.Left => XamlSourceFocusNavigationReason.Left,
		FocusKind.Up => XamlSourceFocusNavigationReason.Up,
		FocusKind.Right => XamlSourceFocusNavigationReason.Right,
		FocusKind.Down => XamlSourceFocusNavigationReason.Down,
		_ => XamlSourceFocusNavigationReason.First,
	};
}

/// <summary>Keeps the overlay hosts of the bridges of a window in the z-order of the bridges.</summary>
static class SiteBridgeZOrder
{
	static readonly Dictionary<SiteBridgeCore, Wpf.Controls.Grid> Hosts = new Dictionary<SiteBridgeCore, Wpf.Controls.Grid>();
	static bool _subscribed;

	public static void Track(Window window, SiteBridgeCore core, Wpf.Controls.Grid host)
	{
		Hosts[core] = host;
		if (_subscribed)
			return;
		_subscribed = true;
		SiteBridgeCore.ZOrderChanged += w =>
		{
			var ordered = SiteBridgeCore.Of(w).Where(Hosts.ContainsKey).Select(c => Hosts[c]).ToList();
			if (ordered.Count > 1)
				XamlContentHost.ApplyZOrder(w, ordered);
		};
	}

	public static void Untrack(Wpf.Controls.Grid host)
	{
		foreach (var pair in Hosts.Where(p => ReferenceEquals(p.Value, host)).ToList())
			Hosts.Remove(pair.Key);
	}
}
