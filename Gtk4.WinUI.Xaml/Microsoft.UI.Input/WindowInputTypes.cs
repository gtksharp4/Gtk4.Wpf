using System;
using global::Windows.Foundation;
using global::Windows.Graphics;

namespace Microsoft.UI.Input;

public enum MoveSizeOperation
{
	Move = 0,
	SizeBottom = 1,
	SizeBottomLeft = 2,
	SizeBottomRight = 3,
	SizeLeft = 4,
	SizeRight = 5,
	SizeTop = 6,
	SizeTopLeft = 7,
	SizeTopRight = 8,
}

/// <summary>The parts of a window's frame a non-client pointer source reports on.</summary>
public enum NonClientRegionKind
{
	Close = 0,
	Maximize = 1,
	Minimize = 2,
	Icon = 3,
	Caption = 4,
	TopBorder = 5,
	LeftBorder = 6,
	BottomBorder = 7,
	RightBorder = 8,
	Passthrough = 9,
}

public enum InputActivationState
{
	None = 0,
	Deactivated = 1,
#if GTK4_UWP
	ActivatedNotForeground = 2,
	ActivatedInForeground = 3,
#else
	Activated = 2,
#endif
}

public enum CrossSlidingState
{
	Started = 0,
	Dragging = 1,
	Selecting = 2,
	SelectSpeedBumping = 3,
	SpeedBumping = 4,
	Rearranging = 5,
	Completed = 6,
}

/// <summary>The distances, in device-independent pixels, at which a cross-slide changes state.</summary>
public struct CrossSlideThresholds : IEquatable<CrossSlideThresholds>
{
	public float SelectionStart;

	public float SpeedBumpStart;

	public float SpeedBumpEnd;

	public float RearrangeStart;

	public CrossSlideThresholds(float _SelectionStart, float _SpeedBumpStart, float _SpeedBumpEnd, float _RearrangeStart)
	{
		SelectionStart = _SelectionStart;
		SpeedBumpStart = _SpeedBumpStart;
		SpeedBumpEnd = _SpeedBumpEnd;
		RearrangeStart = _RearrangeStart;
	}

	public bool Equals(CrossSlideThresholds other) =>
		SelectionStart == other.SelectionStart && SpeedBumpStart == other.SpeedBumpStart
		&& SpeedBumpEnd == other.SpeedBumpEnd && RearrangeStart == other.RearrangeStart;

	public override bool Equals(object? obj) => obj is CrossSlideThresholds other && Equals(other);

	public override int GetHashCode() => HashCode.Combine(SelectionStart, SpeedBumpStart, SpeedBumpEnd, RearrangeStart);

	public static bool operator ==(CrossSlideThresholds left, CrossSlideThresholds right) => left.Equals(right);

	public static bool operator !=(CrossSlideThresholds left, CrossSlideThresholds right) => !left.Equals(right);
}

/// <summary>Arguments of the move-size events of a window (device pixels, screen coordinates).</summary>
public sealed class EnteringMoveSizeEventArgs
{
	internal EnteringMoveSizeEventArgs(MoveSizeOperation operation, PointInt32 pointer, WindowId window)
	{
		MoveSizeOperation = operation;
		PointerScreenPoint = pointer;
		MoveSizeWindowId = window;
	}

	public MoveSizeOperation MoveSizeOperation { get; }

	/// <summary>The window that moves or sizes; a handler may name another one to move instead.</summary>
	public WindowId MoveSizeWindowId { get; set; }

	public PointInt32 PointerScreenPoint { get; }
}

public sealed class EnteredMoveSizeEventArgs
{
	internal EnteredMoveSizeEventArgs(MoveSizeOperation operation, PointInt32 pointer)
	{
		MoveSizeOperation = operation;
		PointerScreenPoint = pointer;
	}

	public MoveSizeOperation MoveSizeOperation { get; }

	public PointInt32 PointerScreenPoint { get; }
}

public sealed class ExitedMoveSizeEventArgs
{
	internal ExitedMoveSizeEventArgs(MoveSizeOperation operation, PointInt32 pointer)
	{
		MoveSizeOperation = operation;
		PointerScreenPoint = pointer;
	}

	public MoveSizeOperation MoveSizeOperation { get; }

	public PointInt32 PointerScreenPoint { get; }
}

public sealed class WindowRectChangingEventArgs
{
	internal WindowRectChangingEventArgs(MoveSizeOperation operation, RectInt32 oldRect, RectInt32 newRect, PointInt32 pointer)
	{
		MoveSizeOperation = operation;
		OldWindowRect = oldRect;
		NewWindowRect = newRect;
		PointerScreenPoint = pointer;
	}

	public bool AllowRectChange { get; set; } = true;

	public MoveSizeOperation MoveSizeOperation { get; }

	public RectInt32 NewWindowRect { get; set; }

	public RectInt32 OldWindowRect { get; }

	public PointInt32 PointerScreenPoint { get; }

	public bool ShowWindow { get; set; } = true;
}

public sealed class WindowRectChangedEventArgs
{
	internal WindowRectChangedEventArgs(MoveSizeOperation operation, RectInt32 oldRect, RectInt32 newRect, PointInt32 pointer)
	{
		MoveSizeOperation = operation;
		OldWindowRect = oldRect;
		NewWindowRect = newRect;
		PointerScreenPoint = pointer;
	}

	public MoveSizeOperation MoveSizeOperation { get; }

	public RectInt32 NewWindowRect { get; }

	public RectInt32 OldWindowRect { get; }

	public PointInt32 PointerScreenPoint { get; }
}

public sealed class NonClientPointerEventArgs
{
	internal NonClientPointerEventArgs(NonClientRegionKind region, Point point, bool inRegion)
	{
		RegionKind = region;
		Point = point;
		IsPointInRegion = inRegion;
	}

	public bool IsPointInRegion { get; }

	public Point Point { get; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public NonClientRegionKind RegionKind { get; }
}

public sealed class NonClientCaptionTappedEventArgs
{
	internal NonClientCaptionTappedEventArgs(Point point)
	{
		Point = point;
	}

	public Point Point { get; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;
}

public sealed class NonClientRegionsChangedEventArgs
{
	internal NonClientRegionsChangedEventArgs(NonClientRegionKind[] regions)
	{
		ChangedRegions = regions;
	}

	public NonClientRegionKind[] ChangedRegions { get; }
}

/// <summary>Arguments of <see cref="InputActivationListener.InputActivationChanged"/>; the new state is on the listener.</summary>
public sealed class InputActivationListenerActivationChangedEventArgs
{
	internal InputActivationListenerActivationChangedEventArgs()
	{
	}
}

public sealed class InputLightDismissEventArgs
{
	internal InputLightDismissEventArgs()
	{
	}
}

/// <summary>Arguments of <see cref="GestureRecognizer.CrossSliding"/>.</summary>
public sealed class CrossSlidingEventArgs
{
	internal CrossSlidingEventArgs(CrossSlidingState state, Point position)
	{
		CrossSlidingState = state;
		Position = position;
	}

	public CrossSlidingState CrossSlidingState { get; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; }
}

public sealed class ManipulationInertiaStartingEventArgs
{
	internal ManipulationInertiaStartingEventArgs(Point position, ManipulationDelta delta, ManipulationDelta cumulative,
		ManipulationVelocities velocities)
	{
		Position = position;
		Delta = delta;
		Cumulative = cumulative;
		Velocities = velocities;
	}

	public ManipulationDelta Cumulative { get; }

	public ManipulationDelta Delta { get; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; }

	public ManipulationVelocities Velocities { get; }
}

/// <summary>The distances a mouse wheel notch stands for in a gesture recognizer; kept as set.</summary>
public sealed class MouseWheelParameters
{
	internal MouseWheelParameters()
	{
	}

	public Point CharTranslation { get; set; }

	public float DeltaRotationAngle { get; set; }

	public float DeltaScale { get; set; }

	public Point PageTranslation { get; set; }
}
