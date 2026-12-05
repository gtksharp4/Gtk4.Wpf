using System;
using Windows.Foundation;

namespace Microsoft.UI.Input;

[Flags]
public enum GestureSettings : uint
{
	None = 0,
	Tap = 1,
	DoubleTap = 2,
	Hold = 4,
	HoldWithMouse = 8,
	RightTap = 16,
	Drag = 32,
	ManipulationTranslateX = 64,
	ManipulationTranslateY = 128,
	ManipulationTranslateRailsX = 256,
	ManipulationTranslateRailsY = 512,
	ManipulationRotate = 1024,
	ManipulationScale = 2048,
	ManipulationTranslateInertia = 4096,
	ManipulationRotateInertia = 8192,
	ManipulationScaleInertia = 16384,
	CrossSlide = 32768,
	ManipulationMultipleFingerPanning = 65536,
}

public enum DraggingState
{
	Started = 0,
	Continuing = 1,
	Completed = 2,
}

/// <summary>The change of a manipulation: since the last update (Delta) or since it began (Cumulative).</summary>
public struct ManipulationDelta : IEquatable<ManipulationDelta>
{
	public Point Translation;

	public float Scale;

	public float Rotation;

	public float Expansion;

	public ManipulationDelta(Point _Translation, float _Scale, float _Rotation, float _Expansion)
	{
		Translation = _Translation;
		Scale = _Scale;
		Rotation = _Rotation;
		Expansion = _Expansion;
	}

	public bool Equals(ManipulationDelta other) =>
		Translation == other.Translation && Scale == other.Scale && Rotation == other.Rotation
			&& Expansion == other.Expansion;

	public override bool Equals(object? obj) => obj is ManipulationDelta other && Equals(other);

	public override int GetHashCode() => Translation.GetHashCode() ^ Scale.GetHashCode() ^ Rotation.GetHashCode()
		^ Expansion.GetHashCode();

	public static bool operator ==(ManipulationDelta left, ManipulationDelta right) => left.Equals(right);

	public static bool operator !=(ManipulationDelta left, ManipulationDelta right) => !left.Equals(right);
}

/// <summary>The speed of a manipulation: pixels per millisecond, degrees per millisecond for the angular part.</summary>
public struct ManipulationVelocities : IEquatable<ManipulationVelocities>
{
	public Point Linear;

	public float Angular;

	public float Expansion;

	public ManipulationVelocities(Point _Linear, float _Angular, float _Expansion)
	{
		Linear = _Linear;
		Angular = _Angular;
		Expansion = _Expansion;
	}

	public bool Equals(ManipulationVelocities other) =>
		Linear == other.Linear && Angular == other.Angular && Expansion == other.Expansion;

	public override bool Equals(object? obj) => obj is ManipulationVelocities other && Equals(other);

	public override int GetHashCode() => Linear.GetHashCode() ^ Angular.GetHashCode() ^ Expansion.GetHashCode();

	public static bool operator ==(ManipulationVelocities left, ManipulationVelocities right) => left.Equals(right);

	public static bool operator !=(ManipulationVelocities left, ManipulationVelocities right) => !left.Equals(right);
}

public sealed class TappedEventArgs
{
	internal TappedEventArgs(Point position, uint tapCount)
	{
		Position = position;
		TapCount = tapCount;
	}

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; }

	public uint TapCount { get; }
}

public sealed class RightTappedEventArgs
{
	internal RightTappedEventArgs(Point position)
	{
		Position = position;
	}

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; }
}

public sealed class HoldingEventArgs
{
	internal HoldingEventArgs(Point position, HoldingState state)
	{
		Position = position;
		HoldingState = state;
	}

	public HoldingState HoldingState { get; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; }
}

public sealed class DraggingEventArgs
{
	internal DraggingEventArgs(Point position, DraggingState state)
	{
		Position = position;
		DraggingState = state;
	}

	public DraggingState DraggingState { get; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; }
}

public sealed class ManipulationStartedEventArgs
{
	internal ManipulationStartedEventArgs(Point position, ManipulationDelta cumulative)
	{
		Position = position;
		Cumulative = cumulative;
	}

	public ManipulationDelta Cumulative { get; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; }
}

public sealed class ManipulationUpdatedEventArgs
{
	internal ManipulationUpdatedEventArgs(
		Point position, ManipulationDelta delta, ManipulationDelta cumulative, ManipulationVelocities velocities)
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

public sealed class ManipulationCompletedEventArgs
{
	internal ManipulationCompletedEventArgs(Point position, ManipulationDelta cumulative, ManipulationVelocities velocities)
	{
		Position = position;
		Cumulative = cumulative;
		Velocities = velocities;
	}

	public ManipulationDelta Cumulative { get; }

	public PointerDeviceType PointerDeviceType => PointerDeviceType.Mouse;

	public Point Position { get; }

	public ManipulationVelocities Velocities { get; }
}
