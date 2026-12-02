using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>A list that tells its owner about every change, so the owner can mirror it on its WPF peer.</summary>
sealed class HookedList<T> : IEnumerable<T>
{
	readonly List<T> _items = new List<T>();
	readonly Action<int, T> _inserted;
	readonly Action<int, T> _removed;

	public HookedList(Action<int, T> inserted, Action<int, T> removed)
	{
		_inserted = inserted;
		_removed = removed;
	}

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public T this[int index]
	{
		get => _items[index];
		set
		{
			if (value == null) throw new ArgumentNullException(nameof(value));
			var old = _items[index];
			_removed(index, old);
			_items[index] = value;
			_inserted(index, value);
		}
	}

	public void Add(T item) => Insert(_items.Count, item);

	public void Insert(int index, T item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		if (index < 0 || index > _items.Count) throw new ArgumentOutOfRangeException(nameof(index));
		_items.Insert(index, item);
		_inserted(index, item);
	}

	public void RemoveAt(int index)
	{
		var old = _items[index];
		_items.RemoveAt(index);
		_removed(index, old);
	}

	public bool Remove(T item)
	{
		int index = _items.IndexOf(item);
		if (index < 0) return false;
		RemoveAt(index);
		return true;
	}

	public void Clear()
	{
		for (int i = _items.Count - 1; i >= 0; i--)
			RemoveAt(i);
	}

	public int IndexOf(T item) => _items.IndexOf(item);

	public bool Contains(T item) => _items.Contains(item);

	public void CopyTo(T[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public void Move(int oldIndex, int newIndex)
	{
		var item = _items[oldIndex];
		RemoveAt(oldIndex);
		Insert(newIndex, item);
	}

	public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
