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
public sealed class Thumb : Control
{
	Point _origin;
	Point _previous;
	Point _last;

	public Thumb()
	{
	}

	public bool IsDragging { get; private set; }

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
		if (position == _previous)
			return;
		e.Handled = true;
		_previous = position;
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
