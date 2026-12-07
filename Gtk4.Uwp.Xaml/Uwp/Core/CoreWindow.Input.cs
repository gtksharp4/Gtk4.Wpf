using System;
using Windows.Foundation;
using Windows.System;
using Windows.UI.Input;
using Windows.UI.Xaml.Input;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Windows.UI.Core;

// The input events of the core window. They hang off the tunnelling (Preview) events of the toplevel, which run before
// the elements see the event and also see events an element already handled, so a handler that sets Handled keeps the
// event from the element tree, as the CoreWindow of a UWP view does. Tests raise the same GTK-level events the
// engine's own input produces (key presses and mouse events on an element).
public sealed partial class CoreWindow
{
	static uint _frame;

	TypedEventHandler<CoreWindow, KeyEventArgs>? _keyDown;
	TypedEventHandler<CoreWindow, KeyEventArgs>? _keyUp;
	TypedEventHandler<CoreWindow, CharacterReceivedEventArgs>? _characterReceived;
	TypedEventHandler<CoreWindow, PointerEventArgs>? _pointerPressed;
	TypedEventHandler<CoreWindow, PointerEventArgs>? _pointerReleased;
	TypedEventHandler<CoreWindow, PointerEventArgs>? _pointerMoved;
	TypedEventHandler<CoreWindow, PointerEventArgs>? _pointerWheel;
	TypedEventHandler<CoreWindow, PointerEventArgs>? _pointerEntered;
	TypedEventHandler<CoreWindow, PointerEventArgs>? _pointerExited;
	TypedEventHandler<CoreWindow, PointerEventArgs>? _pointerCaptureLost;

	public event TypedEventHandler<CoreWindow, KeyEventArgs> KeyDown
	{
		add => _keyDown += value;
		remove => _keyDown -= value;
	}

	public event TypedEventHandler<CoreWindow, KeyEventArgs> KeyUp
	{
		add => _keyUp += value;
		remove => _keyUp -= value;
	}

	public event TypedEventHandler<CoreWindow, CharacterReceivedEventArgs> CharacterReceived
	{
		add => _characterReceived += value;
		remove => _characterReceived -= value;
	}

	public event TypedEventHandler<CoreWindow, PointerEventArgs> PointerPressed
	{
		add => _pointerPressed += value;
		remove => _pointerPressed -= value;
	}

	public event TypedEventHandler<CoreWindow, PointerEventArgs> PointerReleased
	{
		add => _pointerReleased += value;
		remove => _pointerReleased -= value;
	}

	public event TypedEventHandler<CoreWindow, PointerEventArgs> PointerMoved
	{
		add => _pointerMoved += value;
		remove => _pointerMoved -= value;
	}

	public event TypedEventHandler<CoreWindow, PointerEventArgs> PointerWheelChanged
	{
		add => _pointerWheel += value;
		remove => _pointerWheel -= value;
	}

	public event TypedEventHandler<CoreWindow, PointerEventArgs> PointerEntered
	{
		add => _pointerEntered += value;
		remove => _pointerEntered -= value;
	}

	public event TypedEventHandler<CoreWindow, PointerEventArgs> PointerExited
	{
		add => _pointerExited += value;
		remove => _pointerExited -= value;
	}

	public event TypedEventHandler<CoreWindow, PointerEventArgs> PointerCaptureLost
	{
		add => _pointerCaptureLost += value;
		remove => _pointerCaptureLost -= value;
	}

	/// <summary>Down while the engine saw the key pressed; the toggle state of Caps Lock and Num Lock is not tracked.</summary>
	public CoreVirtualKeyStates GetKeyState(VirtualKey virtualKey) =>
		IsDown(virtualKey) ? CoreVirtualKeyStates.Down : CoreVirtualKeyStates.None;

	/// <summary>The same as <see cref="GetKeyState"/>: the engine tracks one keyboard state, there is no separate hardware state.</summary>
	public CoreVirtualKeyStates GetAsyncKeyState(VirtualKey virtualKey) => GetKeyState(virtualKey);

	/// <summary>Captures the mouse to the window content until <see cref="ReleasePointerCapture"/>.</summary>
	public void SetPointerCapture() => _window.Peer.CaptureMouse();

	public void ReleasePointerCapture() => _window.Peer.ReleaseMouseCapture();

	static bool IsDown(VirtualKey key)
	{
		var modifiers = WpfInput.Keyboard.Modifiers;
		switch (key)
		{
			case VirtualKey.Control: return (modifiers & WpfInput.ModifierKeys.Control) != 0;
			case VirtualKey.Shift: return (modifiers & WpfInput.ModifierKeys.Shift) != 0;
			case VirtualKey.Menu: return (modifiers & WpfInput.ModifierKeys.Alt) != 0;
		}
		var wpf = KeyMap.ToWpfKey(key);
		return wpf != WpfInput.Key.None && WpfInput.Keyboard.IsKeyDown(wpf);
	}

	static bool Alt => (WpfInput.Keyboard.Modifiers & WpfInput.ModifierKeys.Alt) != 0;

	static ulong Now => (ulong)Environment.TickCount64 * 1000UL;

	void HookInput(Wpf.Window peer)
	{
		peer.AddHandler(Wpf.UIElement.PreviewKeyDownEvent,
			new WpfInput.KeyEventHandler((s, e) => OnKey(e, false)), true);
		peer.AddHandler(Wpf.UIElement.PreviewKeyUpEvent,
			new WpfInput.KeyEventHandler((s, e) => OnKey(e, true)), true);
		peer.AddHandler(Wpf.UIElement.PreviewTextInputEvent,
			new WpfInput.TextCompositionEventHandler((s, e) => OnText(e)), true);
		peer.AddHandler(Wpf.UIElement.PreviewMouseDownEvent, new WpfInput.MouseButtonEventHandler((s, e) =>
			OnPointer(_pointerPressed, e, ButtonKind(e, true), 0)), true);
		peer.AddHandler(Wpf.UIElement.PreviewMouseUpEvent, new WpfInput.MouseButtonEventHandler((s, e) =>
			OnPointer(_pointerReleased, e, ButtonKind(e, false), 0)), true);
		peer.AddHandler(Wpf.UIElement.PreviewMouseMoveEvent, new WpfInput.MouseEventHandler((s, e) =>
			OnPointer(_pointerMoved, e, PointerUpdateKind.Other, 0)), true);
		peer.AddHandler(Wpf.UIElement.PreviewMouseWheelEvent, new WpfInput.MouseWheelEventHandler((s, e) =>
			OnPointer(_pointerWheel, e, PointerUpdateKind.Other, e.Delta)), true);
		peer.AddHandler(Wpf.UIElement.MouseEnterEvent, new WpfInput.MouseEventHandler((s, e) =>
			OnPointer(_pointerEntered, e, PointerUpdateKind.Other, 0)), true);
		peer.AddHandler(Wpf.UIElement.MouseLeaveEvent, new WpfInput.MouseEventHandler((s, e) =>
			OnPointer(_pointerExited, e, PointerUpdateKind.Other, 0)), true);
		peer.AddHandler(Wpf.UIElement.LostMouseCaptureEvent, new WpfInput.MouseEventHandler((s, e) =>
			OnPointer(_pointerCaptureLost, e, PointerUpdateKind.Other, 0)), true);
	}

	void OnKey(WpfInput.KeyEventArgs e, bool up)
	{
		if (!_inputEnabled)
		{
			e.Handled = true;
			return;
		}
		var key = KeyMap.ToVirtualKey(e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key);
		bool system = Alt || key == VirtualKey.F10 || key is VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu;
		var status = new CorePhysicalKeyStatus(1u, 0u, false, Alt, false, up);
		var type = up
			? (system ? CoreAcceleratorKeyEventType.SystemKeyUp : CoreAcceleratorKeyEventType.KeyUp)
			: (system ? CoreAcceleratorKeyEventType.SystemKeyDown : CoreAcceleratorKeyEventType.KeyDown);
		var accelerator = new AcceleratorKeyEventArgs(key, status, type);
		Dispatcher.RaiseAcceleratorKeyActivated(accelerator);
		if (accelerator.Handled)
		{
			e.Handled = true;
			return;
		}
		var handler = up ? _keyUp : _keyDown;
		if (handler == null)
			return;
		var args = new KeyEventArgs(key, status, Now);
		handler(this, args);
		if (args.Handled)
			e.Handled = true;
	}

	void OnText(WpfInput.TextCompositionEventArgs e)
	{
		if (!_inputEnabled)
		{
			e.Handled = true;
			return;
		}
		if (_characterReceived == null || string.IsNullOrEmpty(e.Text))
			return;
		bool handled = false;
		foreach (char c in e.Text)
		{
			var args = new CharacterReceivedEventArgs(c, new CorePhysicalKeyStatus(1u, 0u, false, Alt, false, false));
			_characterReceived(this, args);
			handled |= args.Handled;
		}
		if (handled)
			e.Handled = true;
	}

	void OnPointer(
		TypedEventHandler<CoreWindow, PointerEventArgs>? handler, WpfInput.MouseEventArgs e, PointerUpdateKind kind,
		int wheel)
	{
		var position = e.GetPosition(_window.Peer);
		PointerPosition = new Point(position.X, position.Y);
		if (!_inputEnabled)
		{
			if (e.RoutedEvent?.RoutingStrategy == Wpf.RoutingStrategy.Tunnel)
				e.Handled = true;
			return;
		}
		if (handler == null)
			return;
		var properties = new PointerPointProperties(e, kind, wheel);
		var point = new PointerPoint(
			PointerPosition, properties, e.LeftButton == WpfInput.MouseButtonState.Pressed, ++_frame);
		var args = new PointerEventArgs(point, KeyMap.ToModifiers(WpfInput.Keyboard.Modifiers));
		handler(this, args);
		if (args.Handled && e.RoutedEvent?.RoutingStrategy == Wpf.RoutingStrategy.Tunnel)
			e.Handled = true;
	}

	static PointerUpdateKind ButtonKind(WpfInput.MouseButtonEventArgs e, bool pressed) => e.ChangedButton switch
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

	/// <summary>Pin and Person have no GTK counterpart and show the hand.</summary>
	static WpfInput.Cursor CursorOf(CoreCursorType type) => type switch
	{
		CoreCursorType.Arrow => WpfInput.Cursors.Arrow,
		CoreCursorType.Cross => WpfInput.Cursors.Cross,
		CoreCursorType.Hand => WpfInput.Cursors.Hand,
		CoreCursorType.Help => WpfInput.Cursors.Help,
		CoreCursorType.IBeam => WpfInput.Cursors.IBeam,
		CoreCursorType.SizeAll => WpfInput.Cursors.SizeAll,
		CoreCursorType.SizeNortheastSouthwest => WpfInput.Cursors.SizeNESW,
		CoreCursorType.SizeNorthSouth => WpfInput.Cursors.SizeNS,
		CoreCursorType.SizeNorthwestSoutheast => WpfInput.Cursors.SizeNWSE,
		CoreCursorType.SizeWestEast => WpfInput.Cursors.SizeWE,
		CoreCursorType.UniversalNo => WpfInput.Cursors.No,
		CoreCursorType.UpArrow => WpfInput.Cursors.UpArrow,
		CoreCursorType.Wait => WpfInput.Cursors.Wait,
		CoreCursorType.Custom => WpfInput.Cursors.Arrow,
		_ => WpfInput.Cursors.Hand,
	};
}
