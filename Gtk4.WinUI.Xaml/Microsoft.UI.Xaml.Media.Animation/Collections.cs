using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Media.Animation;

public sealed class TimelineCollection : IList<Timeline>
{
	readonly List<Timeline> _items = new List<Timeline>();

	public TimelineCollection()
	{
	}

	static Timeline Check(Timeline item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public Timeline this[int index]
	{
		get => _items[index];
		set => _items[index] = Check(value);
	}

	public void Add(Timeline item) => _items.Add(Check(item));

	public void Insert(int index, Timeline item) => _items.Insert(index, Check(item));

	public void RemoveAt(int index) => _items.RemoveAt(index);

	public bool Remove(Timeline item) => _items.Remove(item);

	public void Clear() => _items.Clear();

	public int IndexOf(Timeline item) => _items.IndexOf(item);

	public bool Contains(Timeline item) => _items.Contains(item);

	public void CopyTo(Timeline[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<Timeline> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class ObjectKeyFrameCollection : IList<ObjectKeyFrame>
{
	readonly List<ObjectKeyFrame> _items = new List<ObjectKeyFrame>();

	public ObjectKeyFrameCollection()
	{
	}

	static ObjectKeyFrame Check(ObjectKeyFrame item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public ObjectKeyFrame this[int index]
	{
		get => _items[index];
		set => _items[index] = Check(value);
	}

	public void Add(ObjectKeyFrame item) => _items.Add(Check(item));

	public void Insert(int index, ObjectKeyFrame item) => _items.Insert(index, Check(item));

	public void RemoveAt(int index) => _items.RemoveAt(index);

	public bool Remove(ObjectKeyFrame item) => _items.Remove(item);

	public void Clear() => _items.Clear();

	public int IndexOf(ObjectKeyFrame item) => _items.IndexOf(item);

	public bool Contains(ObjectKeyFrame item) => _items.Contains(item);

	public void CopyTo(ObjectKeyFrame[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<ObjectKeyFrame> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class DoubleKeyFrameCollection : IList<DoubleKeyFrame>
{
	readonly List<DoubleKeyFrame> _items = new List<DoubleKeyFrame>();

	public DoubleKeyFrameCollection()
	{
	}

	static DoubleKeyFrame Check(DoubleKeyFrame item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public DoubleKeyFrame this[int index]
	{
		get => _items[index];
		set => _items[index] = Check(value);
	}

	public void Add(DoubleKeyFrame item) => _items.Add(Check(item));

	public void Insert(int index, DoubleKeyFrame item) => _items.Insert(index, Check(item));

	public void RemoveAt(int index) => _items.RemoveAt(index);

	public bool Remove(DoubleKeyFrame item) => _items.Remove(item);

	public void Clear() => _items.Clear();

	public int IndexOf(DoubleKeyFrame item) => _items.IndexOf(item);

	public bool Contains(DoubleKeyFrame item) => _items.Contains(item);

	public void CopyTo(DoubleKeyFrame[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<DoubleKeyFrame> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class ColorKeyFrameCollection : IList<ColorKeyFrame>
{
	readonly List<ColorKeyFrame> _items = new List<ColorKeyFrame>();

	public ColorKeyFrameCollection()
	{
	}

	static ColorKeyFrame Check(ColorKeyFrame item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public ColorKeyFrame this[int index]
	{
		get => _items[index];
		set => _items[index] = Check(value);
	}

	public void Add(ColorKeyFrame item) => _items.Add(Check(item));

	public void Insert(int index, ColorKeyFrame item) => _items.Insert(index, Check(item));

	public void RemoveAt(int index) => _items.RemoveAt(index);

	public bool Remove(ColorKeyFrame item) => _items.Remove(item);

	public void Clear() => _items.Clear();

	public int IndexOf(ColorKeyFrame item) => _items.IndexOf(item);

	public bool Contains(ColorKeyFrame item) => _items.Contains(item);

	public void CopyTo(ColorKeyFrame[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<ColorKeyFrame> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

