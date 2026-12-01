using System.ComponentModel;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Data;

namespace System.Windows.Controls;

/// <summary>Chooses the <see cref="GroupStyle"/> of a group at a nesting level.</summary>
public delegate GroupStyle? GroupStyleSelector(CollectionViewGroup group, int level);

public partial class ItemsControl
{
	ObservableCollection<GroupStyle>? _groupStyle;
	readonly List<UIElement> _groupHeaders = new List<UIElement>();

	/// <summary>The group header elements currently shown, in order.</summary>
	internal IReadOnlyList<UIElement> GroupHeaders => _groupHeaders;

	/// <summary>
	/// The styles of the group levels. When empty, a grouped <see cref="ItemsSource"/> shows its items flat, without
	/// headers; a style adds one header row ahead of the items of each group.
	/// </summary>
	public ObservableCollection<GroupStyle> GroupStyle
	{
		get
		{
			if (_groupStyle == null)
			{
				_groupStyle = new ObservableCollection<GroupStyle>();
				_groupStyle.CollectionChanged += OnGroupStyleChanged;
			}
			return _groupStyle;
		}
	}

	/// <summary>Gets or sets the callback that picks the <see cref="GroupStyle"/> of a group.</summary>
	public GroupStyleSelector? GroupStyleSelector { get; set; }

	/// <summary>Whether the items are grouped (the view has group descriptions).</summary>
	public bool IsGrouping => Items.Groups != null;

	readonly List<GroupStyle> _watchedStyles = new List<GroupStyle>();

	void OnGroupStyleChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		// A Reset (Clear) carries no old items, so resubscribe from the collection.
		foreach (var old in _watchedStyles) old.PropertyChanged -= OnGroupStylePropertyChanged;
		_watchedStyles.Clear();
		foreach (var style in _groupStyle!)
		{
			// The shared Default is not watched: it would keep every control that uses it alive.
			if (ReferenceEquals(style, System.Windows.Controls.GroupStyle.Default)) continue;
			_watchedStyles.Add(style);
			style.PropertyChanged += OnGroupStylePropertyChanged;
		}
		RebuildItems();
	}

	// A style that is already in use changed: the headers are built again.
	void OnGroupStylePropertyChanged(object? sender, PropertyChangedEventArgs e) => RebuildItems();

	GroupStyle? ResolveGroupStyle(CollectionViewGroup group)
	{
		var chosen = GroupStyleSelector?.Invoke(group, 0);
		if (chosen != null) return chosen;
		return _groupStyle != null && _groupStyle.Count > 0 ? _groupStyle[0] : null;
	}

	bool HasGroupStyle() => GroupStyleSelector != null || (_groupStyle != null && _groupStyle.Count > 0);

	// The first-item index of each group that shows a header, in order (an empty group shares its successor's index).
	List<(int Start, CollectionViewGroup Group, int GroupIndex)>? GroupHeaderStarts()
	{
		var groups = Items.Groups;
		if (groups == null || groups.Count == 0) return null;
		if (!HasGroupStyle()) return null;
		var starts = new List<(int, CollectionViewGroup, int)>();
		int index = 0;
		int groupIndex = 0;
		foreach (var g in groups)
		{
			if (g is not CollectionViewGroup group) continue;
			if (group.ItemCount > 0 || (ShowsEmptyGroupHeaders && ResolveGroupStyle(group)?.HidesIfEmpty == false))
				starts.Add((index, group, groupIndex));
			index += group.ItemCount;
			groupIndex++;
		}
		return starts;
	}

	/// <summary>Whether the header of a group without items can be shown (it needs a place of its own).</summary>
	internal virtual bool ShowsEmptyGroupHeaders => true;

	/// <summary>Whether a group item holds the items of its group (the host is a panel, not a native list).</summary>
	internal virtual bool GroupsContainItems => true;

	static bool NestsItems(GroupStyle style) =>
		style.ContainerStyle != null || style.ContainerStyleSelector != null || style.Panel != null;

	GroupItem CreateGroupItem(CollectionViewGroup group, GroupStyle style, int groupIndex)
	{
		var item = new GroupItem { LogicalParent = this, GroupPanel = style.Panel };
		item.DataContext = group;
		item.Content = group;
		item.ContentTemplateSelector = style.HeaderTemplateSelector;
		item.ContentStringFormat = style.HeaderStringFormat;
		// Without a template the header shows the group name.
		item.ContentTemplate = style.HeaderTemplate ?? (style.HeaderTemplateSelector != null ? null
			: new DataTemplate
			{
				ItemFactory = g => new TextBlock
				{
					Text = ContentResolution.ToText(((CollectionViewGroup)g!).Name, style.HeaderStringFormat, null),
				},
			});
		item.SetValue(_alternationIndexKey, ComputeAlternationIndex(groupIndex, style.AlternationCount));
		var containerStyle = style.ContainerStyleSelector?.SelectStyle(group, item) ?? style.ContainerStyle;
		containerStyle?.Apply(item);
		return item;
	}

	GroupItem? _currentGroupItem;
	readonly Dictionary<UIElement, GroupItem> _groupedRows = new Dictionary<UIElement, GroupItem>();

	void PlaceGroupHeader(List<(int Start, CollectionViewGroup Group, int GroupIndex)>? starts, int index)
	{
		if (starts == null) return;
		foreach (var (start, group, groupIndex) in starts)
		{
			if (start != index) continue;
			var style = ResolveGroupStyle(group);
			if (style == null) continue;
			var header = CreateGroupItem(group, style, groupIndex);
			_groupHeaders.Add(header);
			AddGroupHeader(header);
			_currentGroupItem = GroupsContainItems && NestsItems(style) ? header : null;
		}
	}

	// A row of a nested group goes into its group item; returns false for a row that stays in the host.
	bool TryAddGroupedItem(UIElement? container)
	{
		if (_currentGroupItem == null || container == null) return false;
		_groupedRows[container] = _currentGroupItem;
		_currentGroupItem.AddGroupedItem(container);
		return true;
	}

	bool TryRemoveGroupedItem(UIElement? container)
	{
		if (container == null || !_groupedRows.TryGetValue(container, out var item)) return false;
		_groupedRows.Remove(container);
		item.RemoveGroupedItem(container);
		return true;
	}

	/// <summary>Adds a group header ahead of the next item container. The default host stacks it with the items.</summary>
	internal virtual void AddGroupHeader(UIElement header)
	{
		if (_defaultBox == null) return;
		if (_itemsPanelHost != null) _itemsPanelHost.Children.Add(header);
		else _defaultBox.Add(header.Widget);
	}

	/// <summary>Removes every group header added by <see cref="AddGroupHeader"/>.</summary>
	internal virtual void RemoveGroupHeaders()
	{
		foreach (var header in _groupHeaders)
		{
			header.LogicalParent = null;
			if (_defaultBox != null)
			{
				if (_itemsPanelHost != null) _itemsPanelHost.Children.Remove(header);
				else _defaultBox.Remove(header.Widget);
			}
			if (header is GroupItem groupItem) groupItem.ReleaseGroup();
		}
		_groupHeaders.Clear();
		_groupedRows.Clear();
		_currentGroupItem = null;
	}

	void PlaceRowsInDefaultHost()
	{
		var starts = GroupHeaderStarts();
		for (int i = 0; i < _rows.Count; i++)
		{
			PlaceGroupHeader(starts, i);
			AddDefaultHostItem(_rows[i].Widget);
		}
		PlaceGroupHeader(starts, _rows.Count);
	}
}
