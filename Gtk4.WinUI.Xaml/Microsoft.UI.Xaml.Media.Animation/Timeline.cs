using System;
using System.Collections.Generic;
using System.Linq;
using GColor = global::Windows.UI.Color;
using GPoint = global::Windows.Foundation.Point;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>The timing of an animation: when it starts, how long it runs, how it repeats and what it leaves behind.</summary>
public class Timeline : DependencyObject
{
	EventHandler<object>? _completed;

	protected Timeline()
	{
	}

	public static DependencyProperty AutoReverseProperty { get; } = DependencyProperty.Register(
		nameof(AutoReverse), typeof(bool), typeof(Timeline), new PropertyMetadata(false));

	public static DependencyProperty BeginTimeProperty { get; } = DependencyProperty.Register(
		nameof(BeginTime), typeof(TimeSpan?), typeof(Timeline), new PropertyMetadata(null!));

	public static DependencyProperty DurationProperty { get; } = DependencyProperty.Register(
		nameof(Duration), typeof(Duration), typeof(Timeline), new PropertyMetadata(Duration.Automatic));

	public static DependencyProperty FillBehaviorProperty { get; } = DependencyProperty.Register(
		nameof(FillBehavior), typeof(FillBehavior), typeof(Timeline), new PropertyMetadata(FillBehavior.HoldEnd));

	public static DependencyProperty RepeatBehaviorProperty { get; } = DependencyProperty.Register(
		nameof(RepeatBehavior), typeof(RepeatBehavior), typeof(Timeline),
		new PropertyMetadata(new RepeatBehavior(1.0)));

	public static DependencyProperty SpeedRatioProperty { get; } = DependencyProperty.Register(
		nameof(SpeedRatio), typeof(double), typeof(Timeline), new PropertyMetadata(1.0));

	public static bool AllowDependentAnimations { get; set; }

	public bool AutoReverse
	{
		get => (bool)GetValue(AutoReverseProperty);
		set => SetValue(AutoReverseProperty, value);
	}

	/// <summary>A theme animation with a delay keeps its first frame while it waits (a staggered entrance stays hidden).</summary>
	internal bool HoldStartBeforeBegin { get; set; }

	public TimeSpan? BeginTime
	{
		get => (TimeSpan?)GetValue(BeginTimeProperty);
		set => SetValue(BeginTimeProperty, value!);
	}

	public Duration Duration
	{
		get => (Duration)GetValue(DurationProperty);
		set => SetValue(DurationProperty, value);
	}

	public FillBehavior FillBehavior
	{
		get => (FillBehavior)GetValue(FillBehaviorProperty);
		set => SetValue(FillBehaviorProperty, value);
	}

	public RepeatBehavior RepeatBehavior
	{
		get => (RepeatBehavior)GetValue(RepeatBehaviorProperty);
		set => SetValue(RepeatBehaviorProperty, value);
	}

	public double SpeedRatio
	{
		get => (double)GetValue(SpeedRatioProperty);
		set => SetValue(SpeedRatioProperty, value);
	}

	public event EventHandler<object> Completed
	{
		add => _completed += value;
		remove => _completed -= value;
	}

	internal void RaiseCompleted() => _completed?.Invoke(this, null!);

	/// <summary>The length of one iteration when <see cref="Duration"/> is Automatic.</summary>
	internal virtual TimeSpan AutomaticDuration => TimeSpan.FromSeconds(1);

	/// <summary>Whether this timeline writes a property value (a leaf animation).</summary>
	internal virtual bool IsLeaf => false;

	/// <summary>Whether this timeline is a theme animation: it moves and fades its targets through <see cref="ThemeEffect"/>s.</summary>
	internal virtual bool IsThemeAnimation => false;

	/// <summary>The effects of a theme animation on its targets (<paramref name="find"/> resolves a scope name).</summary>
	internal virtual IEnumerable<ThemeEffect> CreateEffects(Func<string, DependencyObject?> find) =>
		Enumerable.Empty<ThemeEffect>();

	/// <summary>The animated value at <paramref name="local"/> within one iteration; <paramref name="baseValue"/> is the value without animation.</summary>
	internal virtual object? Evaluate(TimeSpan local, TimeSpan duration, object? baseValue) => null;

	internal TimeSpan IterationDuration => Duration.HasTimeSpan ? Duration.TimeSpan : AutomaticDuration;

	/// <summary>How the timeline's own clock maps a parent time to a position inside one iteration.</summary>
	// FromSeconds truncates 0.1 s to 999999 ticks on some runtimes, which stops an animation just short of its end.
	static TimeSpan Ticks(double seconds) => TimeSpan.FromTicks((long)Math.Round(seconds * TimeSpan.TicksPerSecond));

	internal TimelinePosition Map(TimeSpan parentTime)
	{
		var begin = BeginTime ?? TimeSpan.Zero;
		double speed = SpeedRatio > 0 ? SpeedRatio : 1;
		double t = (parentTime - begin).TotalSeconds * speed;
		if (t < 0)
			return TimelinePosition.Before;
		double iteration = IterationDuration.TotalSeconds;
		bool reverse = AutoReverse;
		double play = iteration * (reverse ? 2 : 1);
		var repeat = RepeatBehavior;
		double total = repeat.Type switch
		{
			RepeatBehaviorType.Forever => double.PositiveInfinity,
			RepeatBehaviorType.Duration => repeat.Duration.TotalSeconds,
			_ => play * repeat.Count,
		};
		if (play <= 0)
			return TimelinePosition.Done(TimeSpan.Zero);
		if (t >= total)
		{
			double end = total % play;
			// total = play * count leaves a rounding remainder (0.1 * 3 % 0.1 is 2.8e-17): treat it as a whole number.
			if (end < 1e-9 * play || play - end < 1e-9 * play)
				end = 0;
			double final = reverse ? (end == 0 ? 0 : (end > iteration ? play - end : end))
				: (end == 0 ? iteration : end);
			return TimelinePosition.Done(Ticks(final));
		}
		double pos = t % play;
		double local = reverse && pos > iteration ? play - pos : pos;
		return TimelinePosition.Running(Ticks(local));
	}

	/// <summary>The end of the timeline in its parent's time, or null when it never ends.</summary>
	internal TimeSpan? EndTime()
	{
		var begin = BeginTime ?? TimeSpan.Zero;
		double speed = SpeedRatio > 0 ? SpeedRatio : 1;
		double iteration = IterationDuration.TotalSeconds;
		double play = iteration * (AutoReverse ? 2 : 1);
		var repeat = RepeatBehavior;
		double total = repeat.Type switch
		{
			RepeatBehaviorType.Forever => double.PositiveInfinity,
			RepeatBehaviorType.Duration => repeat.Duration.TotalSeconds,
			_ => play * repeat.Count,
		};
		return double.IsInfinity(total) ? (TimeSpan?)null : begin + TimeSpan.FromSeconds(total / speed);
	}

	internal static double Lerp(double from, double to, double progress) => from + (to - from) * progress;

	internal static GColor Lerp(GColor from, GColor to, double p) => GColor.FromArgb(
		(byte)Math.Round(Lerp(from.A, to.A, p)), (byte)Math.Round(Lerp(from.R, to.R, p)),
		(byte)Math.Round(Lerp(from.G, to.G, p)), (byte)Math.Round(Lerp(from.B, to.B, p)));

	internal static double Progress(TimeSpan local, TimeSpan duration, EasingFunctionBase? easing)
	{
		double p = duration <= TimeSpan.Zero ? 1 : Math.Max(0, Math.Min(1, local.TotalSeconds / duration.TotalSeconds));
		return easing?.Ease(p) ?? p;
	}
}

/// <summary>Where a timeline is at a given parent time.</summary>
struct TimelinePosition
{
	public bool IsBefore;
	public bool IsDone;
	public TimeSpan Local;

	public static TimelinePosition Before => new TimelinePosition { IsBefore = true };

	public static TimelinePosition Done(TimeSpan local) => new TimelinePosition { IsDone = true, Local = local };

	public static TimelinePosition Running(TimeSpan local) => new TimelinePosition { Local = local };
}

public sealed class DoubleAnimation : Timeline
{
	public DoubleAnimation()
	{
	}

	public static DependencyProperty ByProperty { get; } = DependencyProperty.Register(
		nameof(By), typeof(double?), typeof(DoubleAnimation), new PropertyMetadata(null!));

	public static DependencyProperty EasingFunctionProperty { get; } = DependencyProperty.Register(
		nameof(EasingFunction), typeof(EasingFunctionBase), typeof(DoubleAnimation), new PropertyMetadata(null!));

	public static DependencyProperty EnableDependentAnimationProperty { get; } = DependencyProperty.Register(
		nameof(EnableDependentAnimation), typeof(bool), typeof(DoubleAnimation), new PropertyMetadata(false));

	public static DependencyProperty FromProperty { get; } = DependencyProperty.Register(
		nameof(From), typeof(double?), typeof(DoubleAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ToProperty { get; } = DependencyProperty.Register(
		nameof(To), typeof(double?), typeof(DoubleAnimation), new PropertyMetadata(null!));

	public double? By
	{
		get => (double?)GetValue(ByProperty);
		set => SetValue(ByProperty, value!);
	}

	public EasingFunctionBase EasingFunction
	{
		get => (EasingFunctionBase)GetValue(EasingFunctionProperty);
		set => SetValue(EasingFunctionProperty, value);
	}

	public bool EnableDependentAnimation
	{
		get => (bool)GetValue(EnableDependentAnimationProperty);
		set => SetValue(EnableDependentAnimationProperty, value);
	}

	public double? From
	{
		get => (double?)GetValue(FromProperty);
		set => SetValue(FromProperty, value!);
	}

	public double? To
	{
		get => (double?)GetValue(ToProperty);
		set => SetValue(ToProperty, value!);
	}

	internal override bool IsLeaf => true;

	internal override object? Evaluate(TimeSpan local, TimeSpan duration, object? baseValue)
	{
		double baseline = baseValue is double d ? d : 0;
		double from = From ?? baseline;
		double to = To ?? (By.HasValue ? from + By.Value : baseline);
		return Lerp(from, to, Progress(local, duration, EasingFunction));
	}
}

public sealed class ColorAnimation : Timeline
{
	public ColorAnimation()
	{
	}

	public static DependencyProperty ByProperty { get; } = DependencyProperty.Register(
		nameof(By), typeof(GColor?), typeof(ColorAnimation), new PropertyMetadata(null!));

	public static DependencyProperty EasingFunctionProperty { get; } = DependencyProperty.Register(
		nameof(EasingFunction), typeof(EasingFunctionBase), typeof(ColorAnimation), new PropertyMetadata(null!));

	public static DependencyProperty EnableDependentAnimationProperty { get; } = DependencyProperty.Register(
		nameof(EnableDependentAnimation), typeof(bool), typeof(ColorAnimation), new PropertyMetadata(false));

	public static DependencyProperty FromProperty { get; } = DependencyProperty.Register(
		nameof(From), typeof(GColor?), typeof(ColorAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ToProperty { get; } = DependencyProperty.Register(
		nameof(To), typeof(GColor?), typeof(ColorAnimation), new PropertyMetadata(null!));

	public GColor? By
	{
		get => (GColor?)GetValue(ByProperty);
		set => SetValue(ByProperty, value!);
	}

	public EasingFunctionBase EasingFunction
	{
		get => (EasingFunctionBase)GetValue(EasingFunctionProperty);
		set => SetValue(EasingFunctionProperty, value);
	}

	public bool EnableDependentAnimation
	{
		get => (bool)GetValue(EnableDependentAnimationProperty);
		set => SetValue(EnableDependentAnimationProperty, value);
	}

	public GColor? From
	{
		get => (GColor?)GetValue(FromProperty);
		set => SetValue(FromProperty, value!);
	}

	public GColor? To
	{
		get => (GColor?)GetValue(ToProperty);
		set => SetValue(ToProperty, value!);
	}

	internal override bool IsLeaf => true;

	internal override object? Evaluate(TimeSpan local, TimeSpan duration, object? baseValue)
	{
		var baseline = baseValue is GColor c ? c : default;
		var from = From ?? baseline;
		var to = To ?? (By.HasValue ? GColor.FromArgb(
			(byte)Math.Min(255, from.A + By.Value.A), (byte)Math.Min(255, from.R + By.Value.R),
			(byte)Math.Min(255, from.G + By.Value.G), (byte)Math.Min(255, from.B + By.Value.B)) : baseline);
		return Lerp(from, to, Progress(local, duration, EasingFunction));
	}
}

public sealed class PointAnimation : Timeline
{
	public PointAnimation()
	{
	}

	public static DependencyProperty ByProperty { get; } = DependencyProperty.Register(
		nameof(By), typeof(GPoint?), typeof(PointAnimation), new PropertyMetadata(null!));

	public static DependencyProperty EasingFunctionProperty { get; } = DependencyProperty.Register(
		nameof(EasingFunction), typeof(EasingFunctionBase), typeof(PointAnimation), new PropertyMetadata(null!));

	public static DependencyProperty EnableDependentAnimationProperty { get; } = DependencyProperty.Register(
		nameof(EnableDependentAnimation), typeof(bool), typeof(PointAnimation), new PropertyMetadata(false));

	public static DependencyProperty FromProperty { get; } = DependencyProperty.Register(
		nameof(From), typeof(GPoint?), typeof(PointAnimation), new PropertyMetadata(null!));

	public static DependencyProperty ToProperty { get; } = DependencyProperty.Register(
		nameof(To), typeof(GPoint?), typeof(PointAnimation), new PropertyMetadata(null!));

	public GPoint? By
	{
		get => (GPoint?)GetValue(ByProperty);
		set => SetValue(ByProperty, value!);
	}

	public EasingFunctionBase EasingFunction
	{
		get => (EasingFunctionBase)GetValue(EasingFunctionProperty);
		set => SetValue(EasingFunctionProperty, value);
	}

	public bool EnableDependentAnimation
	{
		get => (bool)GetValue(EnableDependentAnimationProperty);
		set => SetValue(EnableDependentAnimationProperty, value);
	}

	public GPoint? From
	{
		get => (GPoint?)GetValue(FromProperty);
		set => SetValue(FromProperty, value!);
	}

	public GPoint? To
	{
		get => (GPoint?)GetValue(ToProperty);
		set => SetValue(ToProperty, value!);
	}

	internal override bool IsLeaf => true;

	internal override object? Evaluate(TimeSpan local, TimeSpan duration, object? baseValue)
	{
		var baseline = baseValue is GPoint p0 ? p0 : default;
		var from = From ?? baseline;
		var to = To ?? (By.HasValue ? new GPoint(from.X + By.Value.X, from.Y + By.Value.Y) : baseline);
		double p = Progress(local, duration, EasingFunction);
		return new GPoint(Lerp(from.X, to.X, p), Lerp(from.Y, to.Y, p));
	}
}

public class ObjectKeyFrame : DependencyObject
{
	protected ObjectKeyFrame()
	{
	}

	public static DependencyProperty KeyTimeProperty { get; } = DependencyProperty.Register(
		nameof(KeyTime), typeof(KeyTime), typeof(ObjectKeyFrame), new PropertyMetadata(default(KeyTime)));

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(object), typeof(ObjectKeyFrame), new PropertyMetadata(null!));

	public KeyTime KeyTime
	{
		get => (KeyTime)GetValue(KeyTimeProperty);
		set => SetValue(KeyTimeProperty, value);
	}

	public object Value
	{
		get => (object)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}
}

public sealed class DiscreteObjectKeyFrame : ObjectKeyFrame
{
	public DiscreteObjectKeyFrame()
	{
	}
}

[Markup.ContentProperty(Name = "KeyFrames")]
public sealed class ObjectAnimationUsingKeyFrames : Timeline
{
	public ObjectAnimationUsingKeyFrames()
	{
	}

	public static DependencyProperty EnableDependentAnimationProperty { get; } = DependencyProperty.Register(
		nameof(EnableDependentAnimation), typeof(bool), typeof(ObjectAnimationUsingKeyFrames),
		new PropertyMetadata(false));

	public bool EnableDependentAnimation
	{
		get => (bool)GetValue(EnableDependentAnimationProperty);
		set => SetValue(EnableDependentAnimationProperty, value);
	}

	public ObjectKeyFrameCollection KeyFrames { get; } = new ObjectKeyFrameCollection();

	internal override bool IsLeaf => true;

	internal override TimeSpan AutomaticDuration =>
		KeyFrames.Count == 0 ? TimeSpan.Zero : KeyFrames.Max(k => k.KeyTime.TimeSpan);

	internal override object? Evaluate(TimeSpan local, TimeSpan duration, object? baseValue)
	{
		object? current = baseValue;
		foreach (var frame in KeyFrames.OrderBy(k => k.KeyTime.TimeSpan))
		{
			if (frame.KeyTime.TimeSpan > local)
				break;
			current = frame.Value;
		}
		return current;
	}
}

public class DoubleKeyFrame : DependencyObject
{
	protected DoubleKeyFrame()
	{
	}

	public static DependencyProperty KeyTimeProperty { get; } = DependencyProperty.Register(
		nameof(KeyTime), typeof(KeyTime), typeof(DoubleKeyFrame), new PropertyMetadata(default(KeyTime)));

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(double), typeof(DoubleKeyFrame), new PropertyMetadata(0.0));

	public KeyTime KeyTime
	{
		get => (KeyTime)GetValue(KeyTimeProperty);
		set => SetValue(KeyTimeProperty, value);
	}

	public double Value
	{
		get => (double)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	/// <summary>The value at <paramref name="progress"/> (0 to 1) of the segment that ends in this frame.</summary>
	internal virtual double Interpolate(double from, double progress) => Timeline.Lerp(from, Value, progress);
}

public sealed class LinearDoubleKeyFrame : DoubleKeyFrame
{
	public LinearDoubleKeyFrame()
	{
	}
}

public sealed class DiscreteDoubleKeyFrame : DoubleKeyFrame
{
	public DiscreteDoubleKeyFrame()
	{
	}

	internal override double Interpolate(double from, double progress) => progress >= 1 ? Value : from;
}

public sealed class EasingDoubleKeyFrame : DoubleKeyFrame
{
	public EasingDoubleKeyFrame()
	{
	}

	public static DependencyProperty EasingFunctionProperty { get; } = DependencyProperty.Register(
		nameof(EasingFunction), typeof(EasingFunctionBase), typeof(EasingDoubleKeyFrame), new PropertyMetadata(null!));

	public EasingFunctionBase EasingFunction
	{
		get => (EasingFunctionBase)GetValue(EasingFunctionProperty);
		set => SetValue(EasingFunctionProperty, value);
	}

	internal override double Interpolate(double from, double progress) =>
		Timeline.Lerp(from, Value, EasingFunction?.Ease(progress) ?? progress);
}

public sealed class KeySpline : DependencyObject
{
	public KeySpline()
	{
	}

	public GPoint ControlPoint1 { get; set; } = new GPoint(0, 0);

	public GPoint ControlPoint2 { get; set; } = new GPoint(1, 1);

	/// <summary>The y of the Bezier curve (0,0 .. 1,1 with the two control points) at the given x.</summary>
	internal double Solve(double x)
	{
		double lo = 0, hi = 1, t = x;
		for (int i = 0; i < 40; i++)
		{
			double bx = Bezier(t, ControlPoint1.X, ControlPoint2.X);
			if (Math.Abs(bx - x) < 1e-6)
				break;
			if (bx < x) lo = t; else hi = t;
			t = (lo + hi) / 2;
		}
		return Bezier(t, ControlPoint1.Y, ControlPoint2.Y);
	}

	static double Bezier(double t, double c1, double c2)
	{
		double u = 1 - t;
		return 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t;
	}
}

public sealed class SplineDoubleKeyFrame : DoubleKeyFrame
{
	public SplineDoubleKeyFrame()
	{
		KeySpline = new KeySpline();
	}

	public static DependencyProperty KeySplineProperty { get; } = DependencyProperty.Register(
		nameof(KeySpline), typeof(KeySpline), typeof(SplineDoubleKeyFrame), new PropertyMetadata(null!));

	public KeySpline KeySpline
	{
		get => (KeySpline)GetValue(KeySplineProperty);
		set => SetValue(KeySplineProperty, value);
	}

	internal override double Interpolate(double from, double progress) =>
		Timeline.Lerp(from, Value, (KeySpline ?? new KeySpline()).Solve(progress));
}

[Markup.ContentProperty(Name = "KeyFrames")]
public sealed class DoubleAnimationUsingKeyFrames : Timeline
{
	public DoubleAnimationUsingKeyFrames()
	{
	}

	public static DependencyProperty EnableDependentAnimationProperty { get; } = DependencyProperty.Register(
		nameof(EnableDependentAnimation), typeof(bool), typeof(DoubleAnimationUsingKeyFrames),
		new PropertyMetadata(false));

	public bool EnableDependentAnimation
	{
		get => (bool)GetValue(EnableDependentAnimationProperty);
		set => SetValue(EnableDependentAnimationProperty, value);
	}

	public DoubleKeyFrameCollection KeyFrames { get; } = new DoubleKeyFrameCollection();

	internal override bool IsLeaf => true;

	internal override TimeSpan AutomaticDuration =>
		KeyFrames.Count == 0 ? TimeSpan.Zero : KeyFrames.Max(k => k.KeyTime.TimeSpan);

	internal override object? Evaluate(TimeSpan local, TimeSpan duration, object? baseValue)
	{
		double value = baseValue is double d ? d : 0;
		var previousTime = TimeSpan.Zero;
		foreach (var frame in KeyFrames.OrderBy(k => k.KeyTime.TimeSpan))
		{
			var end = frame.KeyTime.TimeSpan;
			if (local < end)
			{
				double span = (end - previousTime).TotalSeconds;
				double progress = span <= 0 ? 1 : (local - previousTime).TotalSeconds / span;
				return frame.Interpolate(value, Math.Max(0, Math.Min(1, progress)));
			}
			value = frame.Value;
			previousTime = end;
		}
		return value;
	}
}

public class ColorKeyFrame : DependencyObject
{
	protected ColorKeyFrame()
	{
	}

	public static DependencyProperty KeyTimeProperty { get; } = DependencyProperty.Register(
		nameof(KeyTime), typeof(KeyTime), typeof(ColorKeyFrame), new PropertyMetadata(default(KeyTime)));

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(GColor), typeof(ColorKeyFrame), new PropertyMetadata(default(GColor)));

	public KeyTime KeyTime
	{
		get => (KeyTime)GetValue(KeyTimeProperty);
		set => SetValue(KeyTimeProperty, value);
	}

	public GColor Value
	{
		get => (GColor)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	internal virtual GColor Interpolate(GColor from, double progress) => Timeline.Lerp(from, Value, progress);
}

public sealed class LinearColorKeyFrame : ColorKeyFrame
{
	public LinearColorKeyFrame()
	{
	}
}

public sealed class DiscreteColorKeyFrame : ColorKeyFrame
{
	public DiscreteColorKeyFrame()
	{
	}

	internal override GColor Interpolate(GColor from, double progress) => progress >= 1 ? Value : from;
}

[Markup.ContentProperty(Name = "KeyFrames")]
public sealed class ColorAnimationUsingKeyFrames : Timeline
{
	public ColorAnimationUsingKeyFrames()
	{
	}

	public static DependencyProperty EnableDependentAnimationProperty { get; } = DependencyProperty.Register(
		nameof(EnableDependentAnimation), typeof(bool), typeof(ColorAnimationUsingKeyFrames),
		new PropertyMetadata(false));

	public bool EnableDependentAnimation
	{
		get => (bool)GetValue(EnableDependentAnimationProperty);
		set => SetValue(EnableDependentAnimationProperty, value);
	}

	public ColorKeyFrameCollection KeyFrames { get; } = new ColorKeyFrameCollection();

	internal override bool IsLeaf => true;

	internal override TimeSpan AutomaticDuration =>
		KeyFrames.Count == 0 ? TimeSpan.Zero : KeyFrames.Max(k => k.KeyTime.TimeSpan);

	internal override object? Evaluate(TimeSpan local, TimeSpan duration, object? baseValue)
	{
		var value = baseValue is GColor c ? c : default;
		var previousTime = TimeSpan.Zero;
		foreach (var frame in KeyFrames.OrderBy(k => k.KeyTime.TimeSpan))
		{
			var end = frame.KeyTime.TimeSpan;
			if (local < end)
			{
				double span = (end - previousTime).TotalSeconds;
				double progress = span <= 0 ? 1 : (local - previousTime).TotalSeconds / span;
				return frame.Interpolate(value, Math.Max(0, Math.Min(1, progress)));
			}
			value = frame.Value;
			previousTime = end;
		}
		return value;
	}
}
