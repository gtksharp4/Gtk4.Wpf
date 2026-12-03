using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using GColor = global::Windows.UI.Color;
using GPoint = global::Windows.Foundation.Point;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The animations a <see cref="VisualTransition"/> with a <c>GeneratedDuration</c> derives itself: every property the
/// leaving or the entering state holds moves from the value it had to the value it gets, over the duration.
/// Doubles, colours, points and solid-colour brushes interpolate; other types switch at once.
/// </summary>
static class GeneratedTransitions
{
	public static bool IsGenerated(VisualTransition? transition) =>
		transition != null && transition.GeneratedDuration.HasTimeSpan
		&& transition.GeneratedDuration.TimeSpan > TimeSpan.Zero;

	/// <summary>The values the old state's slots show right now (animated values included).</summary>
	public static Dictionary<(DependencyObject, DependencyProperty), object?> Snapshot(VisualState? old)
	{
		var from = new Dictionary<(DependencyObject, DependencyProperty), object?>();
		if (old != null)
			foreach (var slot in old.HeldSlots)
				from[(slot.Owner, slot.Property)] = slot.Owner.GetValue(slot.Property);
		return from;
	}

	/// <summary>
	/// Builds the transition storyboard: the generated animations first, the explicit storyboard of the transition
	/// after them so it wins where both animate a property. Null when nothing needs to play.
	/// </summary>
	public static Storyboard? Build(
		VisualTransition transition, Dictionary<(DependencyObject, DependencyProperty), object?> from,
		VisualState entering)
	{
		foreach (var slot in entering.HeldSlots)
			if (!from.ContainsKey((slot.Owner, slot.Property)))
				from[(slot.Owner, slot.Property)] = slot.Before;
		var board = new Storyboard();
		var duration = transition.GeneratedDuration;
		foreach (var pair in from)
		{
			var (owner, property) = pair.Key;
			object? before = pair.Value;
			object? after = owner.GetValue(property);
			var animation = Create(before, after, owner, property);
			if (animation == null)
				continue;
			animation.Duration = duration;
			if (animation is DoubleAnimation d)
				d.EasingFunction = transition.GeneratedEasingFunction;
			else if (animation is ColorAnimation c)
				c.EasingFunction = transition.GeneratedEasingFunction;
			else if (animation is PointAnimation p)
				p.EasingFunction = transition.GeneratedEasingFunction;
			board.Children.Add(animation);
		}
		if (transition.Storyboard != null)
			board.Children.Add(transition.Storyboard);
		return board.Children.Count == 0 ? null : board;
	}

	static Timeline? Create(object? before, object? after, DependencyObject owner, DependencyProperty property)
	{
		if (Equals(before, after))
			return null;
		Timeline animation;
		Func<object?, object?>? wrap = null;
		if (before is double bd && after is double ad)
			animation = new DoubleAnimation { From = bd, To = ad };
		else if (before is GColor bc && after is GColor ac)
			animation = new ColorAnimation { From = bc, To = ac };
		else if (before is GPoint bp && after is GPoint ap)
			animation = new PointAnimation { From = bp, To = ap };
		else if (before is SolidColorBrush bb && after is SolidColorBrush ab)
		{
			animation = new ColorAnimation { From = bb.Color, To = ab.Color };
			double opacity = ab.Opacity;
			wrap = color => new SolidColorBrush((GColor)color!) { Opacity = opacity };
		}
		else
			return null;
		Storyboard.SetDirectTarget(animation, PropertyPathResolver.ForProperty(owner, property, wrap));
		return animation;
	}
}
