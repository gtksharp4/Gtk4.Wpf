using System;

namespace System.Windows.Controls.Primitives;

/// <summary>Represents the method that handles <see cref="Thumb.DragStartedEvent"/>.</summary>
public delegate void DragStartedEventHandler(object sender, DragStartedEventArgs e);

/// <summary>Represents the method that handles <see cref="Thumb.DragDeltaEvent"/>.</summary>
public delegate void DragDeltaEventHandler(object sender, DragDeltaEventArgs e);

/// <summary>Represents the method that handles <see cref="Thumb.DragCompletedEvent"/>.</summary>
public delegate void DragCompletedEventHandler(object sender, DragCompletedEventArgs e);

/// <summary>Event data for <see cref="Thumb.DragStartedEvent"/>.</summary>
public class DragStartedEventArgs : RoutedEventArgs
{
	/// <summary>Horizontal offset at drag start.</summary>
	public double HorizontalOffset { get; }
	/// <summary>Vertical offset at drag start.</summary>
	public double VerticalOffset { get; }

	/// <summary>Creates the data for a drag that began at the given offsets.</summary>
	public DragStartedEventArgs(double horizontalOffset, double verticalOffset)
		: base(Thumb.DragStartedEvent)
	{
		HorizontalOffset = horizontalOffset;
		VerticalOffset = verticalOffset;
	}
}

/// <summary>Event data for <see cref="Thumb.DragDeltaEvent"/>.</summary>
public class DragDeltaEventArgs : RoutedEventArgs
{
	/// <summary>Horizontal change since last event.</summary>
	public double HorizontalChange { get; }
	/// <summary>Vertical change since last event.</summary>
	public double VerticalChange { get; }

	/// <summary>Creates the data for a drag movement.</summary>
	public DragDeltaEventArgs(double horizontalChange, double verticalChange)
		: base(Thumb.DragDeltaEvent)
	{
		HorizontalChange = horizontalChange;
		VerticalChange = verticalChange;
	}
}

/// <summary>Event data for <see cref="Thumb.DragCompletedEvent"/>.</summary>
public class DragCompletedEventArgs : RoutedEventArgs
{
	/// <summary>Total horizontal distance dragged.</summary>
	public double HorizontalChange { get; }
	/// <summary>Total vertical distance dragged.</summary>
	public double VerticalChange { get; }
	/// <summary>True if the drag was cancelled.</summary>
	public bool Canceled { get; }

	/// <summary>Creates the data for a drag that ended.</summary>
	public DragCompletedEventArgs(double horizontalChange, double verticalChange, bool canceled)
		: base(Thumb.DragCompletedEvent)
	{
		HorizontalChange = horizontalChange;
		VerticalChange = verticalChange;
		Canceled = canceled;
	}
}

/// <summary>
/// A draggable handle control that raises the routed <see cref="DragStartedEvent"/>,
/// <see cref="DragDeltaEvent"/> and <see cref="DragCompletedEvent"/> events.
/// Backed by a <see cref="Gtk.Box"/> with a <see cref="Gtk.GestureDrag"/> controller.
/// </summary>
public class Thumb : Control
{
	// ── Drag events ──────────────────────────────────────────────────────────

	/// <summary>Identifies the bubbling DragStarted event.</summary>
	public static readonly RoutedEvent DragStartedEvent = EventManager.RegisterRoutedEvent(
		nameof(DragStarted), RoutingStrategy.Bubble, typeof(DragStartedEventHandler), typeof(Thumb));

	/// <summary>Identifies the bubbling DragDelta event.</summary>
	public static readonly RoutedEvent DragDeltaEvent = EventManager.RegisterRoutedEvent(
		nameof(DragDelta), RoutingStrategy.Bubble, typeof(DragDeltaEventHandler), typeof(Thumb));

	/// <summary>Identifies the bubbling DragCompleted event.</summary>
	public static readonly RoutedEvent DragCompletedEvent = EventManager.RegisterRoutedEvent(
		nameof(DragCompleted), RoutingStrategy.Bubble, typeof(DragCompletedEventHandler), typeof(Thumb));

	/// <summary>Raised when a drag gesture begins.</summary>
	public event DragStartedEventHandler DragStarted
	{
		add => AddHandler(DragStartedEvent, value);
		remove => RemoveHandler(DragStartedEvent, value);
	}

	/// <summary>Raised on each drag movement.</summary>
	public event DragDeltaEventHandler DragDelta
	{
		add => AddHandler(DragDeltaEvent, value);
		remove => RemoveHandler(DragDeltaEvent, value);
	}

	/// <summary>Raised when the drag gesture ends.</summary>
	public event DragCompletedEventHandler DragCompleted
	{
		add => AddHandler(DragCompletedEvent, value);
		remove => RemoveHandler(DragCompletedEvent, value);
	}

	// ── IsDragging ───────────────────────────────────────────────────────────

	static readonly DependencyPropertyKey _isDraggingKey = DependencyProperty.RegisterReadOnly(
		nameof(IsDragging), typeof(bool), typeof(Thumb),
		new PropertyMetadata(false, OnIsDraggingChanged));

	/// <summary>Identifies <see cref="IsDragging"/>.</summary>
	public static readonly DependencyProperty IsDraggingProperty = _isDraggingKey.DependencyProperty;

	/// <summary>Whether a drag gesture is in progress.</summary>
	public bool IsDragging
	{
		get => (bool)GetValue(IsDraggingProperty)!;
		protected set => SetValue(_isDraggingKey, value);
	}

	static void OnIsDraggingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((Thumb)d).OnDraggingChanged(e);

	/// <summary>Called when <see cref="IsDragging"/> changed.</summary>
	protected virtual void OnDraggingChanged(DependencyPropertyChangedEventArgs e)
	{
	}

	/// <summary>Cancels a drag in progress: raises <see cref="DragCompleted"/> with Canceled set.</summary>
	public void CancelDrag()
	{
		if (!IsDragging) return;
		IsDragging = false;
		RaiseEvent(new DragCompletedEventArgs(_prevX, _prevY, true));
	}

	// ── GTK backing ──────────────────────────────────────────────────────────

	Gtk.Box? _box;
	Gtk.GestureDrag? _drag;
	double _prevX, _prevY;

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget()
	{
		_box = new Gtk.Box(Gtk.Orientation.Horizontal, 0);
		_box.AddCssClass("thumb");

		_drag = new Gtk.GestureDrag();
		_drag.DragStarted += OnDragBegin;
		_drag.DragUpdate += OnDragUpdate;
		_drag.DragEnded += OnDragEnd;
		_box.AddController(_drag);

		return _box;
	}

	void OnDragBegin(object o, Gtk.DragStartedArgs e)
	{
		_prevX = 0;
		_prevY = 0;
		IsDragging = true;
		RaiseEvent(new DragStartedEventArgs(e.StartX, e.StartY));
	}

	void OnDragUpdate(object o, Gtk.DragUpdateArgs e)
	{
		double dx = e.OffsetX - _prevX;
		double dy = e.OffsetY - _prevY;
		_prevX = e.OffsetX;
		_prevY = e.OffsetY;
		if (IsDragging) RaiseEvent(new DragDeltaEventArgs(dx, dy));
	}

	void OnDragEnd(object o, Gtk.DragEndedArgs e)
	{
		if (!IsDragging) return;
		_drag!.GetOffset(out var ox, out var oy);
		IsDragging = false;
		RaiseEvent(new DragCompletedEventArgs(ox, oy, false));
	}
}
