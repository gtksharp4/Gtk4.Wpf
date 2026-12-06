using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A strip of tabs above a content area. Items come from <see cref="TabItems"/> or <see cref="TabItemsSource"/>; a
/// TabViewItem is its own container, other data is shown through TabItemTemplate (a template whose root is a
/// TabViewItem supplies the container, with the data as its DataContext) or in a plain TabViewItem. The strip shows the
/// header, icon and close button of each tab; Ctrl+Tab, Ctrl+Shift+Tab and Ctrl+F4 work. Tab scrolling, drag, reorder
/// and tear-out, the add-tab button overflow and TabViewTemplateSettings are not implemented (CanReorderTabs,
/// CanDragTabs, AllowDropTabs and CanTearOutTabs are stored).
/// </summary>
[Markup.ContentProperty(Name = "TabItems")]
public partial class TabView : Control
{
	readonly ItemCollection _items = new ItemCollection();
	readonly List<TabViewItem> _containers = new List<TabViewItem>();
	readonly List<object> _data = new List<object>();
	readonly List<TabCell> _cells = new List<TabCell>();
	readonly Grid _root = new Grid();
	readonly Border _stripBar = new Border { Padding = new Thickness(8, 4, 8, 0) };
	readonly Grid _stripGrid = new Grid();
	readonly ContentPresenter _stripHeader = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center };
	readonly StackPanel _tabs = new StackPanel { Orientation = Orientation.Horizontal };
	readonly Border _addButton = new Border
	{
		Width = 32, Height = 32, CornerRadius = new CornerRadius(4), Margin = new Thickness(4, 0, 0, 4),
		VerticalAlignment = VerticalAlignment.Center,
	};
	readonly ContentPresenter _stripFooter = new ContentPresenter
	{
		VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right,
	};
	readonly ContentPresenter _contentHost = new ContentPresenter
	{
		HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch,
	};
	readonly Border _contentBorder = new Border { BorderThickness = new Thickness(0, 1, 0, 0) };
	int _selectedIndex = -1;
	int _pendingIndex = -1;
	object? _pendingItem;
	bool _syncing;
	SelectionChangedEventHandler? _selectionChanged;
	TypedEventHandler<TabView, object>? _addTabButtonClick;
	TypedEventHandler<TabView, TabViewTabCloseRequestedEventArgs>? _tabCloseRequested;
	TypedEventHandler<TabView, IVectorChangedEventArgs>? _tabItemsChanged;

	public TabView()
	{
		_items.VectorChanged += OnItemsChanged;
		var text = new TextBlock { Text = "+", FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center };
		text.VerticalAlignment = VerticalAlignment.Center;
		_addButton.Child = text;
		_addButton.Tapped += (s, e) =>
		{
			e.Handled = true;
			if (!IsEnabled)
				return;
			_addTabButtonClick?.Invoke(this, null!);
			var command = AddTabButtonCommand;
			object? parameter = AddTabButtonCommandParameter;
			if (command != null && command.CanExecute(parameter))
				command.Execute(parameter);
		};
		_stripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_stripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_stripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_stripGrid.ColumnDefinitions.Add(new ColumnDefinition());
		Grid.SetColumn(_tabs, 1);
		Grid.SetColumn(_addButton, 2);
		Grid.SetColumn(_stripFooter, 3);
		_stripGrid.Children.Add(_stripHeader);
		_stripGrid.Children.Add(_tabs);
		_stripGrid.Children.Add(_addButton);
		_stripGrid.Children.Add(_stripFooter);
		_stripBar.Child = _stripGrid;
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_root.RowDefinitions.Add(new RowDefinition());
		Grid.SetRow(_contentBorder, 1);
		_contentBorder.Child = _contentHost;
		_root.Children.Add(_stripBar);
		_root.Children.Add(_contentBorder);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		KeyDown += OnTabViewKeyDown;
		_stripGrid.SizeChanged += (s, e) => ApplyEqualWidths();
		// The header, footer and add button may be measured after the strip: their sizes change the tabs' room.
		_stripHeader.SizeChanged += (s, e) => ApplyEqualWidths();
		_stripFooter.SizeChanged += (s, e) => ApplyEqualWidths();
		_addButton.SizeChanged += (s, e) => ApplyEqualWidths();
		UpdateLook();
	}

	public static DependencyProperty AddTabButtonCommandProperty { get; } = DependencyProperty.Register(
		nameof(AddTabButtonCommand), typeof(ICommand), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty AddTabButtonCommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(AddTabButtonCommandParameter), typeof(object), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty AllowDropTabsProperty { get; } = DependencyProperty.Register(
		nameof(AllowDropTabs), typeof(bool), typeof(TabView), new PropertyMetadata(true));

	public static DependencyProperty CanDragTabsProperty { get; } = DependencyProperty.Register(
		nameof(CanDragTabs), typeof(bool), typeof(TabView), new PropertyMetadata(false));

	public static DependencyProperty CanReorderTabsProperty { get; } = DependencyProperty.Register(
		nameof(CanReorderTabs), typeof(bool), typeof(TabView), new PropertyMetadata(true));

	public static DependencyProperty CanTearOutTabsProperty { get; } = DependencyProperty.Register(
		nameof(CanTearOutTabs), typeof(bool), typeof(TabView), new PropertyMetadata(false));

	public static DependencyProperty CloseButtonOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonOverlayMode), typeof(TabViewCloseButtonOverlayMode), typeof(TabView),
		new PropertyMetadata(TabViewCloseButtonOverlayMode.Auto));

	public static DependencyProperty IsAddTabButtonVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsAddTabButtonVisible), typeof(bool), typeof(TabView), new PropertyMetadata(true));

	public static DependencyProperty SelectedIndexProperty { get; } = DependencyProperty.Register(
		nameof(SelectedIndex), typeof(int), typeof(TabView), new PropertyMetadata(-1, OnSelectedIndexChanged));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(object), typeof(TabView), new PropertyMetadata(null!, OnSelectedItemChanged));

	public static DependencyProperty TabItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(TabItemTemplate), typeof(DataTemplate), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty TabItemTemplateSelectorProperty { get; } = DependencyProperty.Register(
		nameof(TabItemTemplateSelector), typeof(DataTemplateSelector), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty TabItemsProperty { get; } = DependencyProperty.Register(
		nameof(TabItems), typeof(IList<object>), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty TabItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(TabItemsSource), typeof(object), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty TabStripFooterProperty { get; } = DependencyProperty.Register(
		nameof(TabStripFooter), typeof(object), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty TabStripFooterTemplateProperty { get; } = DependencyProperty.Register(
		nameof(TabStripFooterTemplate), typeof(DataTemplate), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty TabStripHeaderProperty { get; } = DependencyProperty.Register(
		nameof(TabStripHeader), typeof(object), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty TabStripHeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(TabStripHeaderTemplate), typeof(DataTemplate), typeof(TabView), new PropertyMetadata(null!));

	public static DependencyProperty TabWidthModeProperty { get; } = DependencyProperty.Register(
		nameof(TabWidthMode), typeof(TabViewWidthMode), typeof(TabView), new PropertyMetadata(TabViewWidthMode.Equal));

	public ICommand AddTabButtonCommand
	{
		get => (ICommand)GetValue(AddTabButtonCommandProperty);
		set => SetValue(AddTabButtonCommandProperty, value);
	}

	public object AddTabButtonCommandParameter
	{
		get => GetValue(AddTabButtonCommandParameterProperty);
		set => SetValue(AddTabButtonCommandParameterProperty, value);
	}

	/// <summary>Stored only: there is no tab drag.</summary>
	public bool AllowDropTabs
	{
		get => (bool)GetValue(AllowDropTabsProperty);
		set => SetValue(AllowDropTabsProperty, value);
	}

	/// <summary>Stored only: there is no tab drag.</summary>
	public bool CanDragTabs
	{
		get => (bool)GetValue(CanDragTabsProperty);
		set => SetValue(CanDragTabsProperty, value);
	}

	/// <summary>Stored only: tabs cannot be reordered by the user.</summary>
	public bool CanReorderTabs
	{
		get => (bool)GetValue(CanReorderTabsProperty);
		set => SetValue(CanReorderTabsProperty, value);
	}

	/// <summary>Stored only: there is no tab tear-out.</summary>
	public bool CanTearOutTabs
	{
		get => (bool)GetValue(CanTearOutTabsProperty);
		set => SetValue(CanTearOutTabsProperty, value);
	}

	public TabViewCloseButtonOverlayMode CloseButtonOverlayMode
	{
		get => (TabViewCloseButtonOverlayMode)GetValue(CloseButtonOverlayModeProperty);
		set => SetValue(CloseButtonOverlayModeProperty, value);
	}

	public bool IsAddTabButtonVisible
	{
		get => (bool)GetValue(IsAddTabButtonVisibleProperty);
		set => SetValue(IsAddTabButtonVisibleProperty, value);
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

	public DataTemplate TabItemTemplate
	{
		get => (DataTemplate)GetValue(TabItemTemplateProperty);
		set => SetValue(TabItemTemplateProperty, value);
	}

	public DataTemplateSelector TabItemTemplateSelector
	{
		get => (DataTemplateSelector)GetValue(TabItemTemplateSelectorProperty);
		set => SetValue(TabItemTemplateSelectorProperty, value);
	}

	public IList<object> TabItems => _items;

	/// <summary>The data the tabs come from. Set it only while <see cref="TabItems"/> is empty.</summary>
	public object TabItemsSource
	{
		get => GetValue(TabItemsSourceProperty);
		set => SetValue(TabItemsSourceProperty, value);
	}

	public object TabStripFooter
	{
		get => GetValue(TabStripFooterProperty);
		set => SetValue(TabStripFooterProperty, value);
	}

	public DataTemplate TabStripFooterTemplate
	{
		get => (DataTemplate)GetValue(TabStripFooterTemplateProperty);
		set => SetValue(TabStripFooterTemplateProperty, value);
	}

	public object TabStripHeader
	{
		get => GetValue(TabStripHeaderProperty);
		set => SetValue(TabStripHeaderProperty, value);
	}

	public DataTemplate TabStripHeaderTemplate
	{
		get => (DataTemplate)GetValue(TabStripHeaderTemplateProperty);
		set => SetValue(TabStripHeaderTemplateProperty, value);
	}

	public TabViewWidthMode TabWidthMode
	{
		get => (TabViewWidthMode)GetValue(TabWidthModeProperty);
		set => SetValue(TabWidthModeProperty, value);
	}

	public event TypedEventHandler<TabView, object> AddTabButtonClick
	{
		add => _addTabButtonClick += value;
		remove => _addTabButtonClick -= value;
	}

	public event SelectionChangedEventHandler SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	public event TypedEventHandler<TabView, TabViewTabCloseRequestedEventArgs> TabCloseRequested
	{
		add => _tabCloseRequested += value;
		remove => _tabCloseRequested -= value;
	}

	public event TypedEventHandler<TabView, IVectorChangedEventArgs> TabItemsChanged
	{
		add => _tabItemsChanged += value;
		remove => _tabItemsChanged -= value;
	}

	public DependencyObject ContainerFromItem(object item)
	{
		int index = _data.IndexOf(item);
		return index < 0 ? null! : _containers[index];
	}

	public DependencyObject ContainerFromIndex(int index) =>
		index >= 0 && index < _containers.Count ? _containers[index] : null!;

	/// <summary>The strip element of the tab (what a tap selects), for tests and automation.</summary>
	internal UIElement TabElement(int index) => _cells[index].Root;

	internal UIElement CloseElement(int index) => _cells[index].Close;

	internal UIElement AddButtonElement => _addButton;

	internal UIElement ContentArea => _contentHost;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void OnActualThemeChangedCore(ElementTheme theme) => UpdateLook();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == TabItemsSourceProperty)
		{
			if (value != null && _items.HasLocalItems)
				throw new InvalidOperationException("TabItems must be empty before TabItemsSource is set.");
			_items.SetSource(value);
		}
		else if (dp == TabStripHeaderProperty)
			_stripHeader.Content = value!;
		else if (dp == TabStripHeaderTemplateProperty)
			_stripHeader.ContentTemplate = (DataTemplate)value!;
		else if (dp == TabStripFooterProperty)
			_stripFooter.Content = value!;
		else if (dp == TabStripFooterTemplateProperty)
			_stripFooter.ContentTemplate = (DataTemplate)value!;
		else if (dp == IsAddTabButtonVisibleProperty)
			_addButton.Visibility = (bool)value! ? Visibility.Visible : Visibility.Collapsed;
		else if (dp == TabWidthModeProperty || dp == CloseButtonOverlayModeProperty || dp == TabItemTemplateProperty
			|| dp == TabItemTemplateSelectorProperty)
		{
			if (dp == TabItemTemplateProperty || dp == TabItemTemplateSelectorProperty)
				Rebuild();
			UpdateCells();
		}
	}

	// Items ----------------------------------------------------------------------------------------------------

	TabViewItem CreateContainer(object item)
	{
		if (item is TabViewItem own)
			return own;
		var template = TabItemTemplate ?? TabItemTemplateSelector?.SelectTemplate(item);
		var root = template?.LoadContent();
		if (root is TabViewItem fromTemplate)
		{
			fromTemplate.DataContext = item;
			return fromTemplate;
		}
		var wrapper = new TabViewItem { ContentTemplate = ItemContainers.Reusing(template, root)! };
		wrapper.Content = item;
		wrapper.DataContext = item;
		return wrapper;
	}

	void InsertTab(int index)
	{
		object item = _items[index];
		var container = CreateContainer(item);
		container.Owner = this;
		var cell = new TabCell(this, container);
		_containers.Insert(index, container);
		_data.Insert(index, item);
		_cells.Insert(index, cell);
		_tabs.Children.Insert(index, cell.Root);
		cell.Refresh();
	}

	void RemoveTab(int index)
	{
		var container = _containers[index];
		container.Owner = null;
		_containers.RemoveAt(index);
		_data.RemoveAt(index);
		_cells.RemoveAt(index);
		_tabs.Children.RemoveAt(index);
	}

	void Rebuild()
	{
		while (_containers.Count > 0)
			RemoveTab(_containers.Count - 1);
		for (int i = 0; i < _items.Count; i++)
			InsertTab(i);
	}

	void OnItemsChanged(IObservableVector<object> sender, IVectorChangedEventArgs e)
	{
		int index = (int)e.Index;
		object? oldItem = _selectedIndex >= 0 && _selectedIndex < _data.Count ? _data[_selectedIndex] : null;
		int oldIndex = _selectedIndex;
		switch (e.CollectionChange)
		{
			case CollectionChange.ItemInserted:
				InsertTab(index);
				if (oldIndex >= index)
					_selectedIndex = oldIndex + 1;
				break;
			case CollectionChange.ItemRemoved:
				RemoveTab(index);
				if (index < oldIndex)
					_selectedIndex = oldIndex - 1;
				else if (index == oldIndex)
					_selectedIndex = -1;
				break;
			case CollectionChange.ItemChanged:
				RemoveTab(index);
				InsertTab(index);
				if (index == oldIndex)
					_selectedIndex = -1;
				break;
			default:
				Rebuild();
				_selectedIndex = oldItem != null ? _data.IndexOf(oldItem) : -1;
				break;
		}
		_tabItemsChanged?.Invoke(this, e);
		ReconcileSelection(oldIndex, oldItem, index, e.CollectionChange);
	}

	// A removed selected tab hands the selection to the tab that took its place (or the last one).
	void ReconcileSelection(int oldIndex, object? oldItem, int changeIndex, CollectionChange change)
	{
		int count = _data.Count;
		int target = _selectedIndex;
		if (target < 0 && count > 0)
		{
			if (_pendingItem != null && _data.IndexOf(_pendingItem) >= 0)
				target = _data.IndexOf(_pendingItem);
			else if (_pendingIndex >= 0 && _pendingIndex < count)
				target = _pendingIndex;
			else if (_pendingIndex >= 0 || _pendingItem != null)
				target = -1;
			else if (oldIndex >= 0 && change != CollectionChange.Reset)
				target = Math.Min(changeIndex, count - 1);
			else
				target = 0;
		}
		_selectedIndex = -1;
		if (target >= 0)
			_selectedIndex = target;
		bool same = target >= 0 && ReferenceEquals(oldItem, _data[target]) && oldIndex >= 0;
		ApplySelection(oldItem, same);
	}

	// Selection ------------------------------------------------------------------------------------------------

	static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (TabView)d;
		if (owner._syncing)
			return;
		int index = (int)e.NewValue;
		if (index >= owner._data.Count)
		{
			owner._pendingIndex = index;
			owner._pendingItem = null;
			owner.SyncProperties();
			return;
		}
		owner.SelectIndex(index < 0 ? -1 : index);
	}

	static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (TabView)d;
		if (owner._syncing)
			return;
		if (e.NewValue == null)
		{
			owner.SelectIndex(-1);
			return;
		}
		int index = owner._data.IndexOf(e.NewValue);
		if (index < 0)
		{
			owner._pendingItem = e.NewValue;
			owner._pendingIndex = -1;
			owner.SyncProperties();
			return;
		}
		owner.SelectIndex(index);
	}

	/// <summary>Selects the tab at <paramref name="index"/> (-1 for none) and raises SelectionChanged.</summary>
	internal void SelectIndex(int index)
	{
		_pendingIndex = -1;
		_pendingItem = null;
		if (index == _selectedIndex)
		{
			SyncProperties();
			return;
		}
		object? old = _selectedIndex >= 0 && _selectedIndex < _data.Count ? _data[_selectedIndex] : null;
		_selectedIndex = index;
		ApplySelection(old, false);
	}

	void ApplySelection(object? oldItem, bool unchanged)
	{
		for (int i = 0; i < _containers.Count; i++)
			_containers[i].SetSelectedFromOwner(i == _selectedIndex);
		SyncProperties();
		UpdateCells();
		PresentSelectedContent();
		if (unchanged)
			return;
		object? added = _selectedIndex >= 0 ? _data[_selectedIndex] : null;
		if (ReferenceEquals(oldItem, added))
			return;
		_selectionChanged?.Invoke(this, new SelectionChangedEventArgs(
			oldItem != null ? new List<object> { oldItem } : new List<object>(),
			added != null ? new List<object> { added } : new List<object>()));
	}

	void SyncProperties()
	{
		_syncing = true;
		try
		{
			SelectedIndex = _selectedIndex >= 0 ? _selectedIndex : _pendingIndex;
			SelectedItem = _selectedIndex >= 0 ? _data[_selectedIndex] : _pendingItem!;
		}
		finally
		{
			_syncing = false;
		}
	}

	/// <summary>A tab declared IsSelected="True" (or set so later) takes the selection.</summary>
	internal void OnItemSelectedChanged(TabViewItem item, bool selected)
	{
		int index = _containers.IndexOf(item);
		if (index < 0)
			return;
		if (selected && index != _selectedIndex)
			SelectIndex(index);
		else if (!selected && index == _selectedIndex)
			item.SetSelectedFromOwner(true);
		else if (selected != (index == _selectedIndex))
			item.SetSelectedFromOwner(index == _selectedIndex);
	}

	internal void OnItemContentChanged(TabViewItem item)
	{
		if (_containers.IndexOf(item) == _selectedIndex)
			PresentSelectedContent();
	}

	internal void OnItemHeaderChanged(TabViewItem item)
	{
		int index = _containers.IndexOf(item);
		if (index >= 0)
			_cells[index].Refresh();
	}

	void PresentSelectedContent()
	{
		var tab = _selectedIndex >= 0 && _selectedIndex < _containers.Count ? _containers[_selectedIndex] : null;
		_contentHost.Content = null!;
		if (tab == null)
			return;
		if (tab.HasLocalValue(FrameworkElement.DataContextProperty))
			_contentHost.DataContext = tab.DataContext;
		else
			_contentHost.ClearValue(FrameworkElement.DataContextProperty);
		_contentHost.ContentTemplate = tab.ContentTemplate;
		_contentHost.ContentTemplateSelector = tab.ContentTemplateSelector;
		_contentHost.Content = tab.Content;
	}

	// Closing and keyboard ---------------------------------------------------------------------------------------

	internal void RequestClose(TabViewItem tab)
	{
		int index = _containers.IndexOf(tab);
		if (index < 0)
			return;
		var args = new TabViewTabCloseRequestedEventArgs(_data[index], tab);
		_tabCloseRequested?.Invoke(this, args);
		tab.RaiseCloseRequested(args);
	}

	void OnTabViewKeyDown(object sender, KeyRoutedEventArgs e)
	{
		var modifiers = Keyboard.Modifiers;
		if ((modifiers & ModifierKeys.Control) == 0 || _containers.Count == 0)
			return;
		if (e.Key == VirtualKey.Tab)
		{
			int step = (modifiers & ModifierKeys.Shift) != 0 ? -1 : 1;
			SelectIndex((Math.Max(_selectedIndex, 0) + step + _containers.Count) % _containers.Count);
			e.Handled = true;
		}
		else if (e.Key == VirtualKey.F4 && _selectedIndex >= 0 && _containers[_selectedIndex].IsClosable)
		{
			RequestClose(_containers[_selectedIndex]);
			e.Handled = true;
		}
	}

	// Look -----------------------------------------------------------------------------------------------------

	internal void UpdateCells()
	{
		for (int i = 0; i < _cells.Count; i++)
			_cells[i].Update(i == _selectedIndex);
		ApplyEqualWidths();
	}

	void UpdateLook()
	{
		_stripBar.Background = FluentBrush.Get(this, "LayerOnMicaBaseAltFillColorDefaultBrush");
		_contentBorder.BorderBrush = FluentBrush.Get(this, "DividerStrokeColorDefaultBrush");
		_contentBorder.Background = FluentBrush.Get(this, "SolidBackgroundFillColorTertiaryBrush");
		_addButton.Background = FluentBrush.Transparent;
		UpdateCells();
	}

	/// <summary>The strip element of one tab: icon, header and close button.</summary>
	sealed class TabCell
	{
		readonly TabView _owner;
		readonly TabViewItem _tab;
		readonly Grid _row = new Grid();
		readonly Border _iconHost = new Border { Margin = new Thickness(0, 0, 8, 0) };
		readonly ContentPresenter _header = new ContentPresenter { VerticalAlignment = VerticalAlignment.Center };
		readonly TextBlock _close = new TextBlock
		{
			Text = "\u2715", FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
		};
		readonly Border _closeHost = new Border
		{
			Width = 24, Height = 24, CornerRadius = new CornerRadius(4), Margin = new Thickness(8, 0, 0, 0),
			VerticalAlignment = VerticalAlignment.Center,
		};
		bool _hover;

		public TabCell(TabView owner, TabViewItem tab)
		{
			_owner = owner;
			_tab = tab;
			Root = new Border
			{
				Padding = new Thickness(8, 0, 4, 0), Height = 32, Margin = new Thickness(0, 0, 1, 0),
				CornerRadius = new CornerRadius(8, 8, 0, 0), Child = _row,
			};
			_row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			_row.ColumnDefinitions.Add(new ColumnDefinition());
			_row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			Grid.SetColumn(_header, 1);
			Grid.SetColumn(_closeHost, 2);
			_closeHost.Child = _close;
			_row.Children.Add(_iconHost);
			_row.Children.Add(_header);
			_row.Children.Add(_closeHost);
			Root.Tapped += (s, e) =>
			{
				if (e.Handled || !_tab.IsEnabled || !_owner.IsEnabled)
					return;
				int index = _owner._containers.IndexOf(_tab);
				if (index >= 0)
					_owner.SelectIndex(index);
			};
			_closeHost.Tapped += (s, e) =>
			{
				e.Handled = true;
				if (_tab.IsEnabled)
					_owner.RequestClose(_tab);
			};
			Root.PointerEntered += (s, e) => { _hover = true; _owner.UpdateCells(); };
			Root.PointerExited += (s, e) => { _hover = false; _owner.UpdateCells(); };
		}

		public Border Root { get; }

		public UIElement Close => _closeHost;

		public void Refresh()
		{
			_header.ContentTemplate = _tab.HeaderTemplate;
			_header.Content = _tab.Header;
			_iconHost.Child = IconSourceElements.Create(_tab.IconSource)!;
			_iconHost.Visibility = _iconHost.Child != null ? Visibility.Visible : Visibility.Collapsed;
			Update(_owner._containers.IndexOf(_tab) == _owner._selectedIndex);
		}

		public void Update(bool selected)
		{
			var mode = _owner.CloseButtonOverlayMode;
			bool closable = _tab.IsClosable;
			bool showClose = closable && (mode == TabViewCloseButtonOverlayMode.Always
				|| (mode == TabViewCloseButtonOverlayMode.Auto && (selected || _hover))
				|| (mode == TabViewCloseButtonOverlayMode.OnPointerOver && _hover));
			_closeHost.Visibility = showClose ? Visibility.Visible : Visibility.Collapsed;
			var width = _owner.TabWidthMode;
			_header.Visibility = width == TabViewWidthMode.Compact && !selected && _iconHost.Child != null
				? Visibility.Collapsed : Visibility.Visible;
			Root.MinWidth = width == TabViewWidthMode.Equal ? 100 : width == TabViewWidthMode.Compact && !selected ? 48 : 0;
			Root.MaxWidth = width == TabViewWidthMode.Equal ? 240 : double.PositiveInfinity;
			Root.Background = selected ? FluentBrush.Get(_owner, "SolidBackgroundFillColorTertiaryBrush")
				: _hover ? FluentBrush.Get(_owner, "SubtleFillColorSecondaryBrush") : FluentBrush.Transparent;
			Root.Opacity = _tab.IsEnabled ? 1 : 0.4;
		}
	}
}
