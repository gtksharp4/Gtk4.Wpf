using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Microsoft.UI.Xaml;

/// <summary>A list that calls <c>changed</c> after every modification, for the vector properties of the controls.</summary>
sealed class NotifyingList<T> : IList<T>
{
	readonly List<T> _items = new List<T>();
	readonly Action _changed;

	public NotifyingList(Action changed)
	{
		_changed = changed;
	}

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public T this[int index]
	{
		get => _items[index];
		set
		{
			_items[index] = value;
			_changed();
		}
	}

	public void Add(T item)
	{
		_items.Add(item);
		_changed();
	}

	public void Insert(int index, T item)
	{
		_items.Insert(index, item);
		_changed();
	}

	public void RemoveAt(int index)
	{
		_items.RemoveAt(index);
		_changed();
	}

	public bool Remove(T item)
	{
		if (!_items.Remove(item))
			return false;
		_changed();
		return true;
	}

	public void Clear()
	{
		if (_items.Count == 0)
			return;
		_items.Clear();
		_changed();
	}

	public int IndexOf(T item) => _items.IndexOf(item);

	public bool Contains(T item) => _items.Contains(item);

	public void CopyTo(T[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	/// <summary>Replaces the content without notifying (the owner mutates its own stacks this way).</summary>
	internal void ReplaceSilently(IEnumerable<T> items)
	{
		var copy = items.ToList();
		_items.Clear();
		_items.AddRange(copy);
	}
}
