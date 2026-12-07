using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using ICollectionView = Microsoft.UI.Xaml.Data.ICollectionView;
using Microsoft.UI.Xaml.Data;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Grouping: with a grouped collection view as the items source (<c>CollectionViewSource.IsSourceGrouped</c>) and a
/// <see cref="GroupStyle"/> (or <see cref="GroupStyleSelector"/>), the panel holds one <see cref="GroupItem"/> per
/// group, each with a header container and a panel with the containers of the group's items. Every container of
/// a grouped control is realized (a virtualizing panel does not virtualize the groups), and any change of the items
/// rebuilds the groups.
/// </summary>
public partial class ItemsControl
{
	readonly GroupStyleVector _groupStyles;
	readonly List<GroupItem> _groupItems = new List<GroupItem>();
	readonly List<ListViewBaseHeaderItem?> _groupHeaders = new List<ListViewBaseHeaderItem?>();
	readonly List<(int Start, int Count)> _groupRanges = new List<(int Start, int Count)>();
	bool _grouped;

	public static DependencyProperty GroupStyleSelectorProperty { get; } = DependencyProperty.Register(
		nameof(GroupStyleSelector), typeof(GroupStyleSelector), typeof(ItemsControl),
		new PropertyMetadata(null!, OnGroupStyleSelectorChanged));

	/// <summary>The styles of the groups; the first one applies to every group unless a selector chooses.</summary>
	public IObservableVector<GroupStyle> GroupStyle => _groupStyles;

	public GroupStyleSelector GroupStyleSelector
	{
		get => (GroupStyleSelector)GetValue(GroupStyleSelectorProperty);
		set => SetValue(GroupStyleSelectorProperty, value);
	}

	/// <summary>True while the items source is a grouped collection view.</summary>
	public bool IsGrouping => _items.GroupedView != null;

	protected virtual void OnGroupStyleSelectorChanged(
		GroupStyleSelector oldGroupStyleSelector, GroupStyleSelector newGroupStyleSelector)
	{
	}

	/// <summary>The header container of the group holding <paramref name="itemContainer"/>, or null.</summary>
	public DependencyObject GroupHeaderContainerFromItemContainer(DependencyObject itemContainer)
	{
		int index = IndexFromContainer(itemContainer);
		if (index < 0)
			return null!;
		for (int g = 0; g < _groupRanges.Count; g++)
			if (index >= _groupRanges[g].Start && index < _groupRanges[g].Start + _groupRanges[g].Count)
				return _groupHeaders[g]!;
		return null!;
	}

	/// <summary>The group items of the panel, in group order (empty unless the control shows groups).</summary>
	internal IReadOnlyList<GroupItem> GroupItems => _groupItems;

	/// <summary>The header container of the <paramref name="groupIndex"/>th shown group.</summary>
	internal ListViewBaseHeaderItem? HeaderOfGroup(int groupIndex) =>
		groupIndex >= 0 && groupIndex < _groupHeaders.Count ? _groupHeaders[groupIndex] : null;

	static void OnGroupStyleSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (ItemsControl)d;
		owner.OnGroupStyleSelectorChanged((GroupStyleSelector)e.OldValue, (GroupStyleSelector)e.NewValue);
		owner.RebuildContainers();
	}

	/// <summary>The groups to show, or null when the items are shown flat.</summary>
	ICollectionView? CurrentGroups()
	{
		var view = _items.GroupedView;
		if (view == null || (_groupStyles.Count == 0 && GroupStyleSelector == null))
			return null;
		int total = 0;
		foreach (var group in view.CollectionGroups)
			total += (group as ICollectionViewGroup)?.GroupItems.Count ?? 0;
		return total == _items.Count ? view : null;
	}

	GroupStyle? StyleOf(object group)
	{
		var chosen = GroupStyleSelector?.SelectGroupStyle(group, 0);
		return chosen ?? (_groupStyles.Count > 0 ? _groupStyles[0] : null);
	}

	void ResetGroups()
	{
		_groupItems.Clear();
		_groupHeaders.Clear();
		_groupRanges.Clear();
		_grouped = false;
	}

	/// <summary>The header container for a group; a ListViewHeaderItem unless the control is a GridView.</summary>
	internal virtual ListViewBaseHeaderItem NewGroupHeader() => new ListViewHeaderItem();

	/// <summary>A header container the control may supply before it creates one; null for none.</summary>
	internal virtual ListViewBaseHeaderItem? ChooseGroupHeader(object group, int groupIndex) => null;

	void BuildGroups(ICollectionView view)
	{
		_grouped = true;
		int start = 0;
		int shown = 0;
		foreach (var entry in view.CollectionGroups)
		{
			var group = (ICollectionViewGroup)entry;
			int count = group.GroupItems.Count;
			var style = StyleOf(group.Group);
			if (style is { HidesIfEmpty: true } && count == 0)
				continue;
			var header = ChooseGroupHeader(group.Group, shown) ?? NewGroupHeader();
			header.Content = group.Group;
			if (style != null)
			{
				header.ContentTemplate = style.HeaderTemplate;
				header.ContentTemplateSelector = style.HeaderTemplateSelector;
				if (style.HeaderContainerStyle != null)
					header.Style = style.HeaderContainerStyle;
			}
			var inner = style?.Panel?.Instantiate(null) as Panel ?? CreateDefaultPanel();
			var groupItem = new GroupItem { Content = group.Group };
			groupItem.Setup(header, inner);
			ApplyGroupLayout(groupItem);
			if (style?.ContainerStyle != null)
				groupItem.Style = style.ContainerStyle;
			else if (style?.ContainerStyleSelector?.SelectStyle(group.Group, groupItem) is { } chosen)
				groupItem.Style = chosen;
			_panelRoot!.Children.Add(groupItem);
			for (int k = 0; k < count; k++)
			{
				int index = start + k;
				object item = _items[index];
				var container = CreateContainer(item, index);
				_containers.Add(container);
				_containerItems.Add(item);
				inner.Children.Add((UIElement)container);
				OnContainerAdded(container, item, index);
			}
			_groupItems.Add(groupItem);
			_groupHeaders.Add(header);
			_groupRanges.Add((start, count));
			start += count;
			shown++;
		}
	}

	sealed class GroupStyleVector : Collection<GroupStyle>, IObservableVector<GroupStyle>
	{
		readonly ItemsControl _owner;

		public GroupStyleVector(ItemsControl owner)
		{
			_owner = owner;
		}

		public event VectorChangedEventHandler<GroupStyle>? VectorChanged;

		protected override void InsertItem(int index, GroupStyle item)
		{
			if (item == null) throw new ArgumentNullException(nameof(item));
			base.InsertItem(index, item);
			item.PropertyChanged += OnStyleChanged;
			Changed(CollectionChange.ItemInserted, index);
		}

		protected override void RemoveItem(int index)
		{
			this[index].PropertyChanged -= OnStyleChanged;
			base.RemoveItem(index);
			Changed(CollectionChange.ItemRemoved, index);
		}

		protected override void SetItem(int index, GroupStyle item)
		{
			this[index].PropertyChanged -= OnStyleChanged;
			base.SetItem(index, item ?? throw new ArgumentNullException(nameof(item)));
			item.PropertyChanged += OnStyleChanged;
			Changed(CollectionChange.ItemChanged, index);
		}

		protected override void ClearItems()
		{
			foreach (var style in this)
				style.PropertyChanged -= OnStyleChanged;
			base.ClearItems();
			Changed(CollectionChange.Reset, 0);
		}

		void OnStyleChanged(object? sender, PropertyChangedEventArgs e) => _owner.RebuildContainers();

		void Changed(CollectionChange change, int index)
		{
			VectorChanged?.Invoke(this, new Change(change, (uint)index));
			_owner.RebuildContainers();
		}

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
}
