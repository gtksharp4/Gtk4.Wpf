using System.Numerics;

namespace Microsoft.UI.Composition.Interactions;

/// <summary>The tracker started a custom animation (<c>TryUpdate*WithAnimation</c>).</summary>
public sealed class InteractionTrackerCustomAnimationStateEnteredArgs
{
	internal InteractionTrackerCustomAnimationStateEnteredArgs(int requestId, bool isFromBinding)
	{
		RequestId = requestId;
		IsFromBinding = isFromBinding;
	}

	public bool IsFromBinding { get; }

	public int RequestId { get; }
}

/// <summary>The tracker came to rest.</summary>
public sealed class InteractionTrackerIdleStateEnteredArgs
{
	internal InteractionTrackerIdleStateEnteredArgs(int requestId, bool isFromBinding)
	{
		RequestId = requestId;
		IsFromBinding = isFromBinding;
	}

	public bool IsFromBinding { get; }

	public int RequestId { get; }
}

/// <summary>The tracker started inertia; the resting values are known and the modifiers have been applied.</summary>
public sealed class InteractionTrackerInertiaStateEnteredArgs
{
	internal InteractionTrackerInertiaStateEnteredArgs(int requestId, bool isFromBinding, bool isFromImpulse,
		Vector3 positionVelocity, float scaleVelocity, Vector3 naturalPosition, float naturalScale,
		Vector3? modifiedPosition, float? modifiedScale)
	{
		RequestId = requestId;
		IsFromBinding = isFromBinding;
		IsInertiaFromImpulse = isFromImpulse;
		PositionVelocityInPixelsPerSecond = positionVelocity;
		ScaleVelocityInPercentPerSecond = scaleVelocity;
		NaturalRestingPosition = naturalPosition;
		NaturalRestingScale = naturalScale;
		ModifiedRestingPosition = modifiedPosition;
		ModifiedRestingScale = modifiedScale;
	}

	public bool IsFromBinding { get; }

	public bool IsInertiaFromImpulse { get; }

	/// <summary>The position inertia ends at when a modifier changed it; null when none did.</summary>
	public Vector3? ModifiedRestingPosition { get; }

	public float? ModifiedRestingScale { get; }

	public Vector3 NaturalRestingPosition { get; }

	public float NaturalRestingScale { get; }

	public Vector3 PositionVelocityInPixelsPerSecond { get; }

	public int RequestId { get; }

	public float ScaleVelocityInPercentPerSecond { get; }
}

/// <summary>Input started moving the tracker.</summary>
public sealed class InteractionTrackerInteractingStateEnteredArgs
{
	internal InteractionTrackerInteractingStateEnteredArgs(int requestId, bool isFromBinding)
	{
		RequestId = requestId;
		IsFromBinding = isFromBinding;
	}

	public bool IsFromBinding { get; }

	public int RequestId { get; }
}

/// <summary>A <c>TryUpdate*</c> request arrived while the tracker could not take it.</summary>
public sealed class InteractionTrackerRequestIgnoredArgs
{
	internal InteractionTrackerRequestIgnoredArgs(int requestId)
	{
		RequestId = requestId;
	}

	public int RequestId { get; }
}

/// <summary>The position or the scale changed.</summary>
public sealed class InteractionTrackerValuesChangedArgs
{
	internal InteractionTrackerValuesChangedArgs(Vector3 position, float scale, int requestId)
	{
		Position = position;
		Scale = scale;
		RequestId = requestId;
	}

	public Vector3 Position { get; }

	/// <summary>The request the change belongs to; 0 for a change by input or by inertia that no request started.</summary>
	public int RequestId { get; }

	public float Scale { get; }
}
