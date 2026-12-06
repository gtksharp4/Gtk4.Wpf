using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Realization of containers on demand: a virtualizing panel (<see cref="VirtualizingPanel"/>) realizes only the
/// containers of the items in view. <c>Containers</c> then holds one entry per item, null for an unrealized one.
/// A container leaving the view is cleared and, in <see cref="VirtualizationMode.Recycling"/>, kept to be prepared for
/// another item.
/// </summary>
public partial class ItemsControl
{
	readonly Stack<DependencyObject> _recycled = new Stack<DependencyObject>();
	readonly HashSet<DependencyObject> _unprepared = new HashSet<DependencyObject>();
	ItemContainerGenerator? _generator;

	/// <summary>The generator that maps items to the containers realized for them.</summary>
	public ItemContainerGenerator ItemContainerGenerator => _generator ??= new ItemContainerGenerator(this);

	/// <summary>The containers created and not yet cleared; the recycle pool is not counted.</summary>
	internal int RealizedCount
	{
		get
		{
			int count = 0;
			foreach (var container in _containers)
				if (container != null)
					count++;
			return count;
		}
	}

	internal bool IsRealized(int index) => index >= 0 && index < _containers.Count && _containers[index] != null;

	internal int RecycledCount => _recycled.Count;

	/// <summary>The item indexes that have a container, ascending.</summary>
	internal List<int> RealizedIndexes()
	{
		var list = new List<int>();
		for (int i = 0; i < _containers.Count; i++)
			if (_containers[i] != null)
				list.Add(i);
		return list;
	}

	bool InPanel(DependencyObject? container) =>
		container is UIElement element && _panelRoot != null && _panelRoot.Children.Contains(element);

	/// <summary>The item indexes whose container is in the panel (not merely generated), ascending.</summary>
	internal List<int> PanelIndexes()
	{
		var list = new List<int>();
		for (int i = 0; i < _containers.Count; i++)
			if (InPanel(_containers[i]))
				list.Add(i);
		return list;
	}

	/// <summary>Where in the panel's children the container of <paramref name="index"/> goes.</summary>
	int PanelOrdinal(int index)
	{
		int ordinal = 0;
		for (int i = 0; i < index; i++)
			if (InPanel(_containers[i]))
				ordinal++;
		return ordinal;
	}

	/// <summary>A container the control may supply for the item before it creates one; null for none.</summary>
	internal virtual DependencyObject? ChooseContainer(object item, int index, out bool prepared)
	{
		prepared = false;
		return null;
	}

	/// <summary>The container for <paramref name="index"/>: the one already realized, or a new or recycled one.</summary>
	internal DependencyObject? RealizeContainer(int index)
	{
		if (_virtualOwner == null || index < 0 || index >= _items.Count)
			return null;
		if (_containers[index] is { } existing)
			return existing;
		var container = TakeContainer(index, out bool fromPool);
		_containers[index] = container;
		_panelRoot!.Children.Insert(PanelOrdinal(index), (UIElement)container);
		if (fromPool)
		{
			PrepareContainerForItemOverride(container, _items[index]);
			ApplyContainerStyle(container);
		}
		OnContainerAdded(container, _items[index], index);
		return container;
	}

	DependencyObject TakeContainer(int index, out bool fromPool)
	{
		object item = _items[index];
		fromPool = false;
		if (!IsItemItsOwnContainerOverride(item) && _recycled.Count > 0)
		{
			fromPool = true;
			return _recycled.Pop();
		}
		return CreateContainer(item, index);
	}

	/// <summary>
	/// Clears the container of <paramref name="index"/> and takes it from the panel. The panel's
	/// CleanUpVirtualizedItem event may cancel it (returns false). A cleared container is kept for reuse when
	/// <paramref name="recycle"/> is set.
	/// </summary>
	internal bool VirtualizeContainer(int index, bool recycle, bool raiseCleanUp)
	{
		if (_virtualOwner == null || !IsRealized(index))
			return false;
		var container = _containers[index];
		object item = _containerItems[index];
		if (raiseCleanUp && _virtualOwner.RaiseCleanUp(item, (UIElement)container))
			return false;
		_panelRoot!.Children.Remove((UIElement)container);
		_unprepared.Remove(container);
		ClearContainerForItemOverride(container, item);
		if (container is SelectorItem selectorItem)
		{
			// The state belongs to the item, not to the container: a reused one must not select its next item.
			selectorItem.SetSelectedFromOwner(false);
			selectorItem.KeyFocused = false;
		}
		_containers[index] = null!;
		if (recycle && !ReferenceEquals(container, item))
			_recycled.Push(container);
		return true;
	}

	/// <summary>The container for the generator: created, but neither in the panel nor prepared yet.</summary>
	internal DependencyObject? GenerateContainer(int index, out bool isNew)
	{
		isNew = false;
		if (_virtualOwner == null || index < 0 || index >= _items.Count)
			return null;
		if (_containers[index] is { } existing)
			return existing;
		var container = TakeContainer(index, out bool fromPool);
		_containers[index] = container;
		isNew = true;
		if (fromPool)
			_unprepared.Add(container);
		return container;
	}

	/// <summary>Prepares a container the generator made for its item; false for one that is not waiting.</summary>
	internal bool PrepareGenerated(DependencyObject container)
	{
		int index = _containers.IndexOf(container);
		if (index < 0)
			return false;
		if (_unprepared.Remove(container))
		{
			PrepareContainerForItemOverride(container, _containerItems[index]);
			ApplyContainerStyle(container);
		}
		if (container is UIElement element && !_panelRoot!.Children.Contains(element))
			_panelRoot.Children.Insert(PanelOrdinal(index), element);
		OnContainerAdded(container, _containerItems[index], index);
		return true;
	}

	/// <summary>The item indexes the generator reports a change for, from the change that is being applied.</summary>
	(int Action, int Index, int Count, int UiBefore)? BeginGeneratorChange(IVectorChangedEventArgs e)
	{
		if (_generator == null)
			return null;
		int action = e.CollectionChange switch
		{
			CollectionChange.ItemInserted => (int)NotifyCollectionChangedAction.Add,
			CollectionChange.ItemRemoved => (int)NotifyCollectionChangedAction.Remove,
			CollectionChange.ItemChanged => (int)NotifyCollectionChangedAction.Replace,
			_ => (int)NotifyCollectionChangedAction.Reset,
		};
		int index = (int)e.Index;
		return (action, index, 1, e.CollectionChange == CollectionChange.Reset ? _containers.Count : IsRealized(index) ? 1 : 0);
	}

	void EndGeneratorChange((int Action, int Index, int Count, int UiBefore)? change)
	{
		if (change is not { } c || _generator == null)
			return;
		var position = _generator.GeneratorPositionFromIndex(c.Action == (int)NotifyCollectionChangedAction.Reset ? 0 : c.Index);
		_generator.RaiseItemsChanged(new ItemsChangedEventArgs(
			c.Action, position, default, c.Action == (int)NotifyCollectionChangedAction.Reset ? _items.Count : c.Count,
			c.UiBefore));
	}

	/// <summary>The VirtualizationMode the panel works in (attached to this control).</summary>
	internal VirtualizationMode VirtualizationModeInUse => VirtualizingStackPanel.GetVirtualizationMode(this);
}
