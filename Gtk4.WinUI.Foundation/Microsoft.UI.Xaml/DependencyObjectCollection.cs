using System;
using System.Collections;
using System.Collections.Generic;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml;

/// <summary>An observable list of <see cref="DependencyObject"/>s; raises VectorChanged on every change.</summary>
public class DependencyObjectCollection : DependencyObject, IObservableVector<DependencyObject>
{
	readonly List<DependencyObject> _items = new List<DependencyObject>();
	VectorChangedEventHandler<DependencyObject>? _changed;

	public DependencyObjectCollection()
	{
	}

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public DependencyObject this[int index]
	{
		get => _items[index];
		set
		{
			_items[index] = Check(value);
			Raise(CollectionChange.ItemChanged, index);
		}
	}

	public event VectorChangedEventHandler<DependencyObject> VectorChanged
	{
		add => _changed += value;
		remove => _changed -= value;
	}

	public void Add(DependencyObject item)
	{
		_items.Add(Check(item));
		Raise(CollectionChange.ItemInserted, _items.Count - 1);
	}

	public void Insert(int index, DependencyObject item)
	{
		_items.Insert(index, Check(item));
		Raise(CollectionChange.ItemInserted, index);
	}

	public void RemoveAt(int index)
	{
		_items.RemoveAt(index);
		Raise(CollectionChange.ItemRemoved, index);
	}

	public bool Remove(DependencyObject item)
	{
		int index = _items.IndexOf(item);
		if (index < 0) return false;
		RemoveAt(index);
		return true;
	}

	public void Clear()
	{
		_items.Clear();
		Raise(CollectionChange.Reset, 0);
	}

	public bool Contains(DependencyObject item) => _items.Contains(item);

	public int IndexOf(DependencyObject item) => _items.IndexOf(item);

	public void CopyTo(DependencyObject[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<DependencyObject> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	static DependencyObject Check(DependencyObject item) =>
		item ?? throw new ArgumentNullException(nameof(item));

	void Raise(CollectionChange change, int index) => _changed?.Invoke(this, new Change(change, (uint)index));

	sealed class Change : IVectorChangedEventArgs
	{
		public Change(CollectionChange change, uint index)
		{
			CollectionChange = change;
			Index = index;
		}

		public CollectionChange CollectionChange { get; }

		public uint Index { get; }
	}
}
