using System;
using System.Globalization;

namespace Microsoft.UI.Xaml.Media.Animation;

public enum FillBehavior
{
	HoldEnd = 0,
	Stop = 1,
}

public enum ClockState
{
	Active = 0,
	Filling = 1,
	Stopped = 2,
}

public enum EasingMode
{
	EaseOut = 0,
	EaseIn = 1,
	EaseInOut = 2,
}

public enum RepeatBehaviorType
{
	Count = 0,
	Duration = 1,
	Forever = 2,
}

/// <summary>A point in a keyframe animation, as an offset from its start.</summary>
public struct KeyTime
{
	TimeSpan _span;

	public static KeyTime FromTimeSpan(TimeSpan timeSpan)
	{
		if (timeSpan < TimeSpan.Zero)
			throw new ArgumentOutOfRangeException(nameof(timeSpan));
		return new KeyTime { _span = timeSpan };
	}

	public TimeSpan TimeSpan => _span;

	public bool Equals(KeyTime value) => _span == value._span;

	public override bool Equals(object? value) => value is KeyTime other && Equals(other);

	public override int GetHashCode() => _span.GetHashCode();

	public static bool Equals(KeyTime keyTime1, KeyTime keyTime2) => keyTime1.Equals(keyTime2);

	public static bool operator ==(KeyTime a, KeyTime b) => a.Equals(b);

	public static bool operator !=(KeyTime a, KeyTime b) => !a.Equals(b);

	public static implicit operator KeyTime(TimeSpan timeSpan) => FromTimeSpan(timeSpan);

	public override string ToString() => _span.ToString();
}

public struct RepeatBehavior : IFormattable
{
	double _count;
	TimeSpan _duration;
	RepeatBehaviorType _type;

	public RepeatBehavior(double count)
	{
		if (double.IsInfinity(count) || double.IsNaN(count) || count < 0)
			throw new ArgumentOutOfRangeException(nameof(count));
		_count = count;
		_duration = TimeSpan.Zero;
		_type = RepeatBehaviorType.Count;
	}

	public RepeatBehavior(TimeSpan duration)
	{
		if (duration < TimeSpan.Zero)
			throw new ArgumentOutOfRangeException(nameof(duration));
		_count = 0;
		_duration = duration;
		_type = RepeatBehaviorType.Duration;
	}

	public static RepeatBehavior Forever => new RepeatBehavior { _type = RepeatBehaviorType.Forever };

	public bool HasCount => _type == RepeatBehaviorType.Count;

	public bool HasDuration => _type == RepeatBehaviorType.Duration;

	public double Count
	{
		get => _count;
		set => _count = value;
	}

	public TimeSpan Duration
	{
		get => _duration;
		set => _duration = value;
	}

	public RepeatBehaviorType Type
	{
		get => _type;
		set => _type = value;
	}

	public bool Equals(RepeatBehavior repeatBehavior) =>
		_type == repeatBehavior._type && _count == repeatBehavior._count && _duration == repeatBehavior._duration;

	public override bool Equals(object? value) => value is RepeatBehavior other && Equals(other);

	public override int GetHashCode() => _type.GetHashCode() ^ _count.GetHashCode() ^ _duration.GetHashCode();

	public static bool Equals(RepeatBehavior repeatBehavior1, RepeatBehavior repeatBehavior2) =>
		repeatBehavior1.Equals(repeatBehavior2);

	public static bool operator ==(RepeatBehavior a, RepeatBehavior b) => a.Equals(b);

	public static bool operator !=(RepeatBehavior a, RepeatBehavior b) => !a.Equals(b);

	public override string ToString() => ToString(null, CultureInfo.CurrentCulture);

	public string ToString(IFormatProvider formatProvider) => ToString(null, formatProvider);

	string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString(format, formatProvider);

	string ToString(string? format, IFormatProvider? provider) => _type switch
	{
		RepeatBehaviorType.Forever => "Forever",
		RepeatBehaviorType.Duration => _duration.ToString(),
		_ => _count.ToString(provider) + "x",
	};
}
