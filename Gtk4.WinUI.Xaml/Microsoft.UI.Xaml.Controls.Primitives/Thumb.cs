using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public class DragStartedEventArgs : RoutedEventArgs
{
	public DragStartedEventArgs(double horizontalOffset, double verticalOffset)
	{
		HorizontalOffset = horizontalOffset;
		VerticalOffset = verticalOffset;
	}

	public double HorizontalOffset { get; }

	public double VerticalOffset { get; }
}

public class DragDeltaEventArgs : RoutedEventArgs
{
	public DragDeltaEventArgs(double horizontalChange, double verticalChange)
	{
		HorizontalChange = horizontalChange;
		VerticalChange = verticalChange;
	}

	public double HorizontalChange { get; }

	public double VerticalChange { get; }
}

public class DragCompletedEventArgs : RoutedEventArgs
{
	public DragCompletedEventArgs(double horizontalChange, double verticalChange, bool canceled)
	{
		HorizontalChange = horizontalChange;
		VerticalChange = verticalChange;
		Canceled = canceled;
	}

	public bool Canceled { get; }

	public double HorizontalChange { get; }

	public double VerticalChange { get; }
}

public delegate void DragStartedEventHandler(object sender, DragStartedEventArgs e);

public delegate void DragDeltaEventHandler(object sender, DragDeltaEventArgs e);

public delegate void DragCompletedEventHandler(object sender, DragCompletedEventArgs e);

/// <summary>
/// A draggable part of a control (a slider's grip, a splitter). Pressing the left button captures the pointer and
/// raises <see cref="DragStarted"/> with the press point in the thumb's own coordinates; each move raises
/// <see cref="DragDelta"/> with the pointer's offset from that press point (zero once the owner has moved the thumb
/// to follow it); the release raises <see cref="DragCompleted"/>. The thumb has no template of its own.
/// </summary>
public sealed partial class Thumb : Control
{
	Point _origin;
	Point _previous;
	Point _last;
	Point _previousRoot;

	public Thumb()
	{
	}

	bool _dragging;

	public bool IsDragging
	{
		get => _dragging;
		private set
		{
			if (_dragging == value)
				return;
			_dragging = value;
			RaiseComputedChanged(IsDraggingProperty, !value, value);
		}
	}

	bool HasAncestor => ParentCore != null;

	UIElement Root()
	{
		FrameworkElement top = this;
		while (top.ParentCore is FrameworkElement parent)
			top = parent;
		return top;
	}

	public event DragStartedEventHandler? DragStarted;

	public event DragDeltaEventHandler? DragDelta;

	public event DragCompletedEventHandler? DragCompleted;

	/// <summary>Ends the drag in progress: <see cref="DragCompleted"/> reports it canceled.</summary>
	public void CancelDrag()
	{
		if (!IsDragging)
			return;
		IsDragging = false;
		ReleasePointerCaptures();
		DragCompleted?.Invoke(this, new DragCompletedEventArgs(
			_last.X - _origin.X, _last.Y - _origin.Y, true));
	}

	protected override void OnPointerPressed(PointerRoutedEventArgs e)
	{
		base.OnPointerPressed(e);
		var point = e.GetCurrentPoint(this);
		if (IsDragging || point.Properties.PointerUpdateKind != global::Microsoft.UI.Input.PointerUpdateKind.LeftButtonPressed)
			return;
		e.Handled = true;
		IsDragging = true;
		_origin = _previous = _last = point.Position;
		_previousRoot = e.GetCurrentPoint(Root()).Position;
		CapturePointer(e.Pointer);
		DragStarted?.Invoke(this, new DragStartedEventArgs(_origin.X, _origin.Y));
	}

	protected override void OnPointerMoved(PointerRoutedEventArgs e)
	{
		base.OnPointerMoved(e);
		if (!IsDragging)
			return;
		var position = e.GetCurrentPoint(this).Position;
		_last = position;
		// Duplicates are detected relative to the topmost ancestor: the owner moves the thumb to follow the pointer, so its
		// own coordinates repeat on steady motion. A thumb with no ancestor can only use its own.
		var root = e.GetCurrentPoint(Root()).Position;
		if (HasAncestor ? root == _previousRoot : position == _previous)
			return;
		e.Handled = true;
		_previous = position;
		_previousRoot = root;
		DragDelta?.Invoke(this, new DragDeltaEventArgs(position.X - _origin.X, position.Y - _origin.Y));
	}

	protected override void OnPointerReleased(PointerRoutedEventArgs e)
	{
		base.OnPointerReleased(e);
		if (!IsDragging)
			return;
		e.Handled = true;
		var position = e.GetCurrentPoint(this).Position;
		IsDragging = false;
		ReleasePointerCaptures();
		DragCompleted?.Invoke(this, new DragCompletedEventArgs(
			position.X - _origin.X, position.Y - _origin.Y, false));
	}

	protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
	{
		base.OnPointerCaptureLost(e);
		if (!IsDragging)
			return;
		IsDragging = false;
		DragCompleted?.Invoke(this, new DragCompletedEventArgs(
			_last.X - _origin.X, _last.Y - _origin.Y, true));
	}
}
