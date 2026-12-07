using System;
using System.Collections;
using System.Collections.Generic;

namespace Windows.UI.Xaml.Media;

/// <summary>The playback state of a <c>MediaElement</c>.</summary>
public enum MediaElementState
{
	Closed = 0,
	Opening = 1,
	Buffering = 2,
	Playing = 3,
	Paused = 4,
	Stopped = 5,
}

/// <summary>A named point on the timeline of a <c>MediaElement</c>.</summary>
public sealed class TimelineMarker : DependencyObject
{
	public TimelineMarker()
	{
	}

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(TimelineMarker), new PropertyMetadata(string.Empty));

	public static DependencyProperty TimeProperty { get; } = DependencyProperty.Register(
		nameof(Time), typeof(TimeSpan), typeof(TimelineMarker), new PropertyMetadata(TimeSpan.Zero));

	public static DependencyProperty TypeProperty { get; } = DependencyProperty.Register(
		nameof(Type), typeof(string), typeof(TimelineMarker), new PropertyMetadata(string.Empty));

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	public TimeSpan Time
	{
		get => (TimeSpan)GetValue(TimeProperty);
		set => SetValue(TimeProperty, value);
	}

	public string Type
	{
		get => (string)GetValue(TypeProperty);
		set => SetValue(TypeProperty, value);
	}
}

public sealed class TimelineMarkerRoutedEventArgs : RoutedEventArgs
{
	public TimelineMarkerRoutedEventArgs()
	{
	}

	public TimelineMarker Marker { get; set; } = null!;
}

public delegate void TimelineMarkerRoutedEventHandler(object sender, TimelineMarkerRoutedEventArgs e);

/// <summary>The markers of a <c>MediaElement</c>; the element raises <c>MarkerReached</c> for each one it plays past.</summary>
public sealed class TimelineMarkerCollection : IList<TimelineMarker>
{
	readonly List<TimelineMarker> _items = new List<TimelineMarker>();

	public TimelineMarkerCollection()
	{
	}

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public TimelineMarker this[int index]
	{
		get => _items[index];
		set => _items[index] = value ?? throw new ArgumentNullException(nameof(value));
	}

	public int IndexOf(TimelineMarker item) => _items.IndexOf(item);

	public void Insert(int index, TimelineMarker item) =>
		_items.Insert(index, item ?? throw new ArgumentNullException(nameof(item)));

	public void RemoveAt(int index) => _items.RemoveAt(index);

	public void Add(TimelineMarker item) => _items.Add(item ?? throw new ArgumentNullException(nameof(item)));

	public void Clear() => _items.Clear();

	public bool Contains(TimelineMarker item) => _items.Contains(item);

	public void CopyTo(TimelineMarker[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public bool Remove(TimelineMarker item) => _items.Remove(item);

	public IEnumerator<TimelineMarker> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
