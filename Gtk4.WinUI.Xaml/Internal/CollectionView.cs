using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Reflection;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Data;

/// <summary>
/// The view <see cref="CollectionViewSource"/> makes: the items of the source (flattened across the groups when
/// grouped) as an observable vector, the groups, and a current item. Every change of the source, of a group list or
/// of a group's items rebuilds the view and raises one Reset; the current item is kept when it is still there.
/// </summary>
sealed class CollectionView : ICollectionView
{
	readonly object _source;
	readonly bool _grouped;
	readonly string? _path;
	readonly List<object> _items = new List<object>();
	readonly List<INotifyCollectionChanged> _watched = new List<INotifyCollectionChanged>();
	readonly GroupVector? _groups;
	VectorChangedEventHandler<object>? _changed;
	EventHandler<object>? _currentChanged;
	CurrentChangingEventHandler? _currentChanging;
	int _position = -1;

	public CollectionView(object source, bool grouped, string? itemsPath)
	{
		_source = source;
		_grouped = grouped;
		_path = string.IsNullOrEmpty(itemsPath) ? null : itemsPath;
		if (grouped)
			_groups = new GroupVector();
		Rebuild(raise: false);
		_position = _items.Count > 0 ? 0 : -1;
	}

	public int Count => _items.Count;

	public bool IsReadOnly => true;

	public object this[int index]
	{
		get => _items[index];
		set => throw ReadOnly();
	}

	public IObservableVector<object> CollectionGroups => _groups!;

	public object CurrentItem => _position >= 0 && _position < _items.Count ? _items[_position] : null!;

	public int CurrentPosition => _position;

	public bool HasMoreItems => (_source as ISupportIncrementalLoading)?.HasMoreItems ?? false;

	public bool IsCurrentAfterLast => _position >= _items.Count;

	public bool IsCurrentBeforeFirst => _position < 0;

	public event VectorChangedEventHandler<object> VectorChanged
	{
		add => _changed += value;
		remove => _changed -= value;
	}

	public event EventHandler<object> CurrentChanged
	{
		add => _currentChanged += value;
		remove => _currentChanged -= value;
	}

	public event CurrentChangingEventHandler CurrentChanging
	{
		add => _currentChanging += value;
		remove => _currentChanging -= value;
	}

	public bool MoveCurrentTo(object item) => MoveTo(_items.IndexOf(item), false);

	public bool MoveCurrentToPosition(int index) => MoveTo(index, false);

	public bool MoveCurrentToFirst() => MoveTo(0, false);

	public bool MoveCurrentToLast() => MoveTo(_items.Count - 1, false);

	/// <summary>Moves to the next item; past the end the position is after the last item and false is returned.</summary>
	public bool MoveCurrentToNext() => MoveTo(Math.Min(_position + 1, _items.Count), true);

	/// <summary>Moves to the previous item; before the start the position is -1 and false is returned.</summary>
	public bool MoveCurrentToPrevious() => MoveTo(Math.Max(_position - 1, -1), true);

	public IAsyncOperation<LoadMoreItemsResult> LoadMoreItemsAsync(uint count)
	{
		if (_source is ISupportIncrementalLoading loading)
			return loading.LoadMoreItemsAsync(count);
		throw new InvalidOperationException("The source does not support incremental loading.");
	}

	public bool Contains(object item) => _items.Contains(item);

	public int IndexOf(object item) => _items.IndexOf(item);

	public void CopyTo(object[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

	public IEnumerator<object> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public void Add(object item) => throw ReadOnly();

	public void Insert(int index, object item) => throw ReadOnly();

	public void RemoveAt(int index) => throw ReadOnly();

	public bool Remove(object item) => throw ReadOnly();

	public void Clear() => throw ReadOnly();

	public void Dispose() => Unwatch();

	static NotSupportedException ReadOnly() =>
		new NotSupportedException("A collection view is read-only: change its source.");

	/// <summary>Moves the current position; a position outside the items is allowed only as before-first or after-last.</summary>
	bool MoveTo(int target, bool allowEdges)
	{
		if (target < -1 || target > _items.Count || (!allowEdges && (target < 0 || target >= _items.Count)))
			return false;
		if (target == _position)
			return target >= 0 && target < _items.Count;
		var args = new CurrentChangingEventArgs();
		_currentChanging?.Invoke(this, args);
		if (args.Cancel)
			return false;
		_position = target;
		_currentChanged?.Invoke(this, null!);
		return target >= 0 && target < _items.Count;
	}

	void Watch(object? collection)
	{
		if (collection is INotifyCollectionChanged notify)
		{
			notify.CollectionChanged += OnSourceChanged;
			_watched.Add(notify);
		}
	}

	void Unwatch()
	{
		foreach (var notify in _watched)
			notify.CollectionChanged -= OnSourceChanged;
		_watched.Clear();
	}

	void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild(raise: true);

	void Rebuild(bool raise)
	{
		object? current = CurrentItem;
		Unwatch();
		_items.Clear();
		Watch(_source);
		if (!_grouped)
		{
			if (_source is IEnumerable plain)
				foreach (var item in plain)
					if (item != null)
						_items.Add(item);
		}
		else
		{
			var groups = new List<object>();
			if (_source is IEnumerable groupList)
				foreach (var group in groupList)
				{
					if (group == null)
						continue;
					var members = MembersOf(group);
					Watch(members);
					var list = new List<object>();
					if (members is IEnumerable enumerable)
						foreach (var item in enumerable)
							if (item != null)
								list.Add(item);
					_items.AddRange(list);
					groups.Add(new CollectionViewGroup(group, list));
				}
			_groups!.Replace(groups);
		}
		if (!raise)
			return;
		int at = current == null ? -1 : _items.IndexOf(current);
		bool moved = at != _position;
		_position = at >= 0 ? at : _items.Count > 0 ? Math.Min(Math.Max(_position, 0), _items.Count - 1) : -1;
		_changed?.Invoke(this, new VectorChange(CollectionChange.Reset, 0));
		if (moved || at < 0)
			_currentChanged?.Invoke(this, null!);
	}

	object? MembersOf(object group)
	{
		if (_path == null)
			return group;
		object? value = group;
		foreach (var segment in _path.Split('.'))
		{
			if (value == null)
				return null;
			var property = value.GetType().GetProperty(segment, BindingFlags.Public | BindingFlags.Instance);
			value = property?.GetValue(value);
		}
		return value;
	}

	sealed class VectorChange : IVectorChangedEventArgs
	{
		public VectorChange(CollectionChange change, uint index)
		{
			CollectionChange = change;
			Index = index;
		}

		public CollectionChange CollectionChange { get; }

		public uint Index { get; }
	}

	sealed class CollectionViewGroup : ICollectionViewGroup
	{
		public CollectionViewGroup(object group, List<object> items)
		{
			Group = group;
			GroupItems = new GroupVector(items);
		}

		public object Group { get; }

		public IObservableVector<object> GroupItems { get; }
	}

	/// <summary>A read-only observable vector that is replaced wholesale.</summary>
	sealed class GroupVector : IObservableVector<object>
	{
		List<object> _list;
		VectorChangedEventHandler<object>? _changed;

		public GroupVector() : this(new List<object>())
		{
		}

		public GroupVector(List<object> list)
		{
			_list = list;
		}

		public int Count => _list.Count;

		public bool IsReadOnly => true;

		public object this[int index]
		{
			get => _list[index];
			set => throw ReadOnly();
		}

		public event VectorChangedEventHandler<object> VectorChanged
		{
			add => _changed += value;
			remove => _changed -= value;
		}

		public void Replace(List<object> list)
		{
			_list = list;
			_changed?.Invoke(this, new VectorChange(CollectionChange.Reset, 0));
		}

		public bool Contains(object item) => _list.Contains(item);

		public int IndexOf(object item) => _list.IndexOf(item);

		public void CopyTo(object[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

		public IEnumerator<object> GetEnumerator() => _list.GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		public void Add(object item) => throw ReadOnly();

		public void Insert(int index, object item) => throw ReadOnly();

		public void RemoveAt(int index) => throw ReadOnly();

		public bool Remove(object item) => throw ReadOnly();

		public void Clear() => throw ReadOnly();
	}
}
