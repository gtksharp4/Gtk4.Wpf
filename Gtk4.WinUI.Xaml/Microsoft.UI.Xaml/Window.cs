using System;
using System.Collections.Generic;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>A top-level window: not an element, it hosts one through its content.</summary>
[Markup.ContentProperty(Name = "Content")]
public partial class Window
{
	readonly Wpf.Window _peer = new Wpf.Window();
	UIElement? _content;
	string _title = string.Empty;
	bool _registered;
	bool _closed;
	TypedEventHandler<object, WindowEventArgs>? _closedHandlers;
	TypedEventHandler<object, WindowActivatedEventArgs>? _activatedHandlers;

	public Window()
	{
		AppWindow = new AppWindow(_peer);
		InitTheme();
		_peer.Closing += OnPeerClosing;
		_peer.Closed += OnPeerClosed;
		_peer.Activated += (s, e) => RaiseActivated(WindowActivationState.CodeActivated);
		_peer.Deactivated += (s, e) => RaiseActivated(WindowActivationState.Deactivated);
	}

	/// <summary>Always null in desktop WinUI.</summary>
	public static Window Current => null!;

	public UIElement Content
	{
		get => _content!;
		set
		{
			if (ReferenceEquals(_content, value))
				return;
			_peer.Content = value?.Peer;
			_content = value;
		}
	}

	public string Title
	{
		get => _title;
		set
		{
			_title = value ?? string.Empty;
			_peer.Title = _title;
		}
	}

	public bool ExtendsContentIntoTitleBar { get; set; }

	/// <summary>Accepted and ignored: GTK has no Mica backdrop.</summary>
	public SystemBackdrop SystemBackdrop { get; set; } = null!;

	public AppWindow AppWindow { get; }

	public Rect Bounds => new Rect(0.0, 0.0, Math.Max(0.0, _peer.ActualWidth), Math.Max(0.0, _peer.ActualHeight));

	public bool Visible => _peer.IsVisible;

	readonly DispatcherQueue? _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

	public DispatcherQueue DispatcherQueue => _dispatcherQueue!;

	public event TypedEventHandler<object, WindowEventArgs> Closed
	{
		add => _closedHandlers += value;
		remove => _closedHandlers -= value;
	}

	public event TypedEventHandler<object, WindowActivatedEventArgs> Activated
	{
		add => _activatedHandlers += value;
		remove => _activatedHandlers -= value;
	}

	/// <summary>Test seam: show without taking focus.</summary>
	internal bool NoActivate { get; set; }

	internal Wpf.Window Peer => _peer;

	internal UIElement? TitleBarElement { get; private set; }

	internal IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			if (_content != null)
				yield return _content;
		}
	}

	public void Activate()
	{
		if (_closed)
			throw new InvalidOperationException("The window is closed.");
		if (!_registered)
		{
			_registered = true;
			Application.Current?.RegisterWindow(this);
		}
		if (NoActivate)
			_peer.ShowActivated = false;
		_peer.Show();
		if (!NoActivate)
			_peer.Activate();
	}

	public void Close()
	{
		if (_closed)
			return;
		_peer.Close();
	}

	public void SetTitleBar(UIElement titleBar) => TitleBarElement = titleBar;

	void RaiseActivated(WindowActivationState state) =>
		_activatedHandlers?.Invoke(this, new WindowActivatedEventArgs(state));

	void OnPeerClosing(object? sender, System.ComponentModel.CancelEventArgs e)
	{
		var args = new WindowEventArgs();
		_closedHandlers?.Invoke(this, args);
		if (args.Handled)
			e.Cancel = true;
	}

	void OnPeerClosed(object? sender, EventArgs e)
	{
		_closed = true;
		if (_registered)
			Application.Current?.UnregisterWindow(this);
	}
}
