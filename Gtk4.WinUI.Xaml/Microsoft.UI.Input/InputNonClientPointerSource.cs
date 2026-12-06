using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using global::Windows.Foundation;
using global::Windows.Graphics;

namespace Microsoft.UI.Input;

/// <summary>
/// The frame of a window as the layer's title bar draws it. The <see cref="NonClientRegionKind.Caption"/> rectangles
/// are those of <c>AppWindowTitleBar.SetDragRectangles</c> (one list, set from either side); the other regions keep the
/// rectangles an app set. A press, release or tap on the drawn minimize, maximize and close buttons raises the pointer
/// events with the button's region; a tap on the caption strip raises <see cref="CaptionTapped"/>.
/// <see cref="WindowRectChanged"/> follows every position or size change of the AppWindow, programmatic ones included,
/// and its <c>MoveSizeOperation</c> is a guess (Move, or SizeBottomRight for a size-only change). GTK shows no frame
/// of its own and has no
/// modal move or size loop an app can see, so <see cref="EnteringMoveSize"/>, <see cref="EnteredMoveSize"/>,
/// <see cref="ExitedMoveSize"/> and <see cref="WindowRectChanging"/> are never raised, and the rectangles are not used
/// to hit-test the frame: the strip and buttons of the title bar are what the layer drags and clicks.
/// </summary>
public sealed class InputNonClientPointerSource
{
	static readonly ConditionalWeakTable<Window, InputNonClientPointerSource> _sources =
		new ConditionalWeakTable<Window, InputNonClientPointerSource>();

	readonly Window _window;
	readonly Dictionary<NonClientRegionKind, RectInt32[]> _rects = new Dictionary<NonClientRegionKind, RectInt32[]>();
	RectInt32 _lastRect;
	TypedEventHandler<InputNonClientPointerSource, NonClientCaptionTappedEventArgs>? _captionTapped;
	TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs>? _entered;
	TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs>? _exited;
	TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs>? _moved;
	TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs>? _pressed;
	TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs>? _released;
	TypedEventHandler<InputNonClientPointerSource, NonClientRegionsChangedEventArgs>? _regionsChanged;
	TypedEventHandler<InputNonClientPointerSource, WindowRectChangedEventArgs>? _rectChanged;

	InputNonClientPointerSource(Window window)
	{
		_window = window;
		_lastRect = CurrentRect();
		window.AppWindow.Changed += OnWindowChanged;
		window.AppWindow.TitleBar.DragRectanglesChanged += () =>
			_regionsChanged?.Invoke(this, new NonClientRegionsChangedEventArgs(new[] { NonClientRegionKind.Caption }));
	}

	/// <exception cref="ArgumentException">The id is not that of a window of this layer.</exception>
	public static InputNonClientPointerSource GetForWindowId(WindowId windowId)
	{
		var window = AppWindow.WindowOf(windowId)
			?? throw new ArgumentException("No window of this layer has this id.", nameof(windowId));
		return ForWindow(window);
	}

	internal static InputNonClientPointerSource ForWindow(Window window) =>
		_sources.GetValue(window, w => new InputNonClientPointerSource(w));

	/// <summary>The source of a window that already has one; null when no app asked for it.</summary>
	internal static InputNonClientPointerSource? Existing(Window window) =>
		_sources.TryGetValue(window, out var source) ? source : null;

	public DispatcherQueue DispatcherQueue => _window.DispatcherQueue;

	public event TypedEventHandler<InputNonClientPointerSource, NonClientCaptionTappedEventArgs> CaptionTapped
	{
		add => _captionTapped += value;
		remove => _captionTapped -= value;
	}

	public event TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs> PointerEntered
	{
		add => _entered += value;
		remove => _entered -= value;
	}

	public event TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs> PointerExited
	{
		add => _exited += value;
		remove => _exited -= value;
	}

	public event TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs> PointerMoved
	{
		add => _moved += value;
		remove => _moved -= value;
	}

	public event TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs> PointerPressed
	{
		add => _pressed += value;
		remove => _pressed -= value;
	}

	public event TypedEventHandler<InputNonClientPointerSource, NonClientPointerEventArgs> PointerReleased
	{
		add => _released += value;
		remove => _released -= value;
	}

	public event TypedEventHandler<InputNonClientPointerSource, NonClientRegionsChangedEventArgs> RegionsChanged
	{
		add => _regionsChanged += value;
		remove => _regionsChanged -= value;
	}

	/// <summary>Never raised, see the class remarks.</summary>
	public event TypedEventHandler<InputNonClientPointerSource, EnteredMoveSizeEventArgs> EnteredMoveSize
	{
		add => _enteredMoveSizeUnraised += value;
		remove => _enteredMoveSizeUnraised -= value;
	}

	TypedEventHandler<InputNonClientPointerSource, EnteredMoveSizeEventArgs>? _enteredMoveSizeUnraised;

	/// <summary>Never raised, see the class remarks.</summary>
	public event TypedEventHandler<InputNonClientPointerSource, EnteringMoveSizeEventArgs> EnteringMoveSize
	{
		add => _enteringMoveSizeUnraised += value;
		remove => _enteringMoveSizeUnraised -= value;
	}

	TypedEventHandler<InputNonClientPointerSource, EnteringMoveSizeEventArgs>? _enteringMoveSizeUnraised;

	/// <summary>Never raised, see the class remarks.</summary>
	public event TypedEventHandler<InputNonClientPointerSource, ExitedMoveSizeEventArgs> ExitedMoveSize
	{
		add => _exitedMoveSizeUnraised += value;
		remove => _exitedMoveSizeUnraised -= value;
	}

	TypedEventHandler<InputNonClientPointerSource, ExitedMoveSizeEventArgs>? _exitedMoveSizeUnraised;

	/// <summary>Never raised, see the class remarks.</summary>
	public event TypedEventHandler<InputNonClientPointerSource, WindowRectChangingEventArgs> WindowRectChanging
	{
		add => _windowRectChangingUnraised += value;
		remove => _windowRectChangingUnraised -= value;
	}

	TypedEventHandler<InputNonClientPointerSource, WindowRectChangingEventArgs>? _windowRectChangingUnraised;

	public event TypedEventHandler<InputNonClientPointerSource, WindowRectChangedEventArgs> WindowRectChanged
	{
		add => _rectChanged += value;
		remove => _rectChanged -= value;
	}

	public RectInt32[] GetRegionRects(NonClientRegionKind region)
	{
		Check(region);
		if (region == NonClientRegionKind.Caption)
			return _window.AppWindow.TitleBar.DragRectangles.ToArray();
		return _rects.TryGetValue(region, out var rects) ? rects.ToArray() : Array.Empty<RectInt32>();
	}

	/// <exception cref="ArgumentNullException"><paramref name="rects"/> is null.</exception>
	public void SetRegionRects(NonClientRegionKind region, RectInt32[] rects)
	{
		Check(region);
		if (rects == null)
			throw new ArgumentNullException(nameof(rects));
		if (region == NonClientRegionKind.Caption)
		{
			_window.AppWindow.TitleBar.SetDragRectangles(rects.ToArray());
			return;
		}
		_rects[region] = rects.ToArray();
		_regionsChanged?.Invoke(this, new NonClientRegionsChangedEventArgs(new[] { region }));
	}

	public void ClearRegionRects(NonClientRegionKind region)
	{
		Check(region);
		if (region == NonClientRegionKind.Caption)
		{
			_window.AppWindow.TitleBar.SetDragRectangles(Array.Empty<RectInt32>());
			return;
		}
		if (_rects.Remove(region))
			_regionsChanged?.Invoke(this, new NonClientRegionsChangedEventArgs(new[] { region }));
	}

	public void ClearAllRegionRects()
	{
		var changed = _rects.Keys.ToList();
		_rects.Clear();
		if (_window.AppWindow.TitleBar.DragRectangles.Length > 0)
		{
			changed.Add(NonClientRegionKind.Caption);
			_window.AppWindow.TitleBar.SetDragRectangles(Array.Empty<RectInt32>());
			// SetDragRectangles raised its own change.
			changed.Remove(NonClientRegionKind.Caption);
		}
		if (changed.Count > 0)
			_regionsChanged?.Invoke(this, new NonClientRegionsChangedEventArgs(changed.ToArray()));
	}

	internal void RaisePointer(string kind, NonClientRegionKind region, Point point, bool inRegion = true)
	{
		var handler = kind switch
		{
			"entered" => _entered,
			"exited" => _exited,
			"moved" => _moved,
			"pressed" => _pressed,
			_ => _released,
		};
		handler?.Invoke(this, new NonClientPointerEventArgs(region, point, inRegion));
	}

	internal void RaiseCaptionTapped(Point point) =>
		_captionTapped?.Invoke(this, new NonClientCaptionTappedEventArgs(point));

	static void Check(NonClientRegionKind region)
	{
		if (region < NonClientRegionKind.Close || region > NonClientRegionKind.Passthrough)
			throw new ArgumentOutOfRangeException(nameof(region));
	}

	RectInt32 CurrentRect()
	{
		var p = _window.AppWindow.Position;
		var s = _window.AppWindow.Size;
		return new RectInt32(p.X, p.Y, s.Width, s.Height);
	}

	void OnWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
	{
		if (!args.DidPositionChange && !args.DidSizeChange)
			return;
		var next = CurrentRect();
		var old = _lastRect;
		if (next.Equals(old))
			return;
		_lastRect = next;
		var operation = args.DidSizeChange && !args.DidPositionChange ? MoveSizeOperation.SizeBottomRight : MoveSizeOperation.Move;
		_rectChanged?.Invoke(this, new WindowRectChangedEventArgs(operation, old, next, default));
	}
}
