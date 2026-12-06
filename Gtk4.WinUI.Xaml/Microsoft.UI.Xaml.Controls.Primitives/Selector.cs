using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// An items control with a selection. The selection is a sorted set of item indexes, so duplicate items select
/// independently; it follows inserts and removals of the items. SelectedItem/SelectedIndex/SelectedValue show the
/// first selected item. A selection that names an item the control does not hold yet (set from XAML before the
/// items exist) is kept pending and applied when the items arrive.
/// </summary>
public class Selector : ItemsControl
{
	readonly List<int> _selected = new List<int>();
	bool _syncing;
	int _pendingIndex = -1;
	object? _pendingItem;
	SelectionChangedEventHandler? _selectionChanged;

	internal Selector()
	{
	}

	public static DependencyProperty SelectedIndexProperty { get; } = DependencyProperty.Register(
		nameof(SelectedIndex), typeof(int), typeof(Selector), new PropertyMetadata(-1, OnSelectedIndexChanged));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(object), typeof(Selector), new PropertyMetadata(null!, OnSelectedItemChanged));

	public static DependencyProperty SelectedValueProperty { get; } = DependencyProperty.Register(
		nameof(SelectedValue), typeof(object), typeof(Selector), new PropertyMetadata(null!, OnSelectedValueChanged));

	public static DependencyProperty SelectedValuePathProperty { get; } = DependencyProperty.Register(
		nameof(SelectedValuePath), typeof(string), typeof(Selector),
		new PropertyMetadata(string.Empty, OnSelectedValuePathChanged));

	public static DependencyProperty IsSynchronizedWithCurrentItemProperty { get; } = DependencyProperty.Register(
		nameof(IsSynchronizedWithCurrentItem), typeof(bool?), typeof(Selector), new PropertyMetadata(null!));

	public int SelectedIndex
	{
		get => (int)GetValue(SelectedIndexProperty);
		set => SetValue(SelectedIndexProperty, value);
	}

	public object SelectedItem
	{
		get => GetValue(SelectedItemProperty);
		set => SetValue(SelectedItemProperty, value);
	}

	public object SelectedValue
	{
		get => GetValue(SelectedValueProperty);
		set => SetValue(SelectedValueProperty, value);
	}

	/// <summary>The property of the selected item that <see cref="SelectedValue"/> returns.</summary>
	public string SelectedValuePath
	{
		get => (string)GetValue(SelectedValuePathProperty);
		set => SetValue(SelectedValuePathProperty, value);
	}

	/// <summary>Stored only: there is no current-item view synchronisation.</summary>
	public bool? IsSynchronizedWithCurrentItem
	{
		get => (bool?)GetValue(IsSynchronizedWithCurrentItemProperty);
		set => SetValue(IsSynchronizedWithCurrentItemProperty, value!);
	}

	public event SelectionChangedEventHandler SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	public static bool GetIsSelectionActive(DependencyObject element) => false;

	/// <summary>The selected indexes, ascending.</summary>
	internal IReadOnlyList<int> SelectedIndexes => _selected;

	/// <summary>Whether more than one item may be selected.</summary>
	internal virtual bool AllowsMultipleSelection => false;

	/// <summary>Whether the selection may change at all.</summary>
	internal virtual bool SelectionEnabled => true;

	/// <summary>Makes exactly <paramref name="indexes"/> the selection and raises one SelectionChanged.</summary>
	internal void SetSelection(IEnumerable<int> indexes)
	{
		var target = indexes.Where(i => i >= 0 && i < Items.Count).Distinct().OrderBy(i => i).ToList();
		if (!SelectionEnabled)
			target.Clear();
		if (!AllowsMultipleSelection && target.Count > 1)
			target = target.Take(1).ToList();
		var removed = _selected.Except(target).ToList();
		var added = target.Except(_selected).ToList();
		_pendingIndex = -1;
		_pendingItem = null;
		if (removed.Count == 0 && added.Count == 0)
		{
			SyncProperties();
			return;
		}
		_selected.Clear();
		_selected.AddRange(target);
		foreach (int i in removed.Concat(added))
			MarkContainer(i);
		var removedItems = removed.Select(ItemAtOrNull).ToList();
		var addedItems = added.Select(ItemAtOrNull).ToList();
		SyncProperties();
		OnSelectionApplied(removed, added);
		_selectionChanged?.Invoke(this, new SelectionChangedEventArgs(removedItems, addedItems));
	}

	/// <summary>Called after <see cref="SetSelection"/> changed the selection, with the indexes that left and joined.</summary>
	internal virtual void OnSelectionApplied(IReadOnlyList<int> removed, IReadOnlyList<int> added)
	{
	}

	object ItemAtOrNull(int index) => index >= 0 && index < Items.Count ? Items[index] : null!;

	void MarkContainer(int index)
	{
		if (ContainerFromIndex(index) is SelectorItem container)
			container.SetSelectedFromOwner(_selected.Contains(index));
	}

	void SyncProperties()
	{
		int first = _selected.Count > 0 ? _selected[0] : -1;
		object item = first >= 0 ? Items[first] : null!;
		_syncing = true;
		try
		{
			SelectedIndex = first;
			SelectedItem = item;
			SelectedValue = first >= 0 ? ValueOf(item) : null!;
		}
		finally
		{
			_syncing = false;
		}
	}

	object ValueOf(object item)
	{
		string path = SelectedValuePath;
		if (string.IsNullOrEmpty(path) || item == null)
			return item!;
		var property = item.GetType().GetProperty(path, BindingFlags.Public | BindingFlags.Instance);
		return property != null ? property.GetValue(item)! : item;
	}

	static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (Selector)d;
		if (owner._syncing)
			return;
		int index = (int)e.NewValue;
		if (index >= owner.Items.Count)
		{
			// An index past the end of a non-empty list selects nothing; an empty one waits for its items.
			if (owner.Items.Count == 0)
			{
				owner._pendingIndex = index;
				return;
			}
			owner.SetSelection(Array.Empty<int>());
			owner.SyncProperties();
			return;
		}
		owner.SetSelection(index < 0 ? Array.Empty<int>() : new[] { index });
		if (index >= 0 && !owner.SelectionEnabled)
			owner.SyncProperties();
	}

	static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (Selector)d;
		if (owner._syncing)
			return;
		object? item = e.NewValue;
		if (item == null)
		{
			owner.SetSelection(Array.Empty<int>());
			return;
		}
		int index = owner.Items.IndexOf(item);
		if (index < 0)
		{
			owner._pendingItem = item;
			owner.SetSelectionKeepPending(Array.Empty<int>());
			return;
		}
		owner.SetSelection(new[] { index });
		if (!owner.SelectionEnabled)
			owner.SyncProperties();
	}

	static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (Selector)d;
		if (owner._syncing)
			return;
		for (int i = 0; i < owner.Items.Count; i++)
		{
			if (Equals(owner.ValueOf(owner.Items[i]), e.NewValue))
			{
				owner.SetSelection(new[] { i });
				return;
			}
		}
		if (e.NewValue == null)
			owner.SetSelection(Array.Empty<int>());
	}
	static void OnSelectedValuePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((Selector)d).SyncProperties();

	void SetSelectionKeepPending(IEnumerable<int> indexes)
	{
		object? pending = _pendingItem;
		SetSelection(indexes);
		_pendingItem = pending;
	}

	internal override void OnContainerAdded(DependencyObject container, object item, int index)
	{
		if (container is not SelectorItem selectorItem)
			return;
		if (selectorItem.IsSelected && !_selected.Contains(index) && SelectionEnabled && !ReferenceEquals(item, null))
		{
			// An item declared selected (<ListViewItem IsSelected="True"/>) selects itself on arrival.
			if (!AllowsMultipleSelection)
				SetSelection(new[] { index });
			else
				SetSelection(_selected.Concat(new[] { index }));
			return;
		}
		selectorItem.SetSelectedFromOwner(_selected.Contains(index));
	}

	// Selected indexes lost by the change in progress; reported once the containers are in place.
	readonly List<int> _lostIndexes = new List<int>();
	readonly List<object> _lostItems = new List<object>();

	internal override void OnItemsSynchronizing(
		IVectorChangedEventArgs e, object? oldItem, IReadOnlyList<object>? oldItems)
	{
		int index = (int)e.Index;
		_lostIndexes.Clear();
		_lostItems.Clear();
		switch (e.CollectionChange)
		{
			case CollectionChange.ItemInserted:
				for (int i = 0; i < _selected.Count; i++)
					if (_selected[i] >= index)
						_selected[i]++;
				break;
			case CollectionChange.ItemRemoved:
			case CollectionChange.ItemChanged:
				if (_selected.Remove(index))
				{
					_lostIndexes.Add(index);
					_lostItems.Add(oldItem!);
				}
				if (e.CollectionChange == CollectionChange.ItemRemoved)
					for (int i = 0; i < _selected.Count; i++)
						if (_selected[i] > index)
							_selected[i]--;
				break;
			default:
				for (int i = 0; i < _selected.Count; i++)
				{
					_lostIndexes.Add(_selected[i]);
					if (oldItems != null && _selected[i] < oldItems.Count)
						_lostItems.Add(oldItems[_selected[i]]);
				}
				_selected.Clear();
				break;
		}
	}

	internal override void OnItemsSynchronized(IVectorChangedEventArgs e)
	{
		SyncProperties();
		if (_lostIndexes.Count > 0)
		{
			var lost = _lostItems.ToList();
			_lostIndexes.Clear();
			_lostItems.Clear();
			_selectionChanged?.Invoke(this, new SelectionChangedEventArgs(lost, new List<object>()));
		}
		ApplyPending();
	}

	void ApplyPending()
	{
		if (_pendingItem != null)
		{
			int at = Items.IndexOf(_pendingItem);
			if (at >= 0)
				SetSelection(new[] { at });
		}
		else if (_pendingIndex >= 0 && _pendingIndex < Items.Count)
			SetSelection(new[] { _pendingIndex });
	}
}
