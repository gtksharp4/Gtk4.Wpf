using System;
using Windows.Foundation;

namespace Windows.UI.Core;

public enum CoreWindowActivationState
{
	CodeActivated = 0,
	Deactivated = 1,
	PointerActivated = 2,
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

/// <summary>
/// The core window of a view: one per <see cref="Windows.UI.Xaml.Window"/>, over the same GTK toplevel. It carries the
/// size, visibility, activation and dispatcher; the input events (keys, pointer) are not raised on it, the XAML
/// element tree receives them.
/// </summary>
public sealed class CoreWindow
{
	readonly Windows.UI.Xaml.Window _window;

	internal CoreWindow(Windows.UI.Xaml.Window window)
	{
		_window = window;
	}

	public Rect Bounds => _window.Bounds;

	public CoreDispatcher Dispatcher => _window.Dispatcher;

	public bool Visible => _window.Visible;

	public bool IsInputEnabled { get; set; } = true;

	public event TypedEventHandler<CoreWindow, WindowActivatedEventArgs>? Activated;

	public event TypedEventHandler<CoreWindow, CoreWindowEventArgs>? Closed;

	public event TypedEventHandler<CoreWindow, WindowSizeChangedEventArgs>? SizeChanged;

	public event TypedEventHandler<CoreWindow, VisibilityChangedEventArgs>? VisibilityChanged;

	public void Activate() => _window.Activate();

	public void Close() => _window.Close();

	internal void RaiseActivated(CoreWindowActivationState state) =>
		Activated?.Invoke(this, new WindowActivatedEventArgs(state));

	internal void RaiseClosed(CoreWindowEventArgs args) => Closed?.Invoke(this, args);

	internal void RaiseSizeChanged(WindowSizeChangedEventArgs args) => SizeChanged?.Invoke(this, args);

	internal void RaiseVisibilityChanged(VisibilityChangedEventArgs args) => VisibilityChanged?.Invoke(this, args);

	/// <summary>The window of the calling thread, or null before one exists.</summary>
	public static CoreWindow? GetForCurrentThread() => Windows.UI.Xaml.Window.Current?.CoreWindow;
}
