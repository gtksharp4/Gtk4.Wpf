using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows.Media.Animation;

namespace System.Windows;

/// <summary>
/// Manages the visual states of a <see cref="Controls.Control"/> by transitioning
/// between <see cref="VisualState"/>s within <see cref="VisualStateGroup"/>s.
/// <para>
/// <c>GetVisualStateGroups</c> and <c>SetVisualStateGroups</c> operate on any
/// <see cref="FrameworkElement"/> (WPF semantics: VSM groups may be declared on
/// any element, not only <see cref="Controls.Control"/>).
/// <c>GoToState</c> takes any <see cref="FrameworkElement"/> and finds the groups on the root of its template.
/// </para>
/// <para>
/// A state change raises <see cref="VisualStateGroup.CurrentStateChanging"/> and
/// <see cref="VisualStateGroup.CurrentStateChanged"/>,
/// plays the group transition and begins the state storyboard, and applies <see cref="Setter"/>s (the previous
/// state's are reverted first).
/// </para>
/// </summary>
public class VisualStateManager
{
	// ── VisualStateGroups attached property ────────────────────────────────

	// ConditionalWeakTable: element is the key; no strong ref kept, so elements
	// are eligible for GC once they are unreachable from the app side.
	// Value type is ObservableCollection<VisualStateGroup> which has a public
	// parameterless constructor, satisfying ConditionalWeakTable's constraint.
	static readonly ConditionalWeakTable<FrameworkElement, ObservableCollection<VisualStateGroup>> _groups =
		new ConditionalWeakTable<FrameworkElement, ObservableCollection<VisualStateGroup>>();

	/// <summary>
	/// Returns the <see cref="VisualStateGroup"/>s attached to <paramref name="element"/>,
	/// or an empty list when none have been set.
	/// </summary>
	public static IList<VisualStateGroup> GetVisualStateGroups(FrameworkElement element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return _groups.GetOrCreateValue(element);
	}

	/// <summary>
	/// Replaces the <see cref="VisualStateGroup"/> list attached to
	/// <paramref name="element"/>.
	/// </summary>
	public static void SetVisualStateGroups(
		FrameworkElement element,
		IList<VisualStateGroup> groups)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));

		// Normalise to ObservableCollection<VisualStateGroup> so it fits the table value type.
		var collection = groups as ObservableCollection<VisualStateGroup>
		                 ?? new ObservableCollection<VisualStateGroup>(
			                 groups ?? (IEnumerable<VisualStateGroup>)Array.Empty<VisualStateGroup>());

		// ConditionalWeakTable: remove any existing entry then add the new one.
		_groups.Remove(element);
		_groups.Add(element, collection);
	}

	// ── GoToState ─────────────────────────────────────────────────────────

	/// <summary>
	/// Transitions <paramref name="control"/> to the state named <paramref name="stateName"/>. The groups are
	/// looked up on the root of the control's template (a <see cref="Controls.UserControl"/>'s content), as in WPF;
	/// when none are there, on the element itself.
	/// </summary>
	/// <param name="control">The element to transition.</param>
	/// <param name="stateName">The target state name.</param>
	/// <param name="useTransitions">
	/// Whether the group's <see cref="VisualTransition"/> for the change is used. The state's storyboard begins
	/// either way (dotnet/wpf <c>VisualStateManager.GoToStateInternal</c>).
	/// </param>
	/// <returns><c>true</c> when the named state was found (even if already active).</returns>
	public static bool GoToState(FrameworkElement control, string stateName, bool useTransitions)
	{
		if (control == null) throw new ArgumentNullException(nameof(control));
		if (stateName == null) throw new ArgumentNullException(nameof(stateName));

		var templateRoot = StateGroupsRootOf(control);
		if (templateRoot != null && GoToStateInternal(control, templateRoot, stateName, useTransitions))
			return true;
		return GoToStateInternal(control, control, stateName, useTransitions);
	}

	/// <summary>Transitions the state groups declared on <paramref name="stateGroupsRoot"/> to a state.</summary>
	public static bool GoToElementState(FrameworkElement stateGroupsRoot, string stateName, bool useTransitions)
	{
		if (stateGroupsRoot == null) throw new ArgumentNullException(nameof(stateGroupsRoot));
		if (stateName == null) throw new ArgumentNullException(nameof(stateName));
		return GoToStateInternal(stateGroupsRoot, stateGroupsRoot, stateName, useTransitions);
	}

	static FrameworkElement? StateGroupsRootOf(FrameworkElement control) => control switch
	{
		Controls.UserControl u => u.Content as FrameworkElement,
		Controls.Control c => c.TemplateRootInternal as FrameworkElement,
		_ => null,
	};

	static bool GoToStateInternal(
		FrameworkElement control, FrameworkElement root, string stateName, bool useTransitions)
	{
		if (!_groups.TryGetValue(root, out var groups)) return false;

		VisualStateGroup? group = null;
		VisualState? state = null;
		foreach (var g in groups)
		{
			state = g.FindState(stateName);
			if (state != null)
			{
				group = g;
				break;
			}
		}
		if (group == null || state == null) return false;

		var last = group.CurrentState;
		if (ReferenceEquals(last, state)) return true;

		group.RaiseChanging(control, root, state);

		// Revert the previous state's setters before applying the new ones, so they do not leak.
		RevertSetters(control, last, state);
		ApplySetters(control, state);

		var transition = useTransitions ? GetTransition(group, last, state) : null;
		var transitionBoard = transition?.Storyboard;

		// WPF StartNewThenStopOld: begin the new storyboards first so they snapshot the animated value the old
		// state left, then drop the old ones. A transition still running is superseded the same way.
		var pending = group.DetachPending();
		var immediate = transitionBoard == null || IsZeroDuration(transitionBoard);

		if (immediate)
		{
			BeginState(root, state);
			StopOld(root, last, pending);
			group.CurrentState = state;
			group.RaiseChanged(control, root, last, state);
			return true;
		}

		group.CurrentState = state;
		void OnDone(object? s, EventArgs e)
		{
			transitionBoard!.Completed -= OnDone;
			group.PendingTransition = null;
			BeginState(root, state);
			transitionBoard.Remove(root);
			group.RaiseChanged(control, root, last, state);
		}
		transitionBoard!.Completed += OnDone;
		group.PendingTransition = (transitionBoard, OnDone, root);
		transitionBoard.Begin(root, HandoffBehavior.SnapshotAndReplace, true);
		StopOld(root, last, pending);
		return true;
	}

	static bool IsZeroDuration(Storyboard board)
	{
		var d = board.ResolveDuration();
		return d.HasTimeSpan && d.TimeSpan == TimeSpan.Zero;
	}

	static void StopOld(FrameworkElement root, VisualState? last,
		(Storyboard Board, EventHandler Handler, FrameworkElement Root)? pending)
	{
		pending?.Board.Remove(pending.Value.Root);
		last?.Storyboard?.Remove(root);
	}

	static void BeginState(FrameworkElement root, VisualState state) =>
		state.Storyboard?.Begin(root, HandoffBehavior.SnapshotAndReplace, true);

	// WPF GetTransition: From+To (3) beats To only (2), From only (1); a non-matching named end disqualifies;
	// the default (nameless) transition is the fallback.
	static VisualTransition? GetTransition(VisualStateGroup group, VisualState? from, VisualState to)
	{
		VisualTransition? best = null, fallback = null;
		int bestScore = -1;
		foreach (var t in group.Transitions)
		{
			if (t.IsDefault)
			{
				fallback ??= t;
				continue;
			}
			int score = 0;
			var tFrom = t.From == null ? null : group.FindState(t.From);
			var tTo = t.To == null ? null : group.FindState(t.To);
			if (ReferenceEquals(from, tFrom)) score += 1;
			else if (tFrom != null) score = -1;
			if (ReferenceEquals(to, tTo)) score += 2;
			else if (tTo != null) score = -1;
			if (score > bestScore)
			{
				bestScore = score;
				best = t;
			}
		}
		return bestScore >= 0 ? best : fallback;
	}

	// ── Setter application / revert ───────────────────────────────────────

	static void ApplySetters(FrameworkElement control, VisualState state)
	{
		foreach (var setter in state.Setters)
			setter.Apply(control);
	}

	/// <summary>
	/// Clears DPs that were set by <paramref name="previousState"/> but are NOT
	/// also set by <paramref name="nextState"/>.  Reverts them to the layer beneath
	/// (local value or default) so the state's effects do not persist after exit.
	/// When <paramref name="previousState"/> is null (first transition) nothing is done.
	/// </summary>
	static void RevertSetters(
		FrameworkElement control,
		VisualState? previousState,
		VisualState nextState)
	{
		if (previousState == null) return;

		// Build a fast lookup of DPs the NEXT state touches.
		var nextDps = new System.Collections.Generic.HashSet<DependencyProperty>(
			System.Collections.Generic.ReferenceEqualityComparer.Instance);
		foreach (var s in nextState.Setters)
			if (s.Property != null) nextDps.Add(s.Property);

		// Clear any DP the previous state applied that the next state does not re-set.
		foreach (var setter in previousState.Setters)
		{
			if (setter.Property != null && !nextDps.Contains(setter.Property))
				control.ClearValue(setter.Property);
		}
	}
}
