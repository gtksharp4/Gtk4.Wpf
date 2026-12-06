using System;
using System.Collections.Generic;
using Windows.Foundation;

namespace Microsoft.UI.Input;

/// <summary>
/// Turns pointer samples into gestures. Tap, double tap, right tap, drag and the translation manipulation
/// (<see cref="GestureSettings.ManipulationTranslateX"/> and Y, rails treated as free axes) are recognised. Hold,
/// rotation, scale, cross-slide and inertia are accepted as settings and never produce events: a mouse has no
/// second finger and the layer has no inertia solver.
/// </summary>
public sealed partial class GestureRecognizer
{
	readonly GestureEngine _engine = new GestureEngine();
	TypedEventHandler<GestureRecognizer, TappedEventArgs>? _tapped;
	TypedEventHandler<GestureRecognizer, RightTappedEventArgs>? _rightTapped;
	TypedEventHandler<GestureRecognizer, HoldingEventArgs>? _holding;
	TypedEventHandler<GestureRecognizer, DraggingEventArgs>? _dragging;
	TypedEventHandler<GestureRecognizer, ManipulationStartedEventArgs>? _started;
	TypedEventHandler<GestureRecognizer, ManipulationUpdatedEventArgs>? _updated;
	TypedEventHandler<GestureRecognizer, ManipulationCompletedEventArgs>? _completed;
	bool _rightDown;

	public GestureRecognizer()
	{
		_engine.Tapped = (p, n) => _tapped?.Invoke(this, new TappedEventArgs(p, n));
		_engine.RightTapped = p => _rightTapped?.Invoke(this, new RightTappedEventArgs(p));
		_engine.Dragging = (p, s) => _dragging?.Invoke(this, new DraggingEventArgs(p, s));
		_engine.Started = (p, c) => _started?.Invoke(this, new ManipulationStartedEventArgs(p, c));
		_engine.Updated = (p, d, c, v) => _updated?.Invoke(this, new ManipulationUpdatedEventArgs(p, d, c, v));
		_engine.Completed = (p, c, v) => _completed?.Invoke(this, new ManipulationCompletedEventArgs(p, c, v));
	}

	public GestureSettings GestureSettings
	{
		get => _engine.Settings;
		set => _engine.Settings = value;
	}

	public bool IsActive => _engine.IsActive;

	/// <summary>Always false: no inertia is produced.</summary>
	public bool IsInertial => false;

	public bool AutoProcessInertia { get; set; } = true;

	public bool CrossSlideExact { get; set; }

	public bool CrossSlideHorizontally { get; set; }

	public bool ManipulationExact { get; set; }

	public bool ShowGestureFeedback { get; set; } = true;

	public float InertiaExpansion { get; set; }

	public float InertiaExpansionDeceleration { get; set; }

	public float InertiaRotationAngle { get; set; }

	public float InertiaRotationDeceleration { get; set; }

	public float InertiaTranslationDeceleration { get; set; }

	public float InertiaTranslationDisplacement { get; set; }

	public Point PivotCenter { get; set; }

	public float PivotRadius { get; set; }

	public event TypedEventHandler<GestureRecognizer, TappedEventArgs> Tapped
	{
		add => _tapped += value;
		remove => _tapped -= value;
	}

	public event TypedEventHandler<GestureRecognizer, RightTappedEventArgs> RightTapped
	{
		add => _rightTapped += value;
		remove => _rightTapped -= value;
	}

	/// <summary>Accepted, never raised: the recogniser has no hold timer.</summary>
	public event TypedEventHandler<GestureRecognizer, HoldingEventArgs> Holding
	{
		add => _holding += value;
		remove => _holding -= value;
	}

	public event TypedEventHandler<GestureRecognizer, DraggingEventArgs> Dragging
	{
		add => _dragging += value;
		remove => _dragging -= value;
	}

	public event TypedEventHandler<GestureRecognizer, ManipulationStartedEventArgs> ManipulationStarted
	{
		add => _started += value;
		remove => _started -= value;
	}

	public event TypedEventHandler<GestureRecognizer, ManipulationUpdatedEventArgs> ManipulationUpdated
	{
		add => _updated += value;
		remove => _updated -= value;
	}

	public event TypedEventHandler<GestureRecognizer, ManipulationCompletedEventArgs> ManipulationCompleted
	{
		add => _completed += value;
		remove => _completed -= value;
	}

	/// <summary>Whether a press at <paramref name="value"/> would be the second tap of a double tap.</summary>
	public bool CanBeDoubleTap(PointerPoint value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		return (GestureSettings & GestureSettings.DoubleTap) != 0 && _engine.IsSecondTap(value.Position, Millis(value));
	}

	public void ProcessDownEvent(PointerPoint value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		_rightDown = value.Properties.IsRightButtonPressed && !value.Properties.IsLeftButtonPressed;
		_engine.Down(value.Position, _rightDown, Millis(value));
	}

	public void ProcessMoveEvents(IList<PointerPoint> value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		foreach (var point in value)
			_engine.Move(point.Position, Millis(point));
	}

	public void ProcessUpEvent(PointerPoint value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		_engine.Up(value.Position, Millis(value));
	}

	/// <summary>Ends the current gesture: an active manipulation completes, a pending tap is dropped.</summary>
	public void CompleteGesture() => _engine.Complete();

	static long Millis(PointerPoint point) => (long)(point.Timestamp / 1000UL);
}

/// <summary>
/// The gesture state machine, shared by <see cref="GestureRecognizer"/> and the manipulation events of an element
/// (which feed it from mouse events).
/// </summary>
sealed class GestureEngine
{
	const double DragThreshold = 4;
	const double DoubleTapDistance = 10;
	const long DoubleTapMillis = 500;

	bool _down;
	bool _rightButton;
	bool _manipulating;
	bool _dragging;
	Point _downAt;
	Point _last;
	long _lastTime;
	Point _cumulative;
	ManipulationVelocities _velocities;
	long _lastTapTime = -1;
	Point _lastTapAt;
	uint _tapCount;

	public GestureSettings Settings { get; set; }

	public Action<Point, uint>? Tapped { get; set; }

	public Action<Point>? RightTapped { get; set; }

	public Action<Point, DraggingState>? Dragging { get; set; }

	public Action<Point, ManipulationDelta>? Started { get; set; }

	public Action<Point, ManipulationDelta, ManipulationDelta, ManipulationVelocities>? Updated { get; set; }

	public Action<Point, ManipulationDelta, ManipulationVelocities>? Completed { get; set; }

	public bool IsActive => _down && (_manipulating || _dragging);

	bool AllowsX => (Settings & (GestureSettings.ManipulationTranslateX | GestureSettings.ManipulationTranslateRailsX)) != 0;

	bool AllowsY => (Settings & (GestureSettings.ManipulationTranslateY | GestureSettings.ManipulationTranslateRailsY)) != 0;

	public bool IsSecondTap(Point at, long time) =>
		_lastTapTime >= 0 && time - _lastTapTime <= DoubleTapMillis
			&& Math.Abs(at.X - _lastTapAt.X) <= DoubleTapDistance && Math.Abs(at.Y - _lastTapAt.Y) <= DoubleTapDistance;

	public void Down(Point at, bool right, long time)
	{
		Complete();
		_down = true;
		_rightButton = right;
		_downAt = _last = at;
		_lastTime = time;
		_cumulative = default;
		_velocities = default;
		_manipulating = _dragging = false;
		_tapCount = (Settings & GestureSettings.DoubleTap) != 0 && IsSecondTap(at, time) ? 2u : 1u;
	}

	public void Move(Point at, long time)
	{
		if (!_down || _rightButton)
			return;
		if (!_manipulating && !_dragging)
		{
			if (Math.Abs(at.X - _downAt.X) < DragThreshold && Math.Abs(at.Y - _downAt.Y) < DragThreshold)
				return;
			if ((Settings & GestureSettings.Drag) != 0)
			{
				_dragging = true;
				Dragging?.Invoke(_downAt, DraggingState.Started);
			}
			if (AllowsX || AllowsY)
			{
				_manipulating = true;
				Started?.Invoke(_downAt, default);
			}
			if (!_manipulating && !_dragging)
				return;
		}
		else if (_dragging)
			Dragging?.Invoke(at, DraggingState.Continuing);
		if (!_manipulating)
			return;
		double dx = AllowsX ? at.X - _last.X : 0, dy = AllowsY ? at.Y - _last.Y : 0;
		_last = at;
		long dt = Math.Max(1, time - _lastTime);
		_lastTime = time;
		_cumulative = new Point(_cumulative.X + dx, _cumulative.Y + dy);
		_velocities = new ManipulationVelocities(new Point(dx / dt, dy / dt), 0, 0);
		var delta = new ManipulationDelta(new Point(dx, dy), 1, 0, 0);
		Updated?.Invoke(at, delta, new ManipulationDelta(_cumulative, 1, 0, 0), _velocities);
	}

	public void Up(Point at, long time)
	{
		if (!_down)
			return;
		bool wasGesture = _manipulating || _dragging;
		if (_manipulating || _dragging)
			Complete();
		_down = false;
		if (wasGesture)
			return;
		if (_rightButton)
		{
			if ((Settings & GestureSettings.RightTap) != 0)
				RightTapped?.Invoke(at);
			return;
		}
		if ((Settings & (GestureSettings.Tap | GestureSettings.DoubleTap)) == 0)
			return;
		if (_tapCount == 2 && (Settings & GestureSettings.DoubleTap) != 0)
		{
			_lastTapTime = -1;
			Tapped?.Invoke(at, 2);
			return;
		}
		_lastTapTime = time;
		_lastTapAt = at;
		if ((Settings & GestureSettings.Tap) != 0)
			Tapped?.Invoke(at, 1);
	}

	public void Complete()
	{
		bool dragging = _dragging, manipulating = _manipulating;
		_manipulating = _dragging = _down = false;
		if (dragging)
			Dragging?.Invoke(_last, DraggingState.Completed);
		if (manipulating)
			Completed?.Invoke(_last, new ManipulationDelta(_cumulative, 1, 0, 0), _velocities);
	}
}
