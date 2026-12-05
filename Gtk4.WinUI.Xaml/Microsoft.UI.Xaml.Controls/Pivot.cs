using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>One page of a <see cref="Pivot"/>: the Header shows in the pivot's header strip, the Content below it.</summary>
public class PivotItem : ContentControl
{
	public PivotItem()
	{
		HorizontalContentAlignment = HorizontalAlignment.Stretch;
		VerticalContentAlignment = VerticalAlignment.Stretch;
	}

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(PivotItem), new PropertyMetadata(null!));

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	internal Pivot? Owner { get; set; }

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == HeaderProperty)
			Owner?.OnItemHeaderChanged(this);
	}
}

/// <summary>
/// A header strip over pages: the selected page's header is primary, the others secondary, and a tap on a header
/// selects its page (IsLocked: only the selected header shows and taps do nothing). Items are PivotItems, or data
/// shown in a PivotItem (the data is its Header, through HeaderTemplate, and its Content, through ItemTemplate).
/// SelectionChanged is raised first, then PivotItemUnloading/Unloaded of the old page and PivotItemLoading/Loaded of the
/// new one. Swiping, header carousel, slide animations and focus visuals are not implemented (their properties are
/// stored).
/// </summary>
public class Pivot : ItemsControl
{
	readonly Grid _root = new Grid();
	readonly ContentPresenter _title = new ContentPresenter { Visibility = Visibility.Collapsed, Margin = new Thickness(12, 0, 0, 0) };
	readonly Grid _headerRow = new Grid();
	readonly ContentPresenter _left = new ContentPresenter { Visibility = Visibility.Collapsed };
	readonly ContentPresenter _right = new ContentPresenter { Visibility = Visibility.Collapsed };
	readonly StackPanel _strip = new StackPanel { Orientation = Orientation.Horizontal };
	readonly List<PivotItem> _pages = new List<PivotItem>();
	readonly List<HeaderCell> _cells = new List<HeaderCell>();
	int _selectedIndex = -1;
	int _pendingIndex = -1;
	object? _pendingItem;
	bool _syncing;
	SelectionChangedEventHandler? _selectionChanged;
	TypedEventHandler<Pivot, PivotItemEventArgs>? _loaded;
	TypedEventHandler<Pivot, PivotItemEventArgs>? _loading;
	TypedEventHandler<Pivot, PivotItemEventArgs>? _unloaded;
	TypedEventHandler<Pivot, PivotItemEventArgs>? _unloading;

	public Pivot()
	{
		_headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_headerRow.ColumnDefinitions.Add(new ColumnDefinition());
		_headerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(_strip, 1);
		Grid.SetColumn(_right, 3);
		_headerRow.Children.Add(_left);
		_headerRow.Children.Add(_strip);
		_headerRow.Children.Add(_right);
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_root.RowDefinitions.Add(new RowDefinition());
		Grid.SetRow(_headerRow, 1);
		Grid.SetRow(Presenter, 2);
		_root.Children.Add(_title);
		_root.Children.Add(_headerRow);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		_root.Children.Add(Presenter);
	}

	public static DependencyProperty HeaderFocusVisualPlacementProperty { get; } = DependencyProperty.Register(
		nameof(HeaderFocusVisualPlacement), typeof(PivotHeaderFocusVisualPlacement), typeof(Pivot),
		new PropertyMetadata(PivotHeaderFocusVisualPlacement.ItemHeaders));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(Pivot), new PropertyMetadata(null!));

	public static DependencyProperty IsHeaderItemsCarouselEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsHeaderItemsCarouselEnabled), typeof(bool), typeof(Pivot), new PropertyMetadata(true));

	public static DependencyProperty IsLockedProperty { get; } = DependencyProperty.Register(
		nameof(IsLocked), typeof(bool), typeof(Pivot), new PropertyMetadata(false));

	public static DependencyProperty LeftHeaderProperty { get; } = DependencyProperty.Register(
		nameof(LeftHeader), typeof(object), typeof(Pivot), new PropertyMetadata(null!));

	public static DependencyProperty LeftHeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(LeftHeaderTemplate), typeof(DataTemplate), typeof(Pivot), new PropertyMetadata(null!));

	public static DependencyProperty RightHeaderProperty { get; } = DependencyProperty.Register(
		nameof(RightHeader), typeof(object), typeof(Pivot), new PropertyMetadata(null!));

	public static DependencyProperty RightHeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(RightHeaderTemplate), typeof(DataTemplate), typeof(Pivot), new PropertyMetadata(null!));

	public static DependencyProperty SelectedIndexProperty { get; } = DependencyProperty.Register(
		nameof(SelectedIndex), typeof(int), typeof(Pivot), new PropertyMetadata(-1, OnSelectedIndexChanged));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(object), typeof(Pivot), new PropertyMetadata(null!, OnSelectedItemChanged));

	public static DependencyProperty SlideInAnimationGroupProperty { get; } = DependencyProperty.RegisterAttached(
		"SlideInAnimationGroup", typeof(PivotSlideInAnimationGroup), typeof(Pivot),
		new PropertyMetadata(PivotSlideInAnimationGroup.Default));

	public static DependencyProperty TitleProperty { get; } = DependencyProperty.Register(
		nameof(Title), typeof(object), typeof(Pivot), new PropertyMetadata(null!));

	public static DependencyProperty TitleTemplateProperty { get; } = DependencyProperty.Register(
		nameof(TitleTemplate), typeof(DataTemplate), typeof(Pivot), new PropertyMetadata(null!));

	/// <summary>Stored only.</summary>
	public PivotHeaderFocusVisualPlacement HeaderFocusVisualPlacement
	{
		get => (PivotHeaderFocusVisualPlacement)GetValue(HeaderFocusVisualPlacementProperty);
		set => SetValue(HeaderFocusVisualPlacementProperty, value);
	}

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	/// <summary>Stored only.</summary>
	public bool IsHeaderItemsCarouselEnabled
	{
		get => (bool)GetValue(IsHeaderItemsCarouselEnabledProperty);
		set => SetValue(IsHeaderItemsCarouselEnabledProperty, value);
	}

	public bool IsLocked
	{
		get => (bool)GetValue(IsLockedProperty);
		set => SetValue(IsLockedProperty, value);
	}

	public object LeftHeader
	{
		get => GetValue(LeftHeaderProperty);
		set => SetValue(LeftHeaderProperty, value);
	}

	public DataTemplate LeftHeaderTemplate
	{
		get => (DataTemplate)GetValue(LeftHeaderTemplateProperty);
		set => SetValue(LeftHeaderTemplateProperty, value);
	}

	public object RightHeader
	{
		get => GetValue(RightHeaderProperty);
		set => SetValue(RightHeaderProperty, value);
	}

	public DataTemplate RightHeaderTemplate
	{
		get => (DataTemplate)GetValue(RightHeaderTemplateProperty);
		set => SetValue(RightHeaderTemplateProperty, value);
	}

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

	public object Title
	{
		get => GetValue(TitleProperty);
		set => SetValue(TitleProperty, value);
	}

	public DataTemplate TitleTemplate
	{
		get => (DataTemplate)GetValue(TitleTemplateProperty);
		set => SetValue(TitleTemplateProperty, value);
	}

	public event TypedEventHandler<Pivot, PivotItemEventArgs> PivotItemLoaded
	{
		add => _loaded += value;
		remove => _loaded -= value;
	}

	public event TypedEventHandler<Pivot, PivotItemEventArgs> PivotItemLoading
	{
		add => _loading += value;
		remove => _loading -= value;
	}

	public event TypedEventHandler<Pivot, PivotItemEventArgs> PivotItemUnloaded
	{
		add => _unloaded += value;
		remove => _unloaded -= value;
	}

	public event TypedEventHandler<Pivot, PivotItemEventArgs> PivotItemUnloading
	{
		add => _unloading += value;
		remove => _unloading -= value;
	}

	public event SelectionChangedEventHandler SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	public static PivotSlideInAnimationGroup GetSlideInAnimationGroup(FrameworkElement element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return (PivotSlideInAnimationGroup)element.GetValue(SlideInAnimationGroupProperty);
	}

	public static void SetSlideInAnimationGroup(FrameworkElement element, PivotSlideInAnimationGroup value)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(SlideInAnimationGroupProperty, value);
	}

	/// <summary>The header of page <paramref name="index"/> in the strip (what a tap selects).</summary>
	internal UIElement HeaderElement(int index) => _cells[index].Root;

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren =>
		new DependencyObject[] { _root };

	protected override bool IsItemItsOwnContainerOverride(object item) => item is PivotItem;

	protected override DependencyObject GetContainerForItemOverride() => new PivotItem();

	protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
	{
		if (element is PivotItem page && !ReferenceEquals(element, item))
		{
			page.Header = item;
			page.ContentTemplate = ItemTemplate;
			page.ContentTemplateSelector = ItemTemplateSelector;
			page.Content = item;
			return;
		}
		base.PrepareContainerForItemOverride(element, item);
	}

	protected override void OnItemsChanged(object e)
	{
		base.OnItemsChanged(e);
		Resync();
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == TitleProperty || dp == TitleTemplateProperty)
		{
			_title.ContentTemplate = TitleTemplate;
			_title.Content = Title;
			_title.Visibility = Title != null ? Visibility.Visible : Visibility.Collapsed;
		}
		else if (dp == LeftHeaderProperty || dp == LeftHeaderTemplateProperty)
		{
			_left.ContentTemplate = LeftHeaderTemplate;
			_left.Content = LeftHeader;
			_left.Visibility = LeftHeader != null ? Visibility.Visible : Visibility.Collapsed;
		}
		else if (dp == RightHeaderProperty || dp == RightHeaderTemplateProperty)
		{
			_right.ContentTemplate = RightHeaderTemplate;
			_right.Content = RightHeader;
			_right.Visibility = RightHeader != null ? Visibility.Visible : Visibility.Collapsed;
		}
		else if (dp == HeaderTemplateProperty)
			RefreshHeaders();
		else if (dp == IsLockedProperty)
			UpdateCells();
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme) => UpdateCells();

	// Pages ----------------------------------------------------------------------------------------------------

	void Resync()
	{
		foreach (var page in _pages)
			page.Owner = null;
		_pages.Clear();
		_cells.Clear();
		_strip.Children.Clear();
		for (int i = 0; i < Containers.Count; i++)
		{
			if (Containers[i] is not PivotItem page)
				continue;
			page.Owner = this;
			_pages.Add(page);
			var cell = new HeaderCell(this, page);
			_cells.Add(cell);
			_strip.Children.Add(cell.Root);
		}
		object? previous = _selectedIndex >= 0 ? _lastSelected : null;
		int target = previous != null ? _pages.IndexOf((PivotItem)previous) : -1;
		if (target < 0 && _pages.Count > 0)
		{
			if (_pendingItem != null && IndexOfItem(_pendingItem) >= 0)
				target = IndexOfItem(_pendingItem);
			else if (_pendingIndex >= 0 && _pendingIndex < _pages.Count)
				target = _pendingIndex;
			else if (_pendingIndex < 0 && _pendingItem == null)
				target = Math.Min(Math.Max(_selectedIndex, 0), _pages.Count - 1);
		}
		if (target >= 0)
		{
			_pendingIndex = -1;
			_pendingItem = null;
		}
		ApplySelection(target, previous as PivotItem);
	}

	PivotItem? _lastSelected;

	int IndexOfItem(object item)
	{
		for (int i = 0; i < _pages.Count; i++)
			if (ReferenceEquals(ItemOf(i), item) || ReferenceEquals(_pages[i], item))
				return i;
		return -1;
	}

	object ItemOf(int index) => ItemFromContainer(_pages[index]) ?? _pages[index];

	void RefreshHeaders()
	{
		foreach (var cell in _cells)
			cell.Refresh();
	}

	internal void OnItemHeaderChanged(PivotItem page)
	{
		int index = _pages.IndexOf(page);
		if (index >= 0)
			_cells[index].Refresh();
	}

	// Selection ------------------------------------------------------------------------------------------------

	static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (Pivot)d;
		if (owner._syncing)
			return;
		int index = (int)e.NewValue;
		if (index >= owner._pages.Count)
		{
			owner._pendingIndex = index;
			owner._pendingItem = null;
			return;
		}
		owner.Select(index);
	}

	static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (Pivot)d;
		if (owner._syncing)
			return;
		if (e.NewValue == null)
		{
			owner.Select(-1);
			return;
		}
		int index = owner.IndexOfItem(e.NewValue);
		if (index < 0)
		{
			owner._pendingItem = e.NewValue;
			owner._pendingIndex = -1;
			return;
		}
		owner.Select(index);
	}

	internal void Select(int index)
	{
		_pendingIndex = -1;
		_pendingItem = null;
		if (index == _selectedIndex)
		{
			Sync();
			return;
		}
		ApplySelection(index, _selectedIndex >= 0 && _selectedIndex < _pages.Count ? _pages[_selectedIndex] : _lastSelected);
	}

	void ApplySelection(int index, PivotItem? old)
	{
		_selectedIndex = index;
		var now = index >= 0 && index < _pages.Count ? _pages[index] : null;
		foreach (var page in _pages)
			page.Visibility = ReferenceEquals(page, now) ? Visibility.Visible : Visibility.Collapsed;
		_lastSelected = now;
		Sync();
		UpdateCells();
		if (ReferenceEquals(old, now))
			return;
		object? removed = old != null ? (ItemFromContainer(old) ?? old) : null;
		object? added = now != null ? (ItemFromContainer(now) ?? now) : null;
		_selectionChanged?.Invoke(this, new SelectionChangedEventArgs(
			removed != null ? new List<object> { removed } : new List<object>(),
			added != null ? new List<object> { added } : new List<object>()));
		if (old != null)
		{
			_unloading?.Invoke(this, new PivotItemEventArgs { Item = old });
			_unloaded?.Invoke(this, new PivotItemEventArgs { Item = old });
		}
		if (now != null)
		{
			_loading?.Invoke(this, new PivotItemEventArgs { Item = now });
			_loaded?.Invoke(this, new PivotItemEventArgs { Item = now });
		}
	}

	void Sync()
	{
		_syncing = true;
		try
		{
			SelectedIndex = _selectedIndex >= 0 ? _selectedIndex : _pendingIndex;
			SelectedItem = _selectedIndex >= 0 ? ItemOf(_selectedIndex) : _pendingItem!;
		}
		finally
		{
			_syncing = false;
		}
	}

	void UpdateCells()
	{
		for (int i = 0; i < _cells.Count; i++)
			_cells[i].Update(i == _selectedIndex);
	}

	/// <summary>One header of the strip.</summary>
	sealed class HeaderCell
	{
		readonly Pivot _owner;
		readonly PivotItem _page;
		readonly ContentPresenter _header = new ContentPresenter
		{
			FontSize = 24, VerticalAlignment = VerticalAlignment.Center,
		};

		public HeaderCell(Pivot owner, PivotItem page)
		{
			_owner = owner;
			_page = page;
			Root = new Border { Padding = new Thickness(12, 0, 12, 0), Background = FluentBrush.Transparent, Child = _header };
			Root.Tapped += (s, e) =>
			{
				if (_owner.IsLocked || !_owner.IsEnabled)
					return;
				int index = _owner._pages.IndexOf(_page);
				if (index >= 0)
					_owner.Select(index);
			};
			Refresh();
		}

		public Border Root { get; }

		public void Refresh()
		{
			_header.ContentTemplate = _owner.HeaderTemplate;
			_header.Content = _page.Header;
		}

		public void Update(bool selected)
		{
			_header.Foreground = FluentBrush.Get(_owner, selected ? "TextFillColorPrimaryBrush" : "TextFillColorSecondaryBrush");
			_header.FontWeight = new global::Windows.UI.Text.FontWeight(selected ? (ushort)600 : (ushort)400);
			Root.Visibility = _owner.IsLocked && !selected ? Visibility.Collapsed : Visibility.Visible;
		}
	}
}
