using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>Finds the targets of theme animations and turns directions into vectors.</summary>
static class ThemeSupport
{
	/// <summary>
	/// The element a theme animation acts on: the explicit target, else <c>Storyboard.SetTarget</c>, else the name
	/// (the animation's own TargetName, or the attached <c>Storyboard.TargetName</c>) looked up in the name scope.
	/// </summary>
	public static UIElement? Resolve(Timeline animation, string? ownName, DependencyObject? ownTarget,
		Func<string, DependencyObject?> find)
	{
		var target = ownTarget ?? Storyboard.TargetObjectOf(animation);
		if (target == null)
		{
			string name = !string.IsNullOrEmpty(ownName) ? ownName! : Storyboard.GetTargetName(animation);
			if (!string.IsNullOrEmpty(name))
				target = find(name);
		}
		return target as UIElement;
	}

	/// <summary>The direction as a vector of the given length: Left is -X, Top is -Y.</summary>
	public static Vector2 Direction(AnimationDirection direction, double length) => direction switch
	{
		AnimationDirection.Left => new Vector2((float)-length, 0),
		AnimationDirection.Top => new Vector2(0, (float)-length),
		AnimationDirection.Right => new Vector2((float)length, 0),
		_ => new Vector2(0, (float)length),
	};

	public static Vector2 Offset(double x, double y) => new Vector2((float)x, (float)y);

	public static ThemeValues Fade(double opacity) => new ThemeValues { Opacity = opacity, Scale = Vector2.One };

	public static double Mix(double from, double to, double p) => from + (to - from) * p;

	public static IEnumerable<ThemeEffect> One(ThemeEffect? effect)
	{
		if (effect != null)
			yield return effect;
	}

	public static ThemeEffect? Effect(Timeline source, UIElement? target, Func<double, ThemeValues> sample) =>
		target == null ? null : new ThemeEffect(source, target, sample);

	/// <summary>A move from <paramref name="from"/> to the element's place, along the decelerate curve.</summary>
	public static ThemeValues Slide(Vector2 from, double progress)
	{
		var values = ThemeValues.Identity;
		values.Translate = from * (float)(1 - progress);
		return values;
	}

	/// <summary>A uniform scale.</summary>
	public static ThemeValues Zoom(double scale)
	{
		var values = ThemeValues.Identity;
		values.Scale = new Vector2((float)scale, (float)scale);
		return values;
	}
}

/*
 * The theme animations. Each one is a Timeline that a Storyboard runs: it moves, scales and fades the element it
 * targets (by TargetName, or Storyboard.SetTarget) and holds its end state until the storyboard stops, like any
 * animation with the default FillBehavior. Microsoft does not document the exact curve and length of every theme
 * animation, so these use the Fluent decelerate and accelerate curves with round durations (see ThemeCurves); an
 * explicit Duration overrides the length. The element is moved with UIElement.Translation and UIElement.Scale (a
 * scale is about the centre of the element at the time it starts) and faded with an overlay on Opacity, so its own
 * values come back when the storyboard is stopped.
 */

/// <summary>Fades the target in from transparent to its opacity over 250 ms.</summary>
public sealed class FadeInThemeAnimation : Timeline
{
	public FadeInThemeAnimation()
	{
	}

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(FadeInThemeAnimation), new PropertyMetadata(null!));

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(250);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Fade(ThemeCurves.Decelerate.Solve(t))));
}

/// <summary>Fades the target out to transparent over 167 ms and keeps it transparent while the storyboard fills.</summary>
public sealed class FadeOutThemeAnimation : Timeline
{
	public FadeOutThemeAnimation()
	{
	}

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(FadeOutThemeAnimation), new PropertyMetadata(null!));

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(167);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Fade(1 - ThemeCurves.Accelerate.Solve(t))));
}

/// <summary>Fades the target in while it moves from the offsets to its place over 367 ms.</summary>
public sealed class PopInThemeAnimation : Timeline
{
	public PopInThemeAnimation()
	{
	}

	public static DependencyProperty FromHorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromHorizontalOffset), typeof(double), typeof(PopInThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty FromVerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromVerticalOffset), typeof(double), typeof(PopInThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(PopInThemeAnimation), new PropertyMetadata(null!));

	public double FromHorizontalOffset
	{
		get => (double)GetValue(FromHorizontalOffsetProperty);
		set => SetValue(FromHorizontalOffsetProperty, value);
	}

	public double FromVerticalOffset
	{
		get => (double)GetValue(FromVerticalOffsetProperty);
		set => SetValue(FromVerticalOffsetProperty, value);
	}

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(367);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find)
	{
		var from = ThemeSupport.Offset(FromHorizontalOffset, FromVerticalOffset);
		return ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find), t =>
		{
			double e = ThemeCurves.Decelerate.Solve(t);
			var values = ThemeSupport.Fade(e);
			values.Translate = from * (float)(1 - e);
			return values;
		}));
	}
}

/// <summary>Fades the target out over 167 ms and keeps it transparent while the storyboard fills.</summary>
public sealed class PopOutThemeAnimation : Timeline
{
	public PopOutThemeAnimation()
	{
	}

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(PopOutThemeAnimation), new PropertyMetadata(null!));

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(167);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Fade(1 - ThemeCurves.Accelerate.Solve(t))));
}

/// <summary>Shrinks the target to 98 % of its size over 100 ms, the press feedback of a tile or button.</summary>
public sealed class PointerDownThemeAnimation : Timeline
{
	public PointerDownThemeAnimation()
	{
	}

	/// <summary>The scale a pressed target is shrunk to.</summary>
	internal const double PressedScale = 0.98;

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(PointerDownThemeAnimation), new PropertyMetadata(null!));

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(100);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Zoom(ThemeSupport.Mix(1, PressedScale, ThemeCurves.Decelerate.Solve(t)))));
}

/// <summary>Returns the target from the scale of <see cref="PointerDownThemeAnimation"/> to its size over 250 ms.</summary>
public sealed class PointerUpThemeAnimation : Timeline
{
	public PointerUpThemeAnimation()
	{
	}

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(PointerUpThemeAnimation), new PropertyMetadata(null!));

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(250);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Zoom(
				ThemeSupport.Mix(PointerDownThemeAnimation.PressedScale, 1, ThemeCurves.Decelerate.Solve(t)))));
}

/// <summary>Moves the target from an offset to its place over 400 ms: what an element does when layout moved it.</summary>
public sealed class RepositionThemeAnimation : Timeline
{
	public RepositionThemeAnimation()
	{
	}

	public static DependencyProperty FromHorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromHorizontalOffset), typeof(double), typeof(RepositionThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty FromVerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromVerticalOffset), typeof(double), typeof(RepositionThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(RepositionThemeAnimation), new PropertyMetadata(null!));

	public double FromHorizontalOffset
	{
		get => (double)GetValue(FromHorizontalOffsetProperty);
		set => SetValue(FromHorizontalOffsetProperty, value);
	}

	public double FromVerticalOffset
	{
		get => (double)GetValue(FromVerticalOffsetProperty);
		set => SetValue(FromVerticalOffsetProperty, value);
	}

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(400);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find)
	{
		var from = ThemeSupport.Offset(FromHorizontalOffset, FromVerticalOffset);
		return ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Slide(from, ThemeCurves.Decelerate.Solve(t))));
	}
}

/// <summary>Moves the target from the offsets to its place over 500 ms, the return of a swiped element.</summary>
public sealed class SwipeBackThemeAnimation : Timeline
{
	public SwipeBackThemeAnimation()
	{
	}

	public static DependencyProperty FromHorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromHorizontalOffset), typeof(double), typeof(SwipeBackThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty FromVerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(FromVerticalOffset), typeof(double), typeof(SwipeBackThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(SwipeBackThemeAnimation), new PropertyMetadata(null!));

	public double FromHorizontalOffset
	{
		get => (double)GetValue(FromHorizontalOffsetProperty);
		set => SetValue(FromHorizontalOffsetProperty, value);
	}

	public double FromVerticalOffset
	{
		get => (double)GetValue(FromVerticalOffsetProperty);
		set => SetValue(FromVerticalOffsetProperty, value);
	}

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(500);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find)
	{
		var from = ThemeSupport.Offset(FromHorizontalOffset, FromVerticalOffset);
		return ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Slide(from, ThemeCurves.Decelerate.Solve(t))));
	}
}

/// <summary>Moves the target from its place to the offsets over 450 ms and holds it there: a hint that it can be swiped.</summary>
public sealed class SwipeHintThemeAnimation : Timeline
{
	public SwipeHintThemeAnimation()
	{
	}

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(SwipeHintThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ToHorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(ToHorizontalOffset), typeof(double), typeof(SwipeHintThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty ToVerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(ToVerticalOffset), typeof(double), typeof(SwipeHintThemeAnimation), new PropertyMetadata(0.0));

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	public double ToHorizontalOffset
	{
		get => (double)GetValue(ToHorizontalOffsetProperty);
		set => SetValue(ToHorizontalOffsetProperty, value);
	}

	public double ToVerticalOffset
	{
		get => (double)GetValue(ToVerticalOffsetProperty);
		set => SetValue(ToVerticalOffsetProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(450);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find)
	{
		var to = ThemeSupport.Offset(ToHorizontalOffset, ToVerticalOffset);
		return ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Slide(to, 1 - ThemeCurves.Decelerate.Solve(t))));
	}
}

/// <summary>Fades the dragged target to 80 % opacity over 160 ms and holds it while the storyboard fills.</summary>
public sealed class DragItemThemeAnimation : Timeline
{
	public DragItemThemeAnimation()
	{
	}

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(DragItemThemeAnimation), new PropertyMetadata(null!));

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(160);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Fade(ThemeSupport.Mix(1, 0.8, ThemeCurves.Decelerate.Solve(t)))));
}

/// <summary>Moves the target by <see cref="ToOffset"/> in <see cref="Direction"/> over 160 ms: it makes room for a dragged item.</summary>
public sealed class DragOverThemeAnimation : Timeline
{
	public DragOverThemeAnimation()
	{
	}

	public static DependencyProperty DirectionProperty { get; } = DependencyProperty.Register(
		nameof(Direction), typeof(AnimationDirection), typeof(DragOverThemeAnimation),
		new PropertyMetadata(AnimationDirection.Left));

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(DragOverThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ToOffsetProperty { get; } = DependencyProperty.Register(
		nameof(ToOffset), typeof(double), typeof(DragOverThemeAnimation), new PropertyMetadata(0.0));

	public AnimationDirection Direction
	{
		get => (AnimationDirection)GetValue(DirectionProperty);
		set => SetValue(DirectionProperty, value);
	}

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	public double ToOffset
	{
		get => (double)GetValue(ToOffsetProperty);
		set => SetValue(ToOffsetProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(160);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find)
	{
		var to = ThemeSupport.Direction(Direction, ToOffset);
		return ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Slide(to, 1 - ThemeCurves.Decelerate.Solve(t))));
	}
}

/// <summary>Shrinks the item a drag would drop on to 95 % of its size over 160 ms.</summary>
public sealed class DropTargetItemThemeAnimation : Timeline
{
	public DropTargetItemThemeAnimation()
	{
	}

	public static DependencyProperty TargetNameProperty { get; } = DependencyProperty.Register(
		nameof(TargetName), typeof(string), typeof(DropTargetItemThemeAnimation), new PropertyMetadata(null!));

	public string TargetName
	{
		get => (string)GetValue(TargetNameProperty);
		set => SetValue(TargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(160);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		ThemeSupport.One(ThemeSupport.Effect(this, ThemeSupport.Resolve(this, TargetName, null, find),
			t => ThemeSupport.Zoom(ThemeSupport.Mix(1, 0.95, ThemeCurves.Decelerate.Solve(t)))));
}
