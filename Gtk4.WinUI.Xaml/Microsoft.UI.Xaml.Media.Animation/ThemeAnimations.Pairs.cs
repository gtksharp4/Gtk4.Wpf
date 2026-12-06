using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>
/// Drill in: the entering target scales up from 84 % to its size while it fades in, the leaving target scales up to
/// 106 % while it fades out, over 400 ms. The targets are named by <see cref="EntranceTargetName"/> and
/// <see cref="ExitTargetName"/>, or set as <see cref="EntranceTarget"/> and <see cref="ExitTarget"/>.
/// </summary>
public sealed class DrillInThemeAnimation : Timeline
{
	public DrillInThemeAnimation()
	{
	}

	public static DependencyProperty EntranceTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(EntranceTargetName), typeof(string), typeof(DrillInThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty EntranceTargetProperty { get; } = DependencyProperty.Register(
		nameof(EntranceTarget), typeof(DependencyObject), typeof(DrillInThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ExitTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(ExitTargetName), typeof(string), typeof(DrillInThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ExitTargetProperty { get; } = DependencyProperty.Register(
		nameof(ExitTarget), typeof(DependencyObject), typeof(DrillInThemeAnimation), new PropertyMetadata(null!));

	public DependencyObject EntranceTarget
	{
		get => (DependencyObject)GetValue(EntranceTargetProperty);
		set => SetValue(EntranceTargetProperty, value);
	}

	public string EntranceTargetName
	{
		get => (string)GetValue(EntranceTargetNameProperty);
		set => SetValue(EntranceTargetNameProperty, value);
	}

	public DependencyObject ExitTarget
	{
		get => (DependencyObject)GetValue(ExitTargetProperty);
		set => SetValue(ExitTargetProperty, value);
	}

	public string ExitTargetName
	{
		get => (string)GetValue(ExitTargetNameProperty);
		set => SetValue(ExitTargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(400);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		Drill(this, find, EntranceTargetName, EntranceTarget, ExitTargetName, ExitTarget, 0.84, 1, 1, 1.06);

	/// <summary>The entering target scales from <paramref name="enterFrom"/> to <paramref name="enterTo"/> and fades in, the leaving one fades out.</summary>
	internal static IEnumerable<ThemeEffect> Drill(Timeline source, Func<string, DependencyObject?> find,
		string entranceName, DependencyObject entrance, string exitName, DependencyObject exit,
		double enterFrom, double enterTo, double exitFrom, double exitTo)
	{
		var entering = ThemeSupport.Effect(source, ThemeSupport.Resolve(source, entranceName, entrance, find), t =>
		{
			double e = ThemeCurves.Decelerate.Solve(t);
			var values = ThemeSupport.Zoom(ThemeSupport.Mix(enterFrom, enterTo, e));
			values.Opacity = e;
			return values;
		});
		var leaving = ThemeSupport.Effect(source, ThemeSupport.Resolve(source, exitName, exit, find), t =>
		{
			double e = ThemeCurves.Accelerate.Solve(t);
			var values = ThemeSupport.Zoom(ThemeSupport.Mix(exitFrom, exitTo, e));
			values.Opacity = 1 - e;
			return values;
		});
		if (entering != null)
			yield return entering;
		if (leaving != null)
			yield return leaving;
	}
}

/// <summary>
/// Drill out, the return of <see cref="DrillInThemeAnimation"/>: the entering target scales down from 106 % to its size
/// while it fades in, the leaving target scales down to 84 % while it fades out, over 400 ms.
/// </summary>
public sealed class DrillOutThemeAnimation : Timeline
{
	public DrillOutThemeAnimation()
	{
	}

	public static DependencyProperty EntranceTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(EntranceTargetName), typeof(string), typeof(DrillOutThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty EntranceTargetProperty { get; } = DependencyProperty.Register(
		nameof(EntranceTarget), typeof(DependencyObject), typeof(DrillOutThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ExitTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(ExitTargetName), typeof(string), typeof(DrillOutThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ExitTargetProperty { get; } = DependencyProperty.Register(
		nameof(ExitTarget), typeof(DependencyObject), typeof(DrillOutThemeAnimation), new PropertyMetadata(null!));

	public DependencyObject EntranceTarget
	{
		get => (DependencyObject)GetValue(EntranceTargetProperty);
		set => SetValue(EntranceTargetProperty, value);
	}

	public string EntranceTargetName
	{
		get => (string)GetValue(EntranceTargetNameProperty);
		set => SetValue(EntranceTargetNameProperty, value);
	}

	public DependencyObject ExitTarget
	{
		get => (DependencyObject)GetValue(ExitTargetProperty);
		set => SetValue(ExitTargetProperty, value);
	}

	public string ExitTargetName
	{
		get => (string)GetValue(ExitTargetNameProperty);
		set => SetValue(ExitTargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(400);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		DrillInThemeAnimation.Drill(this, find, EntranceTargetName, EntranceTarget, ExitTargetName, ExitTarget,
			1.06, 1, 1, 0.84);
}

/// <summary>
/// Opens a split pane over 400 ms. Fallback: the layer has no clip on an element, so the opened target fades in while
/// the closed target fades out (<c>ClosedLength</c>, <c>OpenedLength</c> and <c>OffsetFromCenter</c>, which size and
/// place the clip, are stored and not drawn), and the content target slides from
/// <see cref="ContentTranslationOffset"/> along <see cref="ContentTranslationDirection"/> (Left starts at minus X, Top
/// at minus Y) to its place.
/// </summary>
public sealed class SplitOpenThemeAnimation : Timeline
{
	public SplitOpenThemeAnimation()
	{
	}

	public static DependencyProperty ClosedLengthProperty { get; } = DependencyProperty.Register(
		nameof(ClosedLength), typeof(double), typeof(SplitOpenThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty ClosedTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(ClosedTargetName), typeof(string), typeof(SplitOpenThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ClosedTargetProperty { get; } = DependencyProperty.Register(
		nameof(ClosedTarget), typeof(DependencyObject), typeof(SplitOpenThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ContentTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(ContentTargetName), typeof(string), typeof(SplitOpenThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ContentTargetProperty { get; } = DependencyProperty.Register(
		nameof(ContentTarget), typeof(DependencyObject), typeof(SplitOpenThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ContentTranslationDirectionProperty { get; } = DependencyProperty.Register(
		nameof(ContentTranslationDirection), typeof(AnimationDirection), typeof(SplitOpenThemeAnimation),
		new PropertyMetadata(AnimationDirection.Left));

	public static DependencyProperty ContentTranslationOffsetProperty { get; } = DependencyProperty.Register(
		nameof(ContentTranslationOffset), typeof(double), typeof(SplitOpenThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty OffsetFromCenterProperty { get; } = DependencyProperty.Register(
		nameof(OffsetFromCenter), typeof(double), typeof(SplitOpenThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty OpenedLengthProperty { get; } = DependencyProperty.Register(
		nameof(OpenedLength), typeof(double), typeof(SplitOpenThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty OpenedTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(OpenedTargetName), typeof(string), typeof(SplitOpenThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty OpenedTargetProperty { get; } = DependencyProperty.Register(
		nameof(OpenedTarget), typeof(DependencyObject), typeof(SplitOpenThemeAnimation), new PropertyMetadata(null!));

	public double ClosedLength
	{
		get => (double)GetValue(ClosedLengthProperty);
		set => SetValue(ClosedLengthProperty, value);
	}

	public DependencyObject ClosedTarget
	{
		get => (DependencyObject)GetValue(ClosedTargetProperty);
		set => SetValue(ClosedTargetProperty, value);
	}

	public string ClosedTargetName
	{
		get => (string)GetValue(ClosedTargetNameProperty);
		set => SetValue(ClosedTargetNameProperty, value);
	}

	public DependencyObject ContentTarget
	{
		get => (DependencyObject)GetValue(ContentTargetProperty);
		set => SetValue(ContentTargetProperty, value);
	}

	public string ContentTargetName
	{
		get => (string)GetValue(ContentTargetNameProperty);
		set => SetValue(ContentTargetNameProperty, value);
	}

	public AnimationDirection ContentTranslationDirection
	{
		get => (AnimationDirection)GetValue(ContentTranslationDirectionProperty);
		set => SetValue(ContentTranslationDirectionProperty, value);
	}

	public double ContentTranslationOffset
	{
		get => (double)GetValue(ContentTranslationOffsetProperty);
		set => SetValue(ContentTranslationOffsetProperty, value);
	}

	public double OffsetFromCenter
	{
		get => (double)GetValue(OffsetFromCenterProperty);
		set => SetValue(OffsetFromCenterProperty, value);
	}

	public double OpenedLength
	{
		get => (double)GetValue(OpenedLengthProperty);
		set => SetValue(OpenedLengthProperty, value);
	}

	public DependencyObject OpenedTarget
	{
		get => (DependencyObject)GetValue(OpenedTargetProperty);
		set => SetValue(OpenedTargetProperty, value);
	}

	public string OpenedTargetName
	{
		get => (string)GetValue(OpenedTargetNameProperty);
		set => SetValue(OpenedTargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(400);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) => SplitEffects(
		this, find, ClosedTargetName, ClosedTarget, OpenedTargetName, OpenedTarget, ContentTargetName, ContentTarget,
		ContentTranslationDirection, ContentTranslationOffset, opening: true);

	internal static IEnumerable<ThemeEffect> SplitEffects(Timeline source, Func<string, DependencyObject?> find,
		string closedName, DependencyObject closed, string openedName, DependencyObject opened,
		string contentName, DependencyObject content, AnimationDirection direction, double offset, bool opening)
	{
		var curve = opening ? ThemeCurves.Decelerate : ThemeCurves.Accelerate;
		var closedEffect = ThemeSupport.Effect(source, ThemeSupport.Resolve(source, closedName, closed, find),
			t => ThemeSupport.Fade(opening ? 1 - curve.Solve(t) : curve.Solve(t)));
		var openedEffect = ThemeSupport.Effect(source, ThemeSupport.Resolve(source, openedName, opened, find),
			t => ThemeSupport.Fade(opening ? curve.Solve(t) : 1 - curve.Solve(t)));
		var start = ThemeSupport.Direction(direction, offset);
		var contentEffect = ThemeSupport.Effect(source, ThemeSupport.Resolve(source, contentName, content, find),
			t => ThemeSupport.Slide(start, opening ? curve.Solve(t) : 1 - curve.Solve(t)));
		if (closedEffect != null)
			yield return closedEffect;
		if (openedEffect != null)
			yield return openedEffect;
		if (contentEffect != null)
			yield return contentEffect;
	}
}

/// <summary>
/// Closes a split pane over 400 ms, the reverse of <see cref="SplitOpenThemeAnimation"/> with the same fallback: the
/// closed target fades in while the opened target fades out, and the content target slides to
/// <see cref="ContentTranslationOffset"/> along <see cref="ContentTranslationDirection"/>.
/// </summary>
public sealed class SplitCloseThemeAnimation : Timeline
{
	public SplitCloseThemeAnimation()
	{
	}

	public static DependencyProperty ClosedLengthProperty { get; } = DependencyProperty.Register(
		nameof(ClosedLength), typeof(double), typeof(SplitCloseThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty ClosedTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(ClosedTargetName), typeof(string), typeof(SplitCloseThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ClosedTargetProperty { get; } = DependencyProperty.Register(
		nameof(ClosedTarget), typeof(DependencyObject), typeof(SplitCloseThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ContentTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(ContentTargetName), typeof(string), typeof(SplitCloseThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ContentTargetProperty { get; } = DependencyProperty.Register(
		nameof(ContentTarget), typeof(DependencyObject), typeof(SplitCloseThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ContentTranslationDirectionProperty { get; } = DependencyProperty.Register(
		nameof(ContentTranslationDirection), typeof(AnimationDirection), typeof(SplitCloseThemeAnimation),
		new PropertyMetadata(AnimationDirection.Left));

	public static DependencyProperty ContentTranslationOffsetProperty { get; } = DependencyProperty.Register(
		nameof(ContentTranslationOffset), typeof(double), typeof(SplitCloseThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty OffsetFromCenterProperty { get; } = DependencyProperty.Register(
		nameof(OffsetFromCenter), typeof(double), typeof(SplitCloseThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty OpenedLengthProperty { get; } = DependencyProperty.Register(
		nameof(OpenedLength), typeof(double), typeof(SplitCloseThemeAnimation), new PropertyMetadata(0.0));

	public static DependencyProperty OpenedTargetNameProperty { get; } = DependencyProperty.Register(
		nameof(OpenedTargetName), typeof(string), typeof(SplitCloseThemeAnimation), new PropertyMetadata(null!));

	public static DependencyProperty OpenedTargetProperty { get; } = DependencyProperty.Register(
		nameof(OpenedTarget), typeof(DependencyObject), typeof(SplitCloseThemeAnimation), new PropertyMetadata(null!));

	public double ClosedLength
	{
		get => (double)GetValue(ClosedLengthProperty);
		set => SetValue(ClosedLengthProperty, value);
	}

	public DependencyObject ClosedTarget
	{
		get => (DependencyObject)GetValue(ClosedTargetProperty);
		set => SetValue(ClosedTargetProperty, value);
	}

	public string ClosedTargetName
	{
		get => (string)GetValue(ClosedTargetNameProperty);
		set => SetValue(ClosedTargetNameProperty, value);
	}

	public DependencyObject ContentTarget
	{
		get => (DependencyObject)GetValue(ContentTargetProperty);
		set => SetValue(ContentTargetProperty, value);
	}

	public string ContentTargetName
	{
		get => (string)GetValue(ContentTargetNameProperty);
		set => SetValue(ContentTargetNameProperty, value);
	}

	public AnimationDirection ContentTranslationDirection
	{
		get => (AnimationDirection)GetValue(ContentTranslationDirectionProperty);
		set => SetValue(ContentTranslationDirectionProperty, value);
	}

	public double ContentTranslationOffset
	{
		get => (double)GetValue(ContentTranslationOffsetProperty);
		set => SetValue(ContentTranslationOffsetProperty, value);
	}

	public double OffsetFromCenter
	{
		get => (double)GetValue(OffsetFromCenterProperty);
		set => SetValue(OffsetFromCenterProperty, value);
	}

	public double OpenedLength
	{
		get => (double)GetValue(OpenedLengthProperty);
		set => SetValue(OpenedLengthProperty, value);
	}

	public DependencyObject OpenedTarget
	{
		get => (DependencyObject)GetValue(OpenedTargetProperty);
		set => SetValue(OpenedTargetProperty, value);
	}

	public string OpenedTargetName
	{
		get => (string)GetValue(OpenedTargetNameProperty);
		set => SetValue(OpenedTargetNameProperty, value);
	}

	internal override bool IsThemeAnimation => true;

	internal override TimeSpan AutomaticDuration => ThemeCurves.Ms(400);

	internal override IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		SplitOpenThemeAnimation.SplitEffects(this, find, ClosedTargetName, ClosedTarget, OpenedTargetName,
			OpenedTarget, ContentTargetName, ContentTarget, ContentTranslationDirection, ContentTranslationOffset,
			opening: false);
}
