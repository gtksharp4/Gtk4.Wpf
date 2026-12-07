using System;

namespace Microsoft.UI.Xaml;

public enum DurationType
{
	Automatic = 0,
	TimeSpan = 1,
	Forever = 2,
}

/// <summary>A time span, or Automatic (the timeline decides), or Forever.</summary>
public struct Duration
{
	readonly DurationType _type;
	readonly TimeSpan _span;

	public Duration(TimeSpan timeSpan)
	{
		_type = DurationType.TimeSpan;
		_span = timeSpan;
	}

	Duration(DurationType type)
	{
		_type = type;
		_span = TimeSpan.Zero;
	}

	public static Duration Automatic => new Duration(DurationType.Automatic);

	public static Duration Forever => new Duration(DurationType.Forever);

	public bool HasTimeSpan => _type == DurationType.TimeSpan;

	public TimeSpan TimeSpan => _type == DurationType.TimeSpan
		? _span : throw new InvalidOperationException("The duration has no time span.");

	internal DurationType Kind => _type;

	public static int Compare(Duration t1, Duration t2)
	{
		if (t1._type == DurationType.Automatic)
			return t2._type == DurationType.Automatic ? 0 : -1;
		if (t2._type == DurationType.Automatic)
			return 1;
		if (t1._type == DurationType.Forever)
			return t2._type == DurationType.Forever ? 0 : 1;
		if (t2._type == DurationType.Forever)
			return -1;
		return t1._span.CompareTo(t2._span);
	}

	public Duration Add(Duration duration)
	{
		if (!HasTimeSpan || !duration.HasTimeSpan)
			throw new InvalidOperationException("Only durations with a time span can be added.");
		return new Duration(_span + duration._span);
	}

	public Duration Subtract(Duration duration)
	{
		if (!HasTimeSpan || !duration.HasTimeSpan)
			throw new InvalidOperationException("Only durations with a time span can be subtracted.");
		return new Duration(_span - duration._span);
	}

	public bool Equals(Duration duration) => _type == duration._type && _span == duration._span;

	public override bool Equals(object? value) => value is Duration other && Equals(other);

	public override int GetHashCode() => _type == DurationType.TimeSpan ? _span.GetHashCode() : (int)_type;

	public static bool Equals(Duration t1, Duration t2) => t1.Equals(t2);

	public static bool operator ==(Duration t1, Duration t2) => t1.Equals(t2);

	public static bool operator !=(Duration t1, Duration t2) => !t1.Equals(t2);

	public static implicit operator Duration(TimeSpan timeSpan) => new Duration(timeSpan);

	public override string ToString() => _type switch
	{
		DurationType.Automatic => "Automatic",
		DurationType.Forever => "Forever",
		_ => _span.ToString(),
	};
}
