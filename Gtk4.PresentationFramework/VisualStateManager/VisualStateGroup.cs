using System.Collections.Generic;
using System.Windows.Markup;

namespace System.Windows;

/// <summary>
/// Groups mutually-exclusive <see cref="VisualState"/> objects.
/// A <see cref="Controls.Control"/> is in exactly one state per group at a time.
/// </summary>
[ContentProperty("States")]
[RuntimeNameProperty("Name")]
public class VisualStateGroup
{
	/// <summary>The name of this group (e.g. <c>"CommonStates"</c>).</summary>
	public string Name { get; set; } = string.Empty;

	/// <summary>The states that belong to this group.</summary>
	public IList<VisualState> States { get; } = new List<VisualState>();

	/// <summary>The transitions between the states of this group.</summary>
	public IList<VisualTransition> Transitions { get; } = new List<VisualTransition>();

	/// <summary>The currently active state, or <c>null</c> when none has been applied.</summary>
	public VisualState? CurrentState { get; internal set; }

	/// <summary>
	/// Raised just before the state transition completes.
	/// Passes the new <see cref="VisualState"/> as <c>e.NewState</c>.
	/// </summary>
	public event EventHandler<VisualStateChangedEventArgs>? CurrentStateChanging;

	/// <summary>
	/// Raised after the state transition completes.
	/// Passes the new <see cref="VisualState"/> as <c>e.NewState</c>.
	/// </summary>
	public event EventHandler<VisualStateChangedEventArgs>? CurrentStateChanged;

	/// <summary>
	/// Finds the state with the given <paramref name="stateName"/>, or <c>null</c>.
	/// </summary>
	internal (Media.Animation.Storyboard Board, EventHandler Handler, FrameworkElement Root)? PendingTransition;

	// Detaches a transition still running so it cannot start a stale state; the caller removes its clocks.
	internal (Media.Animation.Storyboard Board, EventHandler Handler, FrameworkElement Root)? DetachPending()
	{
		if (PendingTransition is not { } p) return null;
		PendingTransition = null;
		p.Board.Completed -= p.Handler;
		return p;
	}

	internal VisualState? FindState(string stateName)
	{
		foreach (var s in States)
			if (s.Name == stateName) return s;
		return null;
	}

	internal void RaiseChanging(FrameworkElement control, FrameworkElement root, VisualState newState)
		=> CurrentStateChanging?.Invoke(control,
			new VisualStateChangedEventArgs(CurrentState, newState, control as Controls.Control, this, root));

	/// <param name="oldState">The state that was active before the transition.</param>
	/// <param name="newState">The state that is now active.</param>
	internal void RaiseChanged(
		FrameworkElement control, FrameworkElement root, VisualState? oldState, VisualState newState)
		=> CurrentStateChanged?.Invoke(control,
			new VisualStateChangedEventArgs(oldState, newState, control as Controls.Control, this, root));
}

/// <summary>Event args for <see cref="VisualStateGroup"/> state-change events.</summary>
public sealed class VisualStateChangedEventArgs : EventArgs
{
	/// <summary>The state that was active before the transition (may be <c>null</c>).</summary>
	public VisualState? OldState { get; }

	/// <summary>The state that is now active.</summary>
	public VisualState NewState { get; }

	/// <summary>The control whose state changed, or null when the state changed on a non-control root.</summary>
	public Controls.Control? Control { get; }

	/// <summary>The element that holds the state groups.</summary>
	public FrameworkElement StateGroupsRoot { get; }

	/// <summary>The group in which the transition occurred.</summary>
	public VisualStateGroup StateGroup { get; }

	internal VisualStateChangedEventArgs(
		VisualState? oldState,
		VisualState newState,
		Controls.Control? control,
		VisualStateGroup stateGroup,
		FrameworkElement stateGroupsRoot)
	{
		OldState = oldState;
		NewState = newState;
		Control = control;
		StateGroup = stateGroup;
		StateGroupsRoot = stateGroupsRoot;
	}
}