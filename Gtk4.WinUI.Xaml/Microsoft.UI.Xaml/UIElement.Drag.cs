using System;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.DataTransfer.DragDrop;
using global::Windows.Foundation;
using Microsoft.UI.Input;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	const double DragThreshold = 4;

	internal DragEventHandler? _dragEnter;
	internal DragEventHandler? _dragOver;
	internal DragEventHandler? _dragLeave;
	internal DragEventHandler? _drop;
	TypedEventHandler<UIElement, DragStartingEventArgs>? _dragStarting;
	TypedEventHandler<UIElement, DropCompletedEventArgs>? _dropCompleted;
	DragSession? _drag;
	// Doubles, not a Wpf.Point?: a value-type field of an engine type would make loading UIElement need
	// Gtk4.WindowsBase, which the markup compiler does not reference when it reflects over the app types.
	double _dragOriginX, _dragOriginY;
	bool _hasDragOrigin;

	public static DependencyProperty CanDragProperty { get; } = DependencyProperty.Register(
		nameof(CanDrag), typeof(bool), typeof(UIElement), new PropertyMetadata(false,
			(d, e) => ((UIElement)d).OnCanDragChanged((bool)e.NewValue)));

	/// <summary>
	/// Whether dragging the element with the left mouse button starts a drag (the pointer must move four pixels
	/// from the press). DragStarting then fills the data, the elements with AllowDrop under the pointer get
	/// DragEnter, DragOver, DragLeave and Drop, and the source gets DropCompleted. The drag stays inside the app.
	/// </summary>
	public bool CanDrag
	{
		get => (bool)GetValue(CanDragProperty);
		set => SetValue(CanDragProperty, value);
	}

	public event DragEventHandler DragEnter
	{
		add => _dragEnter += value;
		remove => _dragEnter -= value;
	}

	public event DragEventHandler DragOver
	{
		add => _dragOver += value;
		remove => _dragOver -= value;
	}

	public event DragEventHandler DragLeave
	{
		add => _dragLeave += value;
		remove => _dragLeave -= value;
	}

	public event DragEventHandler Drop
	{
		add => _drop += value;
		remove => _drop -= value;
	}

	public event TypedEventHandler<UIElement, DragStartingEventArgs> DragStarting
	{
		add => _dragStarting += value;
		remove => _dragStarting -= value;
	}

	public event TypedEventHandler<UIElement, DropCompletedEventArgs> DropCompleted
	{
		add => _dropCompleted += value;
		remove => _dropCompleted -= value;
	}

	/// <summary>
	/// Starts a drag of this element at <paramref name="pointerPoint"/>: raises DragStarting, then follows the mouse
	/// while its button is down. The operation completes with the drop result, None when nothing accepted it.
	/// </summary>
	public IAsyncOperation<DataPackageOperation> StartDragAsync(PointerPoint pointerPoint)
	{
		if (pointerPoint == null)
			throw new ArgumentNullException(nameof(pointerPoint));
		// The point is relative to an element the layer does not know, so the live mouse position is used when the
		// left button is down.
		var host = WpfInput.Mouse.LeftButton == WpfInput.MouseButtonState.Pressed
			? CurrentHostPoint()
			: pointerPoint.Position;
		return BeginDrag(host).Task.AsAsyncOperation();
	}

	/// <summary>The drag in progress with this element as its source, or null.</summary>
	internal DragSession? ActiveDrag => _drag;

	/// <summary>Starts a drag: DragStarting, then (unless cancelled) the session follows the pointer.</summary>
	internal DragSession BeginDrag(global::Windows.Foundation.Point host)
	{
		var session = new DragSession(this);
		_drag = session;
		SubscribeSession();
		var args = new DragStartingEventArgs(session, host) { OriginalSource = this };
		_dragStarting?.Invoke(this, args);
		session.AllowedOperations = args.AllowedOperations;
		session.WhenIdle(() =>
		{
			if (args.Cancel || args.AllowedOperations == DataPackageOperation.None)
			{
				session.Activate();
				session.Finish(DataPackageOperation.None);
				return;
			}
			session.Activate();
			if (WpfInput.Mouse.LeftButton == WpfInput.MouseButtonState.Pressed)
				Peer.CaptureMouse();
		});
		return session;
	}

	internal void EndDrag(DragSession session, DataPackageOperation result)
	{
		if (!ReferenceEquals(_drag, session))
			return;
		_drag = null;
		UnsubscribeSession();
		if (Peer.IsMouseCaptured)
			Peer.ReleaseMouseCapture();
		_dropCompleted?.Invoke(this, new DropCompletedEventArgs(result) { OriginalSource = this });
	}

	/// <summary>CanDrag only arms the press-and-threshold start; a running session has its own handlers.</summary>
	void OnCanDragChanged(bool value)
	{
		Peer.MouseLeftButtonDown -= OnDragMouseDown;
		Peer.MouseMove -= OnDragMouseMove;
		if (!value)
			return;
		Peer.MouseLeftButtonDown += OnDragMouseDown;
		Peer.MouseMove += OnDragMouseMove;
	}

	/// <summary>Follows the pointer for the life of a session, whether it was started by CanDrag or StartDragAsync.</summary>
	void SubscribeSession()
	{
		UnsubscribeSession();
		Peer.MouseMove += OnDragSessionMove;
		Peer.MouseLeftButtonUp += OnDragMouseUp;
		Peer.LostMouseCapture += OnDragLostCapture;
		Peer.PreviewKeyDown += OnDragKeyDown;
	}

	void UnsubscribeSession()
	{
		Peer.MouseMove -= OnDragSessionMove;
		Peer.MouseLeftButtonUp -= OnDragMouseUp;
		Peer.LostMouseCapture -= OnDragLostCapture;
		Peer.PreviewKeyDown -= OnDragKeyDown;
	}

	global::Windows.Foundation.Point CurrentHostPoint()
	{
		var root = XamlRoot?.Content?.Peer ?? Peer;
		var p = WpfInput.Mouse.GetPosition(root);
		return new global::Windows.Foundation.Point(p.X, p.Y);
	}

	global::Windows.Foundation.Point HostPoint(WpfInput.MouseEventArgs e)
	{
		var root = XamlRoot?.Content?.Peer ?? Peer;
		var p = e.GetPosition(root);
		return new global::Windows.Foundation.Point(p.X, p.Y);
	}

	static DragDropModifiers CurrentModifiers()
	{
		var result = DragDropModifiers.LeftButton;
		var keys = WpfInput.Keyboard.Modifiers;
		if ((keys & WpfInput.ModifierKeys.Shift) != 0) result |= DragDropModifiers.Shift;
		if ((keys & WpfInput.ModifierKeys.Control) != 0) result |= DragDropModifiers.Control;
		if ((keys & WpfInput.ModifierKeys.Alt) != 0) result |= DragDropModifiers.Alt;
		return result;
	}

	void OnDragMouseDown(object sender, WpfInput.MouseButtonEventArgs e)
	{
		var origin = e.GetPosition(Peer);
		(_dragOriginX, _dragOriginY, _hasDragOrigin) = (origin.X, origin.Y, true);
	}

	void OnDragSessionMove(object sender, WpfInput.MouseEventArgs e)
	{
		if (_drag is { IsActive: true } active)
			active.Move(HostPoint(e), CurrentModifiers());
	}

	void OnDragMouseMove(object sender, WpfInput.MouseEventArgs e)
	{
		if (_drag != null || !_hasDragOrigin || e.LeftButton != WpfInput.MouseButtonState.Pressed)
			return;
		var now = e.GetPosition(Peer);
		if (Math.Abs(now.X - _dragOriginX) < DragThreshold && Math.Abs(now.Y - _dragOriginY) < DragThreshold)
			return;
		_hasDragOrigin = false;
		BeginDrag(HostPoint(e));
	}

	void OnDragMouseUp(object sender, WpfInput.MouseButtonEventArgs e)
	{
		_hasDragOrigin = false;
		if (_drag is { IsActive: true } active)
			active.Release(HostPoint(e), CurrentModifiers());
	}

	void OnDragLostCapture(object sender, WpfInput.MouseEventArgs e)
	{
		if (_drag is { IsActive: true } active)
			active.Cancel(default, CurrentModifiers());
	}

	void OnDragKeyDown(object sender, WpfInput.KeyEventArgs e)
	{
		if (e.Key == WpfInput.Key.Escape && _drag is { IsActive: true } active)
		{
			active.Cancel(default, CurrentModifiers());
			e.Handled = true;
		}
	}
}
