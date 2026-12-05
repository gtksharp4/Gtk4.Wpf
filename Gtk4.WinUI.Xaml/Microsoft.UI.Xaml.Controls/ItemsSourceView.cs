using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A read-only, index-based view of the items of an ItemsRepeater. A list is read in place; any other enumerable is
/// copied once. <see cref="CollectionChanged"/> forwards the changes of an <c>INotifyCollectionChanged</c> source and
/// of an <c>IObservableVector&lt;object&gt;</c>. A source that implements <see cref="IKeyIndexMapping"/> gives the view a
/// key mapping (<see cref="HasKeyIndexMapping"/>); for any other source it is false and the key methods throw
/// <see cref="NotSupportedException"/>.
/// </summary>
public class ItemsSourceView : INotifyCollectionChanged
{
	readonly IList _list;
	readonly IKeyIndexMapping? _mapping;
	NotifyCollectionChangedEventHandler? _sourceHandler;
	INotifyCollectionChanged? _notifying;
	IObservableVector<object>? _vector;

	public ItemsSourceView(object source)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		_list = source switch
		{
			IList list => list,
			IList<object> items => new ListAdapter(items),
			IEnumerable<object> items => new List<object>(items),
			IEnumerable items => ToList(items),
			_ => throw new ArgumentException("The source must be an enumerable collection.", nameof(source)),
		};
		_mapping = source as IKeyIndexMapping;
		if (source is INotifyCollectionChanged notifying)
		{
			_notifying = notifying;
			_sourceHandler = (s, e) => CollectionChanged?.Invoke(this, e);
			notifying.CollectionChanged += _sourceHandler;
		}
		else if (source is IObservableVector<object> vector)
		{
			_vector = vector;
			vector.VectorChanged += OnVectorChanged;
		}
	}

	/// <summary>Unsubscribes from the source; the repeater calls it on a view it created itself.</summary>
	internal void Detach()
	{
		if (_notifying != null && _sourceHandler != null)
			_notifying.CollectionChanged -= _sourceHandler;
		if (_vector != null)
			_vector.VectorChanged -= OnVectorChanged;
		_notifying = null;
		_vector = null;
	}

	public int Count => _list.Count;

	public bool HasKeyIndexMapping => _mapping != null;

	public event NotifyCollectionChangedEventHandler? CollectionChanged;

	public object GetAt(int index) => _list[index]!;

	public int IndexOf(object item) => _list.IndexOf(item);

	public string KeyFromIndex(int index) =>
		_mapping?.KeyFromIndex(index) ?? throw new NotSupportedException("There is no key mapping.");

	public int IndexFromKey(string key) =>
		_mapping?.IndexFromKey(key) ?? throw new NotSupportedException("There is no key mapping.");

	static List<object> ToList(IEnumerable items)
	{
		var list = new List<object>();
		foreach (object item in items)
			list.Add(item);
		return list;
	}

	void OnVectorChanged(IObservableVector<object> sender, IVectorChangedEventArgs e)
	{
		int index = (int)e.Index;
		NotifyCollectionChangedEventArgs args = e.CollectionChange switch
		{
			CollectionChange.ItemInserted =>
				new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, sender[index], index),
			CollectionChange.ItemRemoved => new NotifyCollectionChangedEventArgs(
				NotifyCollectionChangedAction.Remove, (object?)null, index),
			CollectionChange.ItemChanged => new NotifyCollectionChangedEventArgs(
				NotifyCollectionChangedAction.Replace, sender[index], (object?)null, index),
			_ => new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset),
		};
		CollectionChanged?.Invoke(this, args);
	}
}

/// <summary>A live non-generic view of a generic list (the observable vectors of the platform).</summary>
sealed class ListAdapter : IList
{
	readonly IList<object> _items;

	public ListAdapter(IList<object> items)
	{
		_items = items;
	}

	public int Count => _items.Count;

	public bool IsReadOnly => true;

	public bool IsFixedSize => false;

	public bool IsSynchronized => false;

	public object SyncRoot => this;

	public object? this[int index]
	{
		get => _items[index];
		set => throw new NotSupportedException();
	}

	public int IndexOf(object? value) => value == null ? -1 : _items.IndexOf(value);

	public bool Contains(object? value) => value != null && _items.Contains(value);

	public IEnumerator GetEnumerator() => _items.GetEnumerator();

	public void CopyTo(Array array, int index) => throw new NotSupportedException();

	public int Add(object? value) => throw new NotSupportedException();

	public void Clear() => throw new NotSupportedException();

	public void Insert(int index, object? value) => throw new NotSupportedException();

	public void Remove(object? value) => throw new NotSupportedException();

	public void RemoveAt(int index) => throw new NotSupportedException();
}
