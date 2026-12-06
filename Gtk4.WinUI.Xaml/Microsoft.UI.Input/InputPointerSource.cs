using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using global::Windows.Foundation;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

/// <summary>
/// The pointer of an island. GTK input reaches the layer as mouse events, so <see cref="DeviceKinds"/> is Mouse. The
/// events are raised from the mouse events of the window that hosts the island, before the elements see them (a
/// handler that sets Handled keeps the event from them), with points relative to the window content. PointerRoutedTo,
/// PointerRoutedAway and PointerRoutedReleased belong to pointers handed between nested islands and are never raised.
/// <see cref="Cursor"/> is the cursor of the window content; an element with its own cursor shows that one.
/// </summary>
public sealed class InputPointerSource : InputObject
{
	static readonly ConditionalWeakTable<ContentIsland, InputPointerSource> _sources =
		new ConditionalWeakTable<ContentIsland, InputPointerSource>();

	static uint _frame;

	readonly Window? _window;
	InputCursor? _cursor;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _captureLost;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _entered;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _exited;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _moved;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _pressed;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _released;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _wheel;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _routedTo;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _routedAway;
	TypedEventHandler<InputPointerSource, PointerEventArgs>? _routedReleased;

	InputPointerSource(Window? window)
	{
		_window = window;
		if (window == null)
			return;
		var peer = window.Peer;
		peer.AddHandler(Wpf.UIElement.PreviewMouseDownEvent, new WpfInput.MouseButtonEventHandler((s, e) =>
			Raise(_pressed, e, KindOf(e, true), 0)), true);
		peer.AddHandler(Wpf.UIElement.PreviewMouseUpEvent, new WpfInput.MouseButtonEventHandler((s, e) =>
			Raise(_released, e, KindOf(e, false), 0)), true);
		peer.AddHandler(Wpf.UIElement.PreviewMouseMoveEvent, new WpfInput.MouseEventHandler((s, e) =>
			Raise(_moved, e, PointerUpdateKind.Other, 0)), true);
		peer.AddHandler(Wpf.UIElement.PreviewMouseWheelEvent, new WpfInput.MouseWheelEventHandler((s, e) =>
			Raise(_wheel, e, PointerUpdateKind.Other, e.Delta)), true);
		peer.AddHandler(Wpf.UIElement.MouseEnterEvent, new WpfInput.MouseEventHandler((s, e) =>
			Raise(_entered, e, PointerUpdateKind.Other, 0)), true);
		peer.AddHandler(Wpf.UIElement.MouseLeaveEvent, new WpfInput.MouseEventHandler((s, e) =>
			Raise(_exited, e, PointerUpdateKind.Other, 0)), true);
		peer.AddHandler(Wpf.UIElement.LostMouseCaptureEvent, new WpfInput.MouseEventHandler((s, e) =>
			Raise(_captureLost, e, PointerUpdateKind.Other, 0)), true);
	}

	public static InputPointerSource GetForIsland(ContentIsland island)
	{
		if (island == null)
			throw new ArgumentNullException(nameof(island));
		return _sources.GetValue(island, key => new InputPointerSource(key.RootWindow));
	}

	/// <summary>The cursor of the island; null leaves each element to its own cursor and then the default.</summary>
	public InputCursor Cursor
	{
		get => _cursor!;
		set
		{
			_cursor = value;
			if (_window != null)
				_window.Peer.Cursor = value?.ToWpf();
		}
	}

	public InputPointerSourceDeviceKinds DeviceKinds => InputPointerSourceDeviceKinds.Mouse;

	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerCaptureLost
	{
		add => _captureLost += value;
		remove => _captureLost -= value;
	}

	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerEntered
	{
		add => _entered += value;
		remove => _entered -= value;
	}

	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerExited
	{
		add => _exited += value;
		remove => _exited -= value;
	}

	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerMoved
	{
		add => _moved += value;
		remove => _moved -= value;
	}

	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerPressed
	{
		add => _pressed += value;
		remove => _pressed -= value;
	}

	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerReleased
	{
		add => _released += value;
		remove => _released -= value;
	}

	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerWheelChanged
	{
		add => _wheel += value;
		remove => _wheel -= value;
	}

	/// <summary>Never raised: the layer hands no pointer between islands.</summary>
	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerRoutedAway
	{
		add => _routedAway += value;
		remove => _routedAway -= value;
	}

	/// <summary>Never raised: the layer hands no pointer between islands.</summary>
	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerRoutedReleased
	{
		add => _routedReleased += value;
		remove => _routedReleased -= value;
	}

	/// <summary>Never raised: the layer hands no pointer between islands.</summary>
	public event TypedEventHandler<InputPointerSource, PointerEventArgs> PointerRoutedTo
	{
		add => _routedTo += value;
		remove => _routedTo -= value;
	}

	static PointerUpdateKind KindOf(WpfInput.MouseButtonEventArgs e, bool pressed) => e.ChangedButton switch
	{
		WpfInput.MouseButton.Left => pressed ? PointerUpdateKind.LeftButtonPressed : PointerUpdateKind.LeftButtonReleased,
		WpfInput.MouseButton.Right =>
			pressed ? PointerUpdateKind.RightButtonPressed : PointerUpdateKind.RightButtonReleased,
		WpfInput.MouseButton.Middle =>
			pressed ? PointerUpdateKind.MiddleButtonPressed : PointerUpdateKind.MiddleButtonReleased,
		WpfInput.MouseButton.XButton1 => pressed ? PointerUpdateKind.XButton1Pressed : PointerUpdateKind.XButton1Released,
		WpfInput.MouseButton.XButton2 => pressed ? PointerUpdateKind.XButton2Pressed : PointerUpdateKind.XButton2Released,
		_ => PointerUpdateKind.Other,
	};

	void Raise(
		TypedEventHandler<InputPointerSource, PointerEventArgs>? handler, WpfInput.MouseEventArgs e,
		PointerUpdateKind kind, int wheel)
	{
		if (handler == null)
			return;
		var position = e.GetPosition(_window!.Peer);
		var properties = new PointerPointProperties(e, kind, wheel);
		var point = new PointerPoint(
			new Point(position.X, position.Y), properties, e.LeftButton == WpfInput.MouseButtonState.Pressed, ++_frame);
		var args = new PointerEventArgs(point, KeyMap.ToModifiers(WpfInput.Keyboard.Modifiers));
		handler(this, args);
		if (args.Handled && e.RoutedEvent != null && e.RoutedEvent.RoutingStrategy == Wpf.RoutingStrategy.Tunnel)
			e.Handled = true;
	}
}
