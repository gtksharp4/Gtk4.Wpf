using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media.Animation;
using GColor = global::Windows.UI.Color;
using GPoint = global::Windows.Foundation.Point;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The animations a <see cref="VisualTransition"/> with a <c>GeneratedDuration</c> derives itself, as WinUI does: the
/// Double, Color and Point animations of the leaving and entering states' storyboards move from the value the property
/// has to the value the entering state gives it, over the duration. Setters are not animated (they apply at once) and
/// Object animations switch at once.
/// </summary>
static class GeneratedTransitions
{
	public sealed class Entry
	{
		public PropertyPathResolver Path = null!;
		public object From = null!;
		public Timeline? Entering;
	}

	public static bool IsGenerated(VisualTransition? transition) =>
		transition != null && transition.GeneratedDuration.HasTimeSpan
		&& transition.GeneratedDuration.TimeSpan > TimeSpan.Zero;

	static bool IsInterpolable(Timeline leaf) =>
		leaf is DoubleAnimation or DoubleAnimationUsingKeyFrames or ColorAnimation or ColorAnimationUsingKeyFrames
			or PointAnimation;

	/// <summary>
	/// The properties the transition moves, with the value each shows right now (animated values included): those the
	/// leaving state's storyboard or the still running generated animations hold, and those the entering one animates.
	/// </summary>
	public static Dictionary<(DependencyObject, DependencyProperty), Entry> Snapshot(
		VisualState? old, VisualState entering, IEnumerable<Storyboard>? running, FrameworkElement root)
	{
		var plan = new Dictionary<(DependencyObject, DependencyProperty), Entry>();
		if (running != null)
			foreach (var board in running)
				Collect(plan, board, false);
		if (old?.Storyboard != null)
		{
			old.Storyboard.NameScopeRoot = root;
			Collect(plan, old.Storyboard, false);
		}
		if (entering.Storyboard != null)
		{
			entering.Storyboard.NameScopeRoot = root;
			Collect(plan, entering.Storyboard, true);
		}
		return plan;
	}

	static void Collect(Dictionary<(DependencyObject, DependencyProperty), Entry> plan, Storyboard board, bool entering)
	{
		foreach (var (leaf, path) in new StoryboardRun(board).ResolveLeaves())
		{
			if (!IsInterpolable(leaf))
				continue;
			var key = (path.Owner, path.Property);
			if (!plan.TryGetValue(key, out var entry))
			{
				object? current = Unwrap(path, path.Owner.GetValue(path.Property));
				if (current is not (double or GColor or GPoint))
					continue;
				entry = new Entry { Path = path, From = current };
				plan[key] = entry;
			}
			if (entering)
				entry.Entering = leaf;
		}
	}

	/// <summary>A path through a brush colour writes a whole brush; its value is the brush's colour.</summary>
	static object? Unwrap(PropertyPathResolver path, object? value) =>
		path.Wrap == null ? value : (value as Microsoft.UI.Xaml.Media.SolidColorBrush)?.Color;

	/// <summary>The Object animations of the entering state: they switch at once when the transition begins.</summary>
	public static Storyboard? SwitchAtOnce(VisualState entering, FrameworkElement root)
	{
		if (entering.Storyboard == null)
			return null;
		var board = new Storyboard { NameScopeRoot = root };
		foreach (var leaf in entering.Storyboard.Leaves())
			if (leaf is ObjectAnimationUsingKeyFrames)
				board.Children.Add(leaf);
		return board.Children.Count == 0 ? null : board;
	}

	/// <summary>
	/// Builds the generated animations, called after the entering state's setters apply. Each goes from the snapshot to
	/// the end value of the entering storyboard's animation, or to the property's value without it when only the
	/// leaving state animated it. Null when nothing needs to play.
	/// </summary>
	public static Storyboard? Build(VisualTransition transition, Dictionary<(DependencyObject, DependencyProperty), Entry> plan)
	{
		var board = new Storyboard();
		foreach (var entry in plan.Values)
		{
			var owner = entry.Path.Owner;
			var property = entry.Path.Property;
			object? to = entry.Entering == null
				? Unwrap(entry.Path, owner.GetValue(property))
				: entry.Entering.Evaluate(entry.Entering.IterationDuration, entry.Entering.IterationDuration,
					Unwrap(entry.Path, owner.GetBaseValue(property)));
			var animation = Create(entry.From, to);
			if (animation == null)
				continue;
			animation.Duration = transition.GeneratedDuration;
			Storyboard.SetDirectTarget(animation, entry.Path);
			board.Children.Add(animation);
		}
		return board.Children.Count == 0 ? null : board;

		Timeline? Create(object from, object? target)
		{
			if (Equals(from, target))
				return null;
			var ease = transition.GeneratedEasingFunction;
			if (from is double fd && target is double td)
				return new DoubleAnimation { From = fd, To = td, EasingFunction = ease };
			if (from is GColor fc && target is GColor tc)
				return new ColorAnimation { From = fc, To = tc, EasingFunction = ease };
			if (from is GPoint fp && target is GPoint tp)
				return new PointAnimation { From = fp, To = tp, EasingFunction = ease };
			return null;
		}
	}
}
