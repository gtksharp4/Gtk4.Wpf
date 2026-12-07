using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GPoint = global::Windows.Foundation.Point;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>A value of a <see cref="PointAnimationUsingKeyFrames"/> and the time it is reached.</summary>
public class PointKeyFrame : DependencyObject
{
	protected PointKeyFrame()
	{
	}

	public static DependencyProperty KeyTimeProperty { get; } = DependencyProperty.Register(
		nameof(KeyTime), typeof(KeyTime), typeof(PointKeyFrame), new PropertyMetadata(default(KeyTime)));

	public static DependencyProperty ValueProperty { get; } = DependencyProperty.Register(
		nameof(Value), typeof(GPoint), typeof(PointKeyFrame), new PropertyMetadata(default(GPoint)));

	public KeyTime KeyTime
	{
		get => (KeyTime)GetValue(KeyTimeProperty);
		set => SetValue(KeyTimeProperty, value);
	}

	public GPoint Value
	{
		get => (GPoint)GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}

	/// <summary>The value at <paramref name="progress"/> (0 to 1) of the segment that ends in this frame.</summary>
	internal virtual GPoint Interpolate(GPoint from, double progress) => Blend(from, Value, progress);

	internal static GPoint Blend(GPoint from, GPoint to, double progress) =>
		new GPoint(Timeline.Lerp(from.X, to.X, progress), Timeline.Lerp(from.Y, to.Y, progress));
}

public sealed class LinearPointKeyFrame : PointKeyFrame
{
	public LinearPointKeyFrame()
	{
	}
}

public sealed class DiscretePointKeyFrame : PointKeyFrame
{
	public DiscretePointKeyFrame()
	{
	}

	internal override GPoint Interpolate(GPoint from, double progress) => progress >= 1 ? Value : from;
}

public sealed class EasingPointKeyFrame : PointKeyFrame
{
	public EasingPointKeyFrame()
	{
	}

	public static DependencyProperty EasingFunctionProperty { get; } = DependencyProperty.Register(
		nameof(EasingFunction), typeof(EasingFunctionBase), typeof(EasingPointKeyFrame), new PropertyMetadata(null!));

	public EasingFunctionBase EasingFunction
	{
		get => (EasingFunctionBase)GetValue(EasingFunctionProperty);
		set => SetValue(EasingFunctionProperty, value);
	}

	internal override GPoint Interpolate(GPoint from, double progress) =>
		Blend(from, Value, EasingFunction?.Ease(progress) ?? progress);
}

public sealed class SplinePointKeyFrame : PointKeyFrame
{
	public SplinePointKeyFrame()
	{
		KeySpline = new KeySpline();
	}

	public static DependencyProperty KeySplineProperty { get; } = DependencyProperty.Register(
		nameof(KeySpline), typeof(KeySpline), typeof(SplinePointKeyFrame), new PropertyMetadata(null!));

	public KeySpline KeySpline
	{
		get => (KeySpline)GetValue(KeySplineProperty);
		set => SetValue(KeySplineProperty, value);
	}

	internal override GPoint Interpolate(GPoint from, double progress) =>
		Blend(from, Value, (KeySpline ?? new KeySpline()).Solve(progress));
}

public sealed class PointKeyFrameCollection : IList<PointKeyFrame>
{
	readonly List<PointKeyFrame> _items = new List<PointKeyFrame>();

	public PointKeyFrameCollection()
	{
	}

	static PointKeyFrame Check(PointKeyFrame item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public PointKeyFrame this[int index]
	{
		get => _items[index];
		set => _items[index] = Check(value);
	}

	public void Add(PointKeyFrame item) => _items.Add(Check(item));

	public void Insert(int index, PointKeyFrame item) => _items.Insert(index, Check(item));

	public void RemoveAt(int index) => _items.RemoveAt(index);

	public bool Remove(PointKeyFrame item) => _items.Remove(item);

	public void Clear() => _items.Clear();

	public int IndexOf(PointKeyFrame item) => _items.IndexOf(item);

	public bool Contains(PointKeyFrame item) => _items.Contains(item);

	public void CopyTo(PointKeyFrame[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<PointKeyFrame> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>Animates a Point property through key frames, like <see cref="ColorAnimationUsingKeyFrames"/>.</summary>
[Markup.ContentProperty(Name = "KeyFrames")]
public sealed class PointAnimationUsingKeyFrames : Timeline
{
	public PointAnimationUsingKeyFrames()
	{
	}

	public static DependencyProperty EnableDependentAnimationProperty { get; } = DependencyProperty.Register(
		nameof(EnableDependentAnimation), typeof(bool), typeof(PointAnimationUsingKeyFrames),
		new PropertyMetadata(false));

	public bool EnableDependentAnimation
	{
		get => (bool)GetValue(EnableDependentAnimationProperty);
		set => SetValue(EnableDependentAnimationProperty, value);
	}

	public PointKeyFrameCollection KeyFrames { get; } = new PointKeyFrameCollection();

	internal override bool IsLeaf => true;

	internal override TimeSpan AutomaticDuration =>
		KeyFrames.Count == 0 ? TimeSpan.Zero : KeyFrames.Max(k => k.KeyTime.TimeSpan);

	internal override object? Evaluate(TimeSpan local, TimeSpan duration, object? baseValue)
	{
		var value = baseValue is GPoint p ? p : default;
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
