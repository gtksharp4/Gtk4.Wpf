using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

public sealed class UIElementCollection : IList<UIElement>
{
	readonly HookedList<UIElement> _list;

	internal UIElementCollection(Action<int, UIElement> inserted, Action<int, UIElement> removed)
	{
		_list = new HookedList<UIElement>(inserted, removed);
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public UIElement this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(UIElement item) => _list.Add(item);

	public void Insert(int index, UIElement item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(UIElement item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(UIElement item) => _list.IndexOf(item);

	public bool Contains(UIElement item) => _list.Contains(item);

	public void CopyTo(UIElement[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public IEnumerator<UIElement> GetEnumerator() => _list.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	public void Move(uint oldIndex, uint newIndex) => _list.Move((int)oldIndex, (int)newIndex);
}

public sealed class RowDefinitionCollection : IList<RowDefinition>
{
	readonly HookedList<RowDefinition> _list;

	internal RowDefinitionCollection(Action<int, RowDefinition> inserted, Action<int, RowDefinition> removed)
	{
		_list = new HookedList<RowDefinition>(inserted, removed);
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public RowDefinition this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(RowDefinition item) => _list.Add(item);

	public void Insert(int index, RowDefinition item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(RowDefinition item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(RowDefinition item) => _list.IndexOf(item);

	public bool Contains(RowDefinition item) => _list.Contains(item);

	public void CopyTo(RowDefinition[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public IEnumerator<RowDefinition> GetEnumerator() => _list.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class ColumnDefinitionCollection : IList<ColumnDefinition>
{
	readonly HookedList<ColumnDefinition> _list;

	internal ColumnDefinitionCollection(Action<int, ColumnDefinition> inserted, Action<int, ColumnDefinition> removed)
	{
		_list = new HookedList<ColumnDefinition>(inserted, removed);
	}

	public int Count => _list.Count;

	public bool IsReadOnly => false;

	[global::System.Runtime.CompilerServices.IndexerName("ListItem")]
	public ColumnDefinition this[int index]
	{
		get => _list[index];
		set => _list[index] = value;
	}

	public void Add(ColumnDefinition item) => _list.Add(item);

	public void Insert(int index, ColumnDefinition item) => _list.Insert(index, item);

	public void RemoveAt(int index) => _list.RemoveAt(index);

	public bool Remove(ColumnDefinition item) => _list.Remove(item);

	public void Clear() => _list.Clear();

	public int IndexOf(ColumnDefinition item) => _list.IndexOf(item);

	public bool Contains(ColumnDefinition item) => _list.Contains(item);

	public void CopyTo(ColumnDefinition[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

	public IEnumerator<ColumnDefinition> GetEnumerator() => _list.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
