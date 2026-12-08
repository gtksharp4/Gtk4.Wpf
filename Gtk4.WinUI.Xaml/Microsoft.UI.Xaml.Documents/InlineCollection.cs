using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Documents;

public sealed class InlineCollection : IList<Inline>
{
	readonly HookedList<Inline> _list;

	internal InlineCollection(Action<int, Inline> inserted, Action<int, Inline> removed)
	{
		_list = new HookedList<Inline>(inserted, removed);
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public Inline this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(Inline item) => _list.Add(item);

	public void Insert(int index, Inline item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(Inline item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(Inline item) => _list.IndexOf(item);

	public bool Contains(Inline item) => _list.Contains(item);

	public void CopyTo(Inline[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public IEnumerator<Inline> GetEnumerator() => _list.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
