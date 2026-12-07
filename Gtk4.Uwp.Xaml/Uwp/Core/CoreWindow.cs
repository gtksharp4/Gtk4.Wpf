using System;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace Windows.UI.Core;

public enum CoreWindowActivationState
{
	CodeActivated = 0,
	Deactivated = 1,
	PointerActivated = 2,
}

public enum CoreWindowActivationMode
{
	None = 0,
	Deactivated = 1,
	ActivatedNotForeground = 2,
	ActivatedInForeground = 3,
}

public enum CoreWindowFlowDirection
{
	LeftToRight = 0,
	RightToLeft = 1,
}

public sealed class CoreWindowEventArgs
{
	internal CoreWindowEventArgs()
	{
	}

	public bool Handled { get; set; }
}

public sealed class WindowActivatedEventArgs
{
	internal WindowActivatedEventArgs(CoreWindowActivationState state)
	{
		WindowActivationState = state;
	}

	public bool Handled { get; set; }

	public CoreWindowActivationState WindowActivationState { get; }
}

public sealed class WindowSizeChangedEventArgs
{
	internal WindowSizeChangedEventArgs(Size size)
	{
		Size = size;
	}

	public bool Handled { get; set; }

	public Size Size { get; }
}

public sealed class VisibilityChangedEventArgs
{
	internal VisibilityChangedEventArgs(bool visible)
	{
		Visible = visible;
	}

	public bool Handled { get; set; }

	public bool Visible { get; }
}

public sealed class InputEnabledEventArgs
{
	internal InputEnabledEventArgs(bool inputEnabled)
	{
		InputEnabled = inputEnabled;
	}

	public bool Handled { get; set; }

	public bool InputEnabled { get; }
}

/// <summary>
/// The core window of a view: one per <see cref="Windows.UI.Xaml.Window"/>, over the same GTK toplevel. Size,
/// visibility, activation and the dispatcher come from the toplevel. The key and pointer events are raised from the
/// window's input before the element tree sees it, as a UWP CoreWindow sees input first: a handler that sets Handled
/// keeps the event from the elements. GTK input reaches the layer as keyboard and mouse events, so every pointer is
/// a mouse (see <c>CoreWindow.Input.cs</c>).
/// </summary>
public sealed partial class CoreWindow
{
	readonly Windows.UI.Xaml.Window _window;
	CoreCursor _cursor = new CoreCursor(CoreCursorType.Arrow, 0);
	bool _inputEnabled = true;
	CoreWindowActivationMode _activationMode = CoreWindowActivationMode.None;
	TypedEventHandler<CoreWindow, InputEnabledEventArgs>? _inputEnabledChanged;

	internal CoreWindow(Windows.UI.Xaml.Window window)
	{
		_window = window;
		HookInput(window.Peer);
	}

	public Rect Bounds => _window.Bounds;

	public CoreDispatcher Dispatcher => _window.Dispatcher;

	/// <summary>The dispatcher queue of the UI thread (the layer has one UI thread for every view).</summary>
	public global::Windows.System.DispatcherQueue DispatcherQueue =>
		global::Windows.System.DispatcherQueue.GetForCurrentThread()!;

	public bool Visible => _window.Visible;

	/// <summary>When false the window ignores key and pointer input; <see cref="InputEnabled"/> is raised on a change.</summary>
	public bool IsInputEnabled
	{
		get => _inputEnabled;
		set
		{
			if (_inputEnabled == value)
				return;
			_inputEnabled = value;
			_inputEnabledChanged?.Invoke(this, new InputEnabledEventArgs(value));
		}
	}

	/// <summary>The cursor shown over the window content; null leaves each element to its own cursor.</summary>
	public CoreCursor PointerCursor
	{
		get => _cursor;
		set
		{
			_cursor = value;
			_window.Peer.Cursor = value == null ? null : CursorOf(value.Type);
		}
	}

	/// <summary>The last pointer position over the window content, in DIPs. Setting it only records the value.</summary>
	public Point PointerPosition { get; set; }

	public CoreWindowActivationMode ActivationMode => _activationMode;

	/// <summary>Stored; the layout follows the FlowDirection of the elements.</summary>
	public CoreWindowFlowDirection FlowDirection { get; set; } = CoreWindowFlowDirection.LeftToRight;

	/// <summary>Per-window storage for the app; the layer reads nothing from it.</summary>
	public IPropertySet CustomProperties { get; } = new PropertySet();

	public event TypedEventHandler<CoreWindow, WindowActivatedEventArgs>? Activated;

	public event TypedEventHandler<CoreWindow, CoreWindowEventArgs>? Closed;

	public event TypedEventHandler<CoreWindow, WindowSizeChangedEventArgs>? SizeChanged;

	public event TypedEventHandler<CoreWindow, VisibilityChangedEventArgs>? VisibilityChanged;

	public event TypedEventHandler<CoreWindow, InputEnabledEventArgs> InputEnabled
	{
		add => _inputEnabledChanged += value;
		remove => _inputEnabledChanged -= value;
	}

	public void Activate() => _window.Activate();

	public void Close() => _window.Close();

	internal void RaiseActivated(CoreWindowActivationState state)
	{
		_activationMode = state == CoreWindowActivationState.Deactivated
			? CoreWindowActivationMode.Deactivated
			: CoreWindowActivationMode.ActivatedInForeground;
		Activated?.Invoke(this, new WindowActivatedEventArgs(state));
	}

	internal void RaiseClosed(CoreWindowEventArgs args) => Closed?.Invoke(this, args);

	internal void RaiseSizeChanged(WindowSizeChangedEventArgs args) => SizeChanged?.Invoke(this, args);

	internal void RaiseVisibilityChanged(VisibilityChangedEventArgs args) => VisibilityChanged?.Invoke(this, args);

	/// <summary>The window of the calling thread (the view whose callback is running), or null before one exists.</summary>
	public static CoreWindow? GetForCurrentThread() => Windows.UI.Xaml.Window.Current?.CoreWindow;
}
