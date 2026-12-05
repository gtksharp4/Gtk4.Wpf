using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Microsoft.UI.Xaml;

/// <summary>
/// A list of elements that holds each one weakly, so a receiver that is dropped elsewhere leaves the list on its
/// own. Count, enumeration and indexing see only the elements still alive.
/// </summary>
public class UIElementWeakCollection : IList<UIElement>
{
	readonly List<WeakReference<UIElement>> _items = new List<WeakReference<UIElement>>();

	public UIElementWeakCollection()
	{
	}

	List<UIElement> Alive()
	{
		_items.RemoveAll(w => !w.TryGetTarget(out _));
		var live = new List<UIElement>(_items.Count);
		foreach (var weak in _items)
			if (weak.TryGetTarget(out var element))
				live.Add(element);
		return live;
	}

	static UIElement Check(UIElement item) => item ?? throw new ArgumentNullException(nameof(item));

	public int Count => Alive().Count;

	public bool IsReadOnly => false;

	[IndexerName("ListItem")]
	public UIElement this[int index]
	{
		get => Alive()[index];
		set
		{
			var live = Alive();
			if (index < 0 || index >= live.Count)
				throw new ArgumentOutOfRangeException(nameof(index));
			_items[_items.FindIndex(w => w.TryGetTarget(out var e) && ReferenceEquals(e, live[index]))] =
				new WeakReference<UIElement>(Check(value));
		}
	}

	public void Add(UIElement item) => _items.Add(new WeakReference<UIElement>(Check(item)));

	public void Insert(int index, UIElement item)
	{
		var live = Alive();
		if (index < 0 || index > live.Count)
			throw new ArgumentOutOfRangeException(nameof(index));
		int at = index == live.Count ? _items.Count
			: _items.FindIndex(w => w.TryGetTarget(out var e) && ReferenceEquals(e, live[index]));
		_items.Insert(at, new WeakReference<UIElement>(Check(item)));
	}

	public void RemoveAt(int index)
	{
		var live = Alive();
		if (index < 0 || index >= live.Count)
			throw new ArgumentOutOfRangeException(nameof(index));
		_items.RemoveAt(_items.FindIndex(w => w.TryGetTarget(out var e) && ReferenceEquals(e, live[index])));
	}

	public bool Remove(UIElement item)
	{
		int index = IndexOf(item);
		if (index < 0)
			return false;
		RemoveAt(index);
		return true;
	}

	public void Clear() => _items.Clear();

	public int IndexOf(UIElement item) => Alive().IndexOf(item);

	public bool Contains(UIElement item) => IndexOf(item) >= 0;

	public void CopyTo(UIElement[] array, int arrayIndex) => Alive().CopyTo(array, arrayIndex);

	public IEnumerator<UIElement> GetEnumerator() => Alive().GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

