using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The sections of a <see cref="Hub"/>; each one belongs to a single hub.</summary>
public sealed class HubSectionCollection : IList<HubSection>
{
	readonly List<HubSection> _items = new List<HubSection>();
	readonly Action<int, HubSection> _inserted;
	readonly Action<int, HubSection> _removed;

	internal HubSectionCollection(Action<int, HubSection> inserted, Action<int, HubSection> removed)
	{
		_inserted = inserted;
		_removed = removed;
	}

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public HubSection this[int index]
	{
		get => _items[index];
		set
		{
			if (value == null) throw new ArgumentNullException(nameof(value));
			RemoveAt(index);
			Insert(index, value);
		}
	}

	public int IndexOf(HubSection item) => _items.IndexOf(item);

	public void Insert(int index, HubSection item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		if (item.Owner != null)
			throw new ArgumentException("The section is already in a hub.", nameof(item));
		_items.Insert(index, item);
		_inserted(index, item);
	}

	public void RemoveAt(int index)
	{
		var item = _items[index];
		_items.RemoveAt(index);
		_removed(index, item);
	}

	public void Add(HubSection item) => Insert(_items.Count, item);

	public void Clear()
	{
		for (int i = _items.Count - 1; i >= 0; i--)
			RemoveAt(i);
	}

	public bool Contains(HubSection item) => _items.Contains(item);

	public void CopyTo(HubSection[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public bool Remove(HubSection item)
	{
		int index = _items.IndexOf(item);
		if (index < 0)
			return false;
		RemoveAt(index);
		return true;
	}

	public IEnumerator<HubSection> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
