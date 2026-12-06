using System;

namespace Microsoft.UI.Composition.Interactions;

/// <summary>The axes two bound trackers share (a flags value).</summary>
[Flags]
public enum InteractionBindingAxisModes
{
	None = 0,
	PositionX = 1,
	PositionY = 2,
	Scale = 4,
}

/// <summary>
/// What a source does with an input its tracker cannot use (it is at the end of the range on that axis):
/// <c>Auto</c> lets it reach the ancestors of the source's element, <c>Always</c> lets it reach them too whatever the
/// tracker does, <c>Never</c> keeps it.
/// </summary>
public enum InteractionChainingMode
{
	Auto = 0,
	Always = 1,
	Never = 2,
}

public enum InteractionSourceMode
{
	Disabled = 0,
	EnabledWithInertia = 1,
	EnabledWithoutInertia = 2,
}

public enum InteractionSourceRedirectionMode
{
	Disabled = 0,
	Enabled = 1,
}

public enum InteractionTrackerClampingOption
{
	Auto = 0,
	Disabled = 1,
}

public enum InteractionTrackerPositionUpdateOption
{
	Default = 0,
	AllowActiveCustomScaleAnimation = 1,
}

/// <summary>Which inputs a <see cref="VisualInteractionSource"/> takes without a call to TryRedirectForManipulation.</summary>
public enum VisualInteractionSourceRedirectionMode
{
	Off = 0,
	CapableTouchpadOnly = 1,
	PointerWheelOnly = 2,
	CapableTouchpadAndPointerWheel = 3,
}

/// <summary>Marks an object an <see cref="InteractionTracker"/> takes its input from.</summary>
public interface ICompositionInteractionSource
{
}

/// <summary>Receives the changes of an <see cref="InteractionTracker"/>.</summary>
public interface IInteractionTrackerOwner
{
	void CustomAnimationStateEntered(InteractionTracker sender, InteractionTrackerCustomAnimationStateEnteredArgs args);

	void IdleStateEntered(InteractionTracker sender, InteractionTrackerIdleStateEnteredArgs args);

	void InertiaStateEntered(InteractionTracker sender, InteractionTrackerInertiaStateEnteredArgs args);

	void InteractingStateEntered(InteractionTracker sender, InteractionTrackerInteractingStateEnteredArgs args);

	void RequestIgnored(InteractionTracker sender, InteractionTrackerRequestIgnoredArgs args);

	void ValuesChanged(InteractionTracker sender, InteractionTrackerValuesChangedArgs args);
}
