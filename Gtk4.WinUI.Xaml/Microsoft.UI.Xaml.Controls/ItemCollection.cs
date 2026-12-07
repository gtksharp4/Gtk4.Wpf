using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The items of an items control. Either a list the app fills (<c>Items.Add</c>), or a live mirror of the
/// <c>ItemsSource</c>: an <see cref="INotifyCollectionChanged"/> source (or an observable vector, such as a collection
/// view) is followed change by change, any other enumerable is read once. While a source is set the collection is
/// read-only.
/// </summary>
public sealed partial class ItemCollection : IObservableVector<object>
{
	readonly List<object> _items = new List<object>();
	VectorChangedEventHandler<object>? _changed;
	object? _source;
	NotifyCollectionChangedEventHandler? _sourceHandler;
	VectorChangedEventHandler<object>? _vectorHandler;
	Data.CollectionViewSource? _viewSource;
	long _viewToken;

	internal ItemCollection()
	{
	}

	public int Count => _items.Count;

	public bool IsReadOnly => _source != null;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public object this[int index]
	{
		get => _items[index];
		set
		{
			CheckWritable();
			_items[index] = value;
			Raise(CollectionChange.ItemChanged, index);
		}
	}

	public event VectorChangedEventHandler<object> VectorChanged
	{
		add => _changed += value;
		remove => _changed -= value;
	}

	public void Add(object item) => Insert(_items.Count, item);

	public void Insert(int index, object item)
	{
		CheckWritable();
		if (item == null) throw new ArgumentNullException(nameof(item));
		_items.Insert(index, item);
		Raise(CollectionChange.ItemInserted, index);
	}

	public void RemoveAt(int index)
	{
		CheckWritable();
		_items.RemoveAt(index);
		Raise(CollectionChange.ItemRemoved, index);
	}

	public bool Remove(object item)
	{
		int index = _items.IndexOf(item);
		if (index < 0)
			return false;
		RemoveAt(index);
		return true;
	}

	public void Clear()
	{
		CheckWritable();
		_items.Clear();
		Raise(CollectionChange.Reset, 0);
	}

	public int IndexOf(object item) => _items.IndexOf(item);

	public bool Contains(object item) => _items.Contains(item);

	public void CopyTo(object[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<object> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	void CheckWritable()
	{
		if (_source != null)
			throw new InvalidOperationException("Items cannot be changed while ItemsSource is set.");
	}

	void Raise(CollectionChange change, int index) =>
		_changed?.Invoke(this, new Args(change, (uint)index));

	/// <summary>The collection the items mirror (the view of a CollectionViewSource), or null.</summary>
	internal object? SourceObject => _source;

	/// <summary>The grouped collection view the items mirror, or null.</summary>
	internal Data.ICollectionView? GroupedView => _source is Data.ICollectionView { CollectionGroups: not null } view ? view : null;

	/// <summary>Whether the app added items itself (so an ItemsSource must not be set).</summary>
	internal bool HasLocalItems => _source == null && _items.Count > 0;

	/// <summary>Follows <paramref name="source"/> (null returns to the app-filled list, emptied).</summary>
	internal void SetSource(object? source)
	{
		Detach();
		if (source is Data.CollectionViewSource viewSource)
		{
			_viewSource = viewSource;
			_viewToken = viewSource.RegisterPropertyChangedCallback(
				Data.CollectionViewSource.ViewProperty, (o, p) => SetSource(viewSource));
			source = viewSource.View;
		}
		_source = source;
		_items.Clear();
		if (source is IEnumerable enumerable)
		{
			foreach (object item in enumerable)
				_items.Add(item);
			Attach(source);
		}
		else
			_source = null;
		Raise(CollectionChange.Reset, 0);
	}

	void Attach(object source)
	{
		if (source is INotifyCollectionChanged notify)
		{
			_sourceHandler = OnSourceChanged;
			notify.CollectionChanged += _sourceHandler;
		}
		else if (source is IObservableVector<object> vector)
		{
			_vectorHandler = OnVectorChanged;
			vector.VectorChanged += _vectorHandler;
		}
		else if (source is global::Microsoft.UI.Xaml.Interop.IBindableObservableVector)
			AttachBindable(source);
	}

	void Detach()
	{
		if (_viewSource != null)
		{
			_viewSource.UnregisterPropertyChangedCallback(Data.CollectionViewSource.ViewProperty, _viewToken);
			_viewSource = null;
		}
		if (_source is INotifyCollectionChanged notify && _sourceHandler != null)
			notify.CollectionChanged -= _sourceHandler;
		else if (_source is IObservableVector<object> vector && _vectorHandler != null)
			vector.VectorChanged -= _vectorHandler;
		else
			DetachBindable();
		_sourceHandler = null;
		_vectorHandler = null;
	}

	void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		switch (e.Action)
		{
			case NotifyCollectionChangedAction.Add when e.NewItems != null:
				int at = e.NewStartingIndex < 0 ? _items.Count : e.NewStartingIndex;
				foreach (object item in e.NewItems)
				{
					_items.Insert(at, item);
					Raise(CollectionChange.ItemInserted, at++);
				}
				break;
			case NotifyCollectionChangedAction.Remove when e.OldItems != null:
				int from = e.OldStartingIndex < 0 ? _items.IndexOf(e.OldItems[0]!) : e.OldStartingIndex;
				if (from < 0)
				{
					Resync();
					break;
				}
				for (int i = 0; i < e.OldItems.Count; i++)
				{
					_items.RemoveAt(from);
					Raise(CollectionChange.ItemRemoved, from);
				}
				break;
			case NotifyCollectionChangedAction.Replace when e.NewItems != null && e.OldStartingIndex >= 0:
				for (int i = 0; i < e.NewItems.Count; i++)
				{
					_items[e.OldStartingIndex + i] = e.NewItems[i]!;
					Raise(CollectionChange.ItemChanged, e.OldStartingIndex + i);
				}
				break;
			case NotifyCollectionChangedAction.Move when e.OldItems != null && e.NewStartingIndex >= 0:
				for (int i = 0; i < e.OldItems.Count; i++)
				{
					object moved = _items[e.OldStartingIndex];
					_items.RemoveAt(e.OldStartingIndex);
					Raise(CollectionChange.ItemRemoved, e.OldStartingIndex);
					_items.Insert(e.NewStartingIndex + i, moved);
					Raise(CollectionChange.ItemInserted, e.NewStartingIndex + i);
				}
				break;
			default:
				Resync();
				break;
		}
	}

	void OnVectorChanged(IObservableVector<object> sender, IVectorChangedEventArgs e)
	{
		int index = (int)e.Index;
		switch (e.CollectionChange)
		{
			case CollectionChange.ItemInserted when index <= _items.Count:
				_items.Insert(index, sender[index]);
				Raise(CollectionChange.ItemInserted, index);
				break;
			case CollectionChange.ItemRemoved when index < _items.Count:
				_items.RemoveAt(index);
				Raise(CollectionChange.ItemRemoved, index);
				break;
			case CollectionChange.ItemChanged when index < _items.Count:
				_items[index] = sender[index];
				Raise(CollectionChange.ItemChanged, index);
				break;
			default:
				Resync();
				break;
		}
	}

	void Resync()
	{
		_items.Clear();
		if (_source is IEnumerable enumerable)
			foreach (object item in enumerable)
				_items.Add(item);
		Raise(CollectionChange.Reset, 0);
	}

	sealed class Args : IVectorChangedEventArgs
	{
		public Args(CollectionChange change, uint index)
		{
			CollectionChange = change;
			Index = index;
		}

		public CollectionChange CollectionChange { get; }

		public uint Index { get; }
	}
}
