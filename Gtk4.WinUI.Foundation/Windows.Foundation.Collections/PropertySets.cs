using System;
using System.Collections;
using System.Collections.Generic;

namespace Windows.Foundation.Collections;

/// <summary>An observable string-keyed map that raises <c>MapChanged</c> for each change.</summary>
sealed class ObservableStringMap : IPropertySet
{
	readonly Dictionary<string, object> _items = new Dictionary<string, object>(StringComparer.Ordinal);

	public event MapChangedEventHandler<string, object>? MapChanged;

	public ICollection<string> Keys => _items.Keys;

	public ICollection<object> Values => _items.Values;

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public object this[string key]
	{
		get => _items[Check(key)];
		set
		{
			Check(key);
			Validator?.Invoke(value);
			bool existed = _items.ContainsKey(key);
			_items[key] = value;
			Raise(existed ? CollectionChange.ItemChanged : CollectionChange.ItemInserted, key);
		}
	}

	/// <summary>Rejects a value the real collection does not accept.</summary>
	internal Action<object>? Validator { get; set; }

	/// <summary>The set that wraps this map: the sender of <c>MapChanged</c>.</summary>
	internal IObservableMap<string, object>? Owner { get; set; }

	public void Add(string key, object value)
	{
		Check(key);
		Validator?.Invoke(value);
		_items.Add(key, value);
		Raise(CollectionChange.ItemInserted, key);
	}

	public void Add(KeyValuePair<string, object> item) => Add(item.Key, item.Value);

	public bool ContainsKey(string key) => _items.ContainsKey(Check(key));

	public bool Remove(string key)
	{
		if (!_items.Remove(Check(key)))
			return false;
		Raise(CollectionChange.ItemRemoved, key);
		return true;
	}

	public bool Remove(KeyValuePair<string, object> item) =>
		Contains(item) && Remove(item.Key);

	public bool TryGetValue(string key, out object value) => _items.TryGetValue(Check(key), out value!);

	public void Clear()
	{
		_items.Clear();
		Raise(CollectionChange.Reset, string.Empty);
	}

	public bool Contains(KeyValuePair<string, object> item) =>
		_items.TryGetValue(item.Key, out var value) && Equals(value, item.Value);

	public void CopyTo(KeyValuePair<string, object>[] array, int arrayIndex) =>
		((ICollection<KeyValuePair<string, object>>)_items).CopyTo(array, arrayIndex);

	public IEnumerator<KeyValuePair<string, object>> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	static string Check(string key) => key ?? throw new ArgumentNullException(nameof(key));

	void Raise(CollectionChange change, string key) => MapChanged?.Invoke(Owner ?? this, new Change(change, key));

	sealed class Change : IMapChangedEventArgs<string>
	{
		public Change(CollectionChange collectionChange, string key)
		{
			CollectionChange = collectionChange;
			Key = key;
		}

		public CollectionChange CollectionChange { get; }

		public string Key { get; }
	}
}


/// <summary>An observable map of string keys to any value.</summary>
public sealed class PropertySet : IPropertySet
{
	readonly ObservableStringMap _map = new ObservableStringMap();

	public PropertySet()
	{
		_map.Owner = this;

	}

	public event MapChangedEventHandler<string, object> MapChanged
	{
		add => _map.MapChanged += value;
		remove => _map.MapChanged -= value;
	}

	public ICollection<string> Keys => _map.Keys;

	public ICollection<object> Values => _map.Values;

	public int Count => _map.Count;

	public bool IsReadOnly => false;

	public object this[string key]
	{
		get => _map[key];
		set => _map[key] = value;
	}

	public void Add(string key, object value) => _map.Add(key, value);

	public void Add(KeyValuePair<string, object> item) => _map.Add(item);

	public bool ContainsKey(string key) => _map.ContainsKey(key);

	public bool Remove(string key) => _map.Remove(key);

	public bool Remove(KeyValuePair<string, object> item) => _map.Remove(item);

	public bool TryGetValue(string key, out object value) => _map.TryGetValue(key, out value);

	public void Clear() => _map.Clear();

	public bool Contains(KeyValuePair<string, object> item) => _map.Contains(item);

	public void CopyTo(KeyValuePair<string, object>[] array, int arrayIndex) => _map.CopyTo(array, arrayIndex);

	public IEnumerator<KeyValuePair<string, object>> GetEnumerator() => _map.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// An observable map whose values are WinRT value types: primitives, strings, <see cref="Guid"/>,
/// <see cref="DateTimeOffset"/>, <see cref="TimeSpan"/>, <see cref="Point"/>, <see cref="Size"/>, <see cref="Rect"/>,
/// arrays of those and nested property sets. Any other value is rejected with <see cref="ArgumentException"/>.
/// </summary>
public sealed class ValueSet : IPropertySet
{
	readonly ObservableStringMap _map = new ObservableStringMap();

	public ValueSet()
	{
		_map.Owner = this;
		_map.Validator = Validate;
	}

	public event MapChangedEventHandler<string, object> MapChanged
	{
		add => _map.MapChanged += value;
		remove => _map.MapChanged -= value;
	}

	public ICollection<string> Keys => _map.Keys;

	public ICollection<object> Values => _map.Values;

	public int Count => _map.Count;

	public bool IsReadOnly => false;

	public object this[string key]
	{
		get => _map[key];
		set => _map[key] = value;
	}

	public void Add(string key, object value) => _map.Add(key, value);

	public void Add(KeyValuePair<string, object> item) => _map.Add(item);

	public bool ContainsKey(string key) => _map.ContainsKey(key);

	public bool Remove(string key) => _map.Remove(key);

	public bool Remove(KeyValuePair<string, object> item) => _map.Remove(item);

	public bool TryGetValue(string key, out object value) => _map.TryGetValue(key, out value);

	public void Clear() => _map.Clear();

	public bool Contains(KeyValuePair<string, object> item) => _map.Contains(item);

	public void CopyTo(KeyValuePair<string, object>[] array, int arrayIndex) => _map.CopyTo(array, arrayIndex);

	public IEnumerator<KeyValuePair<string, object>> GetEnumerator() => _map.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	static void Validate(object value)
	{
		if (value == null || IsSupported(value.GetType()))
			return;
		throw new ArgumentException("The value type " + value.GetType() + " is not supported by a ValueSet.");
	}

	static bool IsSupported(Type type)
	{
		if (type.IsArray)
			return type.GetElementType() is Type element && element != typeof(object) && IsSupported(element);
		return type.IsPrimitive || type == typeof(string) || type == typeof(Guid) || type == typeof(DateTimeOffset)
			|| type == typeof(TimeSpan) || type == typeof(Point) || type == typeof(Size) || type == typeof(Rect)
			|| typeof(IPropertySet).IsAssignableFrom(type);
	}
}
