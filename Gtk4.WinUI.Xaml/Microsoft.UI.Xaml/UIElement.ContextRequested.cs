using System;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	TypedEventHandler<UIElement, ContextRequestedEventArgs>? _contextRequested;
	TypedEventHandler<UIElement, RoutedEventArgs>? _contextCanceled;
	bool _contextHooked;
	object? _lastContextTap;
	bool _lastContextTapHandled;

	/// <summary>
	/// Raised for a right click, the Menu key or Shift+F10, before the <see cref="ContextFlyout"/> is shown; a
	/// handler that sets Handled keeps the flyout from opening.
	/// </summary>
	public event TypedEventHandler<UIElement, ContextRequestedEventArgs> ContextRequested
	{
		add { _contextRequested += value; HookContext(); }
		remove => _contextRequested -= value;
	}

	/// <summary>
	/// Accepted and raised when a context request is cancelled (<see cref="CancelContextRequest"/>), as WinUI does
	/// when a press that began a context gesture is released elsewhere.
	/// </summary>
	public event TypedEventHandler<UIElement, RoutedEventArgs> ContextCanceled
	{
		add => _contextCanceled += value;
		remove => _contextCanceled -= value;
	}

	internal void CancelContextRequest() =>
		_contextCanceled?.Invoke(this, new RoutedEventArgs { OriginalSource = this });

	void HookContext()
	{
		if (_contextHooked)
			return;
		_contextHooked = true;
		RightTapped += (s, e) =>
		{
			if (RaiseContextRequested(e))
				e.Handled = true;
		};
		Peer.KeyDown += OnContextKey;
	}

	void OnContextKey(object sender, WpfInput.KeyEventArgs e)
	{
		bool menu = e.Key == WpfInput.Key.Apps
			|| (e.Key == WpfInput.Key.F10 && (WpfInput.Keyboard.Modifiers & WpfInput.ModifierKeys.Shift) != 0);
		if (!menu || e.Handled)
			return;
		var args = new ContextRequestedEventArgs { OriginalSource = OriginalOf(e.OriginalSource) };
		_contextRequested?.Invoke(this, args);
		InvokeHandledToo(ContextRequestedEvent, args);
		if (args.Handled)
		{
			e.Handled = true;
			InvokeHandledTooAbove(this, ContextRequestedEvent, args);
		}
	}

	/// <summary>Raises ContextRequested for a right tap (once per tap); true when a handler handled it.</summary>
	bool RaiseContextRequested(RightTappedRoutedEventArgs tap)
	{
		if (ReferenceEquals(_lastContextTap, tap))
			return _lastContextTapHandled;
		var args = new ContextRequestedEventArgs { Position = tap.GetPosition(this), Origin = this, OriginalSource = tap.OriginalSource };
		_contextRequested?.Invoke(this, args);
		InvokeHandledToo(ContextRequestedEvent, args);
		if (args.Handled)
			InvokeHandledTooAbove(this, ContextRequestedEvent, args);
		_lastContextTap = tap;
		_lastContextTapHandled = args.Handled;
		return args.Handled;
	}

	/// <summary>
	/// Raises ContextRequested for an automation request (<c>AutomationPeer.ShowContextMenu</c>), with no position, on
	/// this element and its ancestors until a handler handles it; true when one did.
	/// </summary>
	internal bool RaiseContextRequestedFromAutomation()
	{
		var args = new ContextRequestedEventArgs { OriginalSource = this };
		for (DependencyObject? node = this; node != null; node = (node as FrameworkElement)?.ParentCore)
		{
			if (node is not UIElement element)
				continue;
			if (!args.Handled)
				element._contextRequested?.Invoke(element, args);
			element.InvokeHandledToo(ContextRequestedEvent, args);
		}
		return args.Handled;
	}

	/// <summary>The point of <paramref name="host"/> (window content coordinates) in this element's coordinates.</summary>
	internal Point HostToLocal(Point host)
	{
		var m = HostMatrix();
		return m.HasInverse ? m.Invert().Transform(host) : host;
	}
}
