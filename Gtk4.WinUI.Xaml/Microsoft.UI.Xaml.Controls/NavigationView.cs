using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The navigation shell: a pane of menu, footer and settings items beside (or, with Top, above) the content. The pane
/// adapts to the width of the control in PaneDisplayMode Auto (Expanded from ExpandedModeThresholdWidth, Compact from
/// CompactModeThresholdWidth, else Minimal). Overflow, drag and keyboard navigation are not implemented; a
/// MenuItemsSource entry that is not a NavigationViewItemBase is shown through MenuItemTemplate, else as text through
/// its ToString.
/// </summary>
public partial class NavigationView : ContentControl
{
	readonly NotifyingList<object> _menuItems;
	readonly NotifyingList<object> _footerItems;
	readonly ItemContainers _menuContainers = new ItemContainers();
	readonly ItemContainers _footerContainers = new ItemContainers();
	readonly NavigationViewItem _settingsItem;
	List<NavigationViewItemBase> _menu = new List<NavigationViewItemBase>();
	List<NavigationViewItemBase> _footer = new List<NavigationViewItemBase>();
	INotifyCollectionChanged? _menuSource;
	INotifyCollectionChanged? _footerSource;
	TypedEventHandler<NavigationView, NavigationViewBackRequestedEventArgs>? _backRequested;
	TypedEventHandler<NavigationView, NavigationViewItemInvokedEventArgs>? _itemInvoked;
	TypedEventHandler<NavigationView, NavigationViewSelectionChangedEventArgs>? _selectionChanged;
	TypedEventHandler<NavigationView, NavigationViewDisplayModeChangedEventArgs>? _displayModeChanged;
	TypedEventHandler<NavigationView, NavigationViewPaneClosingEventArgs>? _paneClosing;
	TypedEventHandler<NavigationView, object>? _paneClosed;
	TypedEventHandler<NavigationView, object>? _paneOpening;
	TypedEventHandler<NavigationView, object>? _paneOpened;
	TypedEventHandler<NavigationView, NavigationViewItemExpandingEventArgs>? _expanding;
	TypedEventHandler<NavigationView, NavigationViewItemCollapsedEventArgs>? _collapsed;
	bool _updatingSelection;
	bool _updatingPane;
	double _width = double.NaN;
	bool _widthApplied;
	bool _forceClosed;

	public NavigationView()
	{
		_menuItems = new NotifyingList<object>(RebuildMenu);
		_footerItems = new NotifyingList<object>(RebuildFooter);
		_settingsItem = new NavigationViewItem
		{
			Content = "Settings", Icon = new SymbolIcon(Symbol.Setting), Tag = "Settings", IsSettings = true,
		};
		BuildTemplate();
		Peer.SizeChanged += (s, e) => OnWidthChanged(e.NewSize.Width);
		ApplyDisplayMode(ComputeDisplayMode(double.NaN), false);
		RebuildMenu();
		RebuildFooter();
	}

	public static DependencyProperty IsPaneOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsPaneOpen), typeof(bool), typeof(NavigationView), new PropertyMetadata(true));

	public static DependencyProperty PaneDisplayModeProperty { get; } = DependencyProperty.Register(
		nameof(PaneDisplayMode), typeof(NavigationViewPaneDisplayMode), typeof(NavigationView),
		new PropertyMetadata(NavigationViewPaneDisplayMode.Auto));

	public static DependencyProperty DisplayModeProperty { get; } = DependencyProperty.Register(
		nameof(DisplayMode), typeof(NavigationViewDisplayMode), typeof(NavigationView),
		new PropertyMetadata(NavigationViewDisplayMode.Minimal));

	public static DependencyProperty OpenPaneLengthProperty { get; } = DependencyProperty.Register(
		nameof(OpenPaneLength), typeof(double), typeof(NavigationView), new PropertyMetadata(320.0));

	public static DependencyProperty CompactPaneLengthProperty { get; } = DependencyProperty.Register(
		nameof(CompactPaneLength), typeof(double), typeof(NavigationView), new PropertyMetadata(48.0));

	public static DependencyProperty CompactModeThresholdWidthProperty { get; } = DependencyProperty.Register(
		nameof(CompactModeThresholdWidth), typeof(double), typeof(NavigationView), new PropertyMetadata(641.0));

	public static DependencyProperty ExpandedModeThresholdWidthProperty { get; } = DependencyProperty.Register(
		nameof(ExpandedModeThresholdWidth), typeof(double), typeof(NavigationView), new PropertyMetadata(1008.0));

	public static DependencyProperty IsPaneToggleButtonVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsPaneToggleButtonVisible), typeof(bool), typeof(NavigationView), new PropertyMetadata(true));

	public static DependencyProperty IsPaneVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsPaneVisible), typeof(bool), typeof(NavigationView), new PropertyMetadata(true));

	public static DependencyProperty IsBackButtonVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsBackButtonVisible), typeof(NavigationViewBackButtonVisible), typeof(NavigationView),
		new PropertyMetadata(NavigationViewBackButtonVisible.Auto));

	public static DependencyProperty IsBackEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsBackEnabled), typeof(bool), typeof(NavigationView), new PropertyMetadata(false));

	public static DependencyProperty IsSettingsVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsSettingsVisible), typeof(bool), typeof(NavigationView), new PropertyMetadata(true));

	public static DependencyProperty SettingsItemProperty { get; } = DependencyProperty.Register(
		nameof(SettingsItem), typeof(object), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(object), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty MenuItemsProperty { get; } = DependencyProperty.Register(
		nameof(MenuItems), typeof(IList<object>), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty MenuItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(MenuItemsSource), typeof(object), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty FooterMenuItemsProperty { get; } = DependencyProperty.Register(
		nameof(FooterMenuItems), typeof(IList<object>), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty FooterMenuItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(FooterMenuItemsSource), typeof(object), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty AlwaysShowHeaderProperty { get; } = DependencyProperty.Register(
		nameof(AlwaysShowHeader), typeof(bool), typeof(NavigationView), new PropertyMetadata(true));

	public static DependencyProperty PaneTitleProperty { get; } = DependencyProperty.Register(
		nameof(PaneTitle), typeof(string), typeof(NavigationView), new PropertyMetadata(string.Empty));

	public static DependencyProperty PaneHeaderProperty { get; } = DependencyProperty.Register(
		nameof(PaneHeader), typeof(UIElement), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty PaneCustomContentProperty { get; } = DependencyProperty.Register(
		nameof(PaneCustomContent), typeof(UIElement), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty PaneFooterProperty { get; } = DependencyProperty.Register(
		nameof(PaneFooter), typeof(UIElement), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty ContentOverlayProperty { get; } = DependencyProperty.Register(
		nameof(ContentOverlay), typeof(UIElement), typeof(NavigationView), new PropertyMetadata(null!));

	public bool IsPaneOpen
	{
		get => (bool)GetValue(IsPaneOpenProperty);
		set => SetValue(IsPaneOpenProperty, value);
	}

	public NavigationViewPaneDisplayMode PaneDisplayMode
	{
		get => (NavigationViewPaneDisplayMode)GetValue(PaneDisplayModeProperty);
		set => SetValue(PaneDisplayModeProperty, value);
	}

	public NavigationViewDisplayMode DisplayMode => (NavigationViewDisplayMode)GetValue(DisplayModeProperty);

	public double OpenPaneLength
	{
		get => (double)GetValue(OpenPaneLengthProperty);
		set => SetValue(OpenPaneLengthProperty, value);
	}

	public double CompactPaneLength
	{
		get => (double)GetValue(CompactPaneLengthProperty);
		set => SetValue(CompactPaneLengthProperty, value);
	}

	public double CompactModeThresholdWidth
	{
		get => (double)GetValue(CompactModeThresholdWidthProperty);
		set => SetValue(CompactModeThresholdWidthProperty, value);
	}

	public double ExpandedModeThresholdWidth
	{
		get => (double)GetValue(ExpandedModeThresholdWidthProperty);
		set => SetValue(ExpandedModeThresholdWidthProperty, value);
	}

	public bool IsPaneToggleButtonVisible
	{
		get => (bool)GetValue(IsPaneToggleButtonVisibleProperty);
		set => SetValue(IsPaneToggleButtonVisibleProperty, value);
	}

	public bool IsPaneVisible
	{
		get => (bool)GetValue(IsPaneVisibleProperty);
		set => SetValue(IsPaneVisibleProperty, value);
	}

	public NavigationViewBackButtonVisible IsBackButtonVisible
	{
		get => (NavigationViewBackButtonVisible)GetValue(IsBackButtonVisibleProperty);
		set => SetValue(IsBackButtonVisibleProperty, value);
	}

	public bool IsBackEnabled
	{
		get => (bool)GetValue(IsBackEnabledProperty);
		set => SetValue(IsBackEnabledProperty, value);
	}

	public bool IsSettingsVisible
	{
		get => (bool)GetValue(IsSettingsVisibleProperty);
		set => SetValue(IsSettingsVisibleProperty, value);
	}

	public object SettingsItem => _settingsItem;

	public object SelectedItem
	{
		get => GetValue(SelectedItemProperty);
		set => SetValue(SelectedItemProperty, value);
	}

	public IList<object> MenuItems => _menuItems;

	public object MenuItemsSource
	{
		get => GetValue(MenuItemsSourceProperty);
		set => SetValue(MenuItemsSourceProperty, value);
	}

	public IList<object> FooterMenuItems => _footerItems;

	public object FooterMenuItemsSource
	{
		get => GetValue(FooterMenuItemsSourceProperty);
		set => SetValue(FooterMenuItemsSourceProperty, value);
	}

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public bool AlwaysShowHeader
	{
		get => (bool)GetValue(AlwaysShowHeaderProperty);
		set => SetValue(AlwaysShowHeaderProperty, value);
	}

	public string PaneTitle
	{
		get => (string)GetValue(PaneTitleProperty);
		set => SetValue(PaneTitleProperty, value ?? string.Empty);
	}

	public UIElement PaneHeader
	{
		get => (UIElement)GetValue(PaneHeaderProperty);
		set => SetValue(PaneHeaderProperty, value);
	}

	public UIElement PaneCustomContent
	{
		get => (UIElement)GetValue(PaneCustomContentProperty);
		set => SetValue(PaneCustomContentProperty, value);
	}

	public UIElement PaneFooter
	{
		get => (UIElement)GetValue(PaneFooterProperty);
		set => SetValue(PaneFooterProperty, value);
	}

	public UIElement ContentOverlay
	{
		get => (UIElement)GetValue(ContentOverlayProperty);
		set => SetValue(ContentOverlayProperty, value);
	}

	public event TypedEventHandler<NavigationView, NavigationViewBackRequestedEventArgs> BackRequested
	{
		add => _backRequested += value;
		remove => _backRequested -= value;
	}

	public event TypedEventHandler<NavigationView, NavigationViewItemInvokedEventArgs> ItemInvoked
	{
		add => _itemInvoked += value;
		remove => _itemInvoked -= value;
	}

	public event TypedEventHandler<NavigationView, NavigationViewSelectionChangedEventArgs> SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	public event TypedEventHandler<NavigationView, NavigationViewDisplayModeChangedEventArgs> DisplayModeChanged
	{
		add => _displayModeChanged += value;
		remove => _displayModeChanged -= value;
	}

	public event TypedEventHandler<NavigationView, NavigationViewPaneClosingEventArgs> PaneClosing
	{
		add => _paneClosing += value;
		remove => _paneClosing -= value;
	}

	public event TypedEventHandler<NavigationView, object> PaneClosed
	{
		add => _paneClosed += value;
		remove => _paneClosed -= value;
	}

	public event TypedEventHandler<NavigationView, object> PaneOpening
	{
		add => _paneOpening += value;
		remove => _paneOpening -= value;
	}

	public event TypedEventHandler<NavigationView, object> PaneOpened
	{
		add => _paneOpened += value;
		remove => _paneOpened -= value;
	}

	public event TypedEventHandler<NavigationView, NavigationViewItemExpandingEventArgs> Expanding
	{
		add => _expanding += value;
		remove => _expanding -= value;
	}

	public event TypedEventHandler<NavigationView, NavigationViewItemCollapsedEventArgs> Collapsed
	{
		add => _collapsed += value;
		remove => _collapsed -= value;
	}

	public void Expand(NavigationViewItem item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		item.IsExpanded = true;
	}

	public void Collapse(NavigationViewItem item)
	{
		if (item == null) throw new ArgumentNullException(nameof(item));
		item.IsExpanded = false;
	}

	public DependencyObject ContainerFromMenuItem(object item) =>
		item == null ? null! : AllContainers().FirstOrDefault(c => ReferenceEquals(c.DataItem, item))!;

	public object MenuItemFromContainer(DependencyObject container) =>
		container is NavigationViewItemBase b ? b.DataItem : null!;

	/// <summary>Every container of the menu, footer and settings item, parents before their children.</summary>
	internal IEnumerable<NavigationViewItemBase> AllContainers()
	{
		foreach (var c in Walk(_menu)) yield return c;
		foreach (var c in Walk(_footer)) yield return c;
		yield return _settingsItem;
	}

	static IEnumerable<NavigationViewItemBase> Walk(IEnumerable<NavigationViewItemBase> level)
	{
		foreach (var c in level)
		{
			yield return c;
			foreach (var child in Walk(c.ChildContainers))
				yield return child;
		}
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMemberToPeer(dp, value);
		if (dp == MenuItemTemplateProperty || dp == MenuItemTemplateSelectorProperty) RebuildItemTemplates();
		else if (dp == SelectedItemProperty) OnSelectedItemChanged(value);
		else if (dp == IsPaneOpenProperty) OnIsPaneOpenChanged((bool)value!);
		else if (dp == PaneDisplayModeProperty) OnPaneDisplayModeChanged((NavigationViewPaneDisplayMode)value!);
		else if (dp == MenuItemsSourceProperty) WatchMenuSource(value);
		else if (dp == FooterMenuItemsSourceProperty) WatchFooterSource(value);
		else if (dp == CompactModeThresholdWidthProperty || dp == ExpandedModeThresholdWidthProperty)
			ApplyDisplayMode(ComputeDisplayMode(_width), true);
		else if (dp == IsSettingsVisibleProperty || dp == IsBackButtonVisibleProperty
			|| dp == IsBackEnabledProperty || dp == IsPaneToggleButtonVisibleProperty || dp == IsPaneVisibleProperty
			|| dp == OpenPaneLengthProperty || dp == CompactPaneLengthProperty || dp == PaneTitleProperty
			|| dp == PaneHeaderProperty || dp == PaneCustomContentProperty || dp == PaneFooterProperty
			|| dp == AutoSuggestBoxProperty
			|| dp == HeaderProperty || dp == AlwaysShowHeaderProperty || dp == ContentOverlayProperty)
			UpdateTemplate();
	}

	internal void OnWidthChanged(double width)
	{
		_width = width;
		ApplyDisplayMode(ComputeDisplayMode(width), true);
	}

	NavigationViewDisplayMode ComputeDisplayMode(double width)
	{
		switch (PaneDisplayMode)
		{
			case NavigationViewPaneDisplayMode.Left: return NavigationViewDisplayMode.Expanded;
			case NavigationViewPaneDisplayMode.LeftCompact: return NavigationViewDisplayMode.Compact;
			case NavigationViewPaneDisplayMode.LeftMinimal:
			case NavigationViewPaneDisplayMode.Top: return NavigationViewDisplayMode.Minimal;
		}
		if (double.IsNaN(width))
			return NavigationViewDisplayMode.Minimal;
		if (width >= ExpandedModeThresholdWidth) return NavigationViewDisplayMode.Expanded;
		return width >= CompactModeThresholdWidth ? NavigationViewDisplayMode.Compact : NavigationViewDisplayMode.Minimal;
	}

	void ApplyDisplayMode(NavigationViewDisplayMode mode, bool raise)
	{
		var old = DisplayMode;
		if (old != mode)
			SetValue(DisplayModeProperty, mode);
		if (PaneDisplayMode == NavigationViewPaneDisplayMode.Auto && !double.IsNaN(_width)
			&& (old != mode || !_widthApplied))
		{
			_widthApplied = true;
			SetPaneOpenInternal(mode == NavigationViewDisplayMode.Expanded && !_forceClosed);
		}
		UpdateTemplate();
		if (old != mode && raise)
			_displayModeChanged?.Invoke(this, new NavigationViewDisplayModeChangedEventArgs { DisplayMode = mode });
	}

	void OnPaneDisplayModeChanged(NavigationViewPaneDisplayMode mode)
	{
		_widthApplied = false;
		OnPaneDisplayModeChangedCore(mode);
	}

	void OnPaneDisplayModeChangedCore(NavigationViewPaneDisplayMode mode)
	{
		ApplyDisplayMode(ComputeDisplayMode(_width), true);
		if (mode == NavigationViewPaneDisplayMode.Left) SetPaneOpenInternal(true);
		else if (mode == NavigationViewPaneDisplayMode.LeftCompact || mode == NavigationViewPaneDisplayMode.LeftMinimal)
			SetPaneOpenInternal(false);
	}

	void SetPaneOpenInternal(bool open)
	{
		if (IsPaneOpen == open)
			return;
		_updatingPane = true;
		try { IsPaneOpen = open; }
		finally { _updatingPane = false; }
	}

	void OnIsPaneOpenChanged(bool open)
	{
		if (_updatingPane)
		{
			UpdateTemplate();
			return;
		}
		_forceClosed = false;
		if (open)
		{
			_paneOpening?.Invoke(this, null!);
			UpdateTemplate();
			_paneOpened?.Invoke(this, null!);
			return;
		}
		var closing = new NavigationViewPaneClosingEventArgs();
		_paneClosing?.Invoke(this, closing);
		if (closing.Cancel)
		{
			SetPaneOpenInternal(true);
			return;
		}
		_forceClosed = DisplayMode == NavigationViewDisplayMode.Expanded;
		UpdateTemplate();
		_paneClosed?.Invoke(this, null!);
	}

	// Selection -----------------------------------------------------------------------------------------------

	void OnSelectedItemChanged(object? item)
	{
		if (_updatingSelection)
			return;
		ApplySelectionToContainers(item);
		var container = item == null ? null : ContainerFromMenuItem(item) as NavigationViewItemBase;
		var args = new NavigationViewSelectionChangedEventArgs
		{
			SelectedItem = item!,
			SelectedItemContainer = container!,
			IsSettingsSelected = ReferenceEquals(item, _settingsItem),
			RecommendedNavigationTransitionInfo = new EntranceNavigationTransitionInfo(),
		};
		if (!DeferSelectionEvent(args))
			_selectionChanged?.Invoke(this, args);
	}

	void ApplySelectionToContainers(object? item)
	{
		_updatingSelection = true;
		try
		{
			foreach (var c in AllContainers())
			{
				c.Silent = true;
				c.IsSelected = item != null && ReferenceEquals(c.DataItem, item);
				c.Silent = false;
				if (c is NavigationViewItem nvi)
					nvi.IsChildSelected = item != null && !ReferenceEquals(c.DataItem, item)
						&& Walk(c.ChildContainers).Any(x => ReferenceEquals(x.DataItem, item));
			}
			_selectedHasContainer = item != null && ContainerFromMenuItem(item) != null;
			if (item != null && ContainerFromMenuItem(item) is NavigationViewItemBase selected)
				ExpandAncestors(selected);
		}
		finally
		{
			_updatingSelection = false;
		}
	}

	void ExpandAncestors(NavigationViewItemBase container)
	{
		foreach (var c in AllContainers())
			if (c is NavigationViewItem parent && !ReferenceEquals(parent, container)
				&& Walk(parent.ChildContainers).Contains(container))
				parent.IsExpanded = true;
	}

	internal void OnContainerSelectedChanged(NavigationViewItemBase container, bool selected)
	{
		if (_updatingSelection)
			return;
		if (selected)
			SelectedItem = container.DataItem;
		else if (ReferenceEquals(SelectedItem, container.DataItem))
			SelectedItem = null!;
	}

	/// <summary>Called when a menu, footer or settings item is invoked (a tap): ItemInvoked, then the selection.</summary>
	internal void OnItemInvoked(NavigationViewItemBase container)
	{
		var data = container.DataItem;
		_itemInvoked?.Invoke(this, new NavigationViewItemInvokedEventArgs
		{
			InvokedItem = data,
			InvokedItemContainer = container,
			IsSettingsInvoked = ReferenceEquals(container, _settingsItem),
			RecommendedNavigationTransitionInfo = new EntranceNavigationTransitionInfo(),
		});
		if (container is NavigationViewItem item)
		{
			if (item.SelectsOnInvoked && !ReferenceEquals(SelectedItem, data))
				SelectedItem = data;
			if (item.CanExpand)
				item.IsExpanded = !item.IsExpanded;
		}
		if (IsPaneOverlay && IsPaneOpen)
			IsPaneOpen = false;
	}

	internal void OnItemExpanding(NavigationViewItem item)
#if GTK4_UWP
	{
	}
#else
		=> _expanding?.Invoke(this, new NavigationViewItemExpandingEventArgs
		{
			ExpandingItem = item.DataItem, ExpandingItemContainer = item,
		});
#endif

	internal void OnItemCollapsed(NavigationViewItem item)
#if GTK4_UWP
	{
	}
#else
		=> _collapsed?.Invoke(this, new NavigationViewItemCollapsedEventArgs
		{
			CollapsedItem = item.DataItem, CollapsedItemContainer = item,
		});
#endif

	/// <summary>A child list changed: re-apply the selection to the new containers.</summary>
	internal void OnTreeChanged()
	{
		ApplyContainerStyles();
		if (_updatingSelection)
			return;
		if (SelectedItemWentAway())
		{
			SelectedItem = null!;
			return;
		}
		if (SelectedItem == null)
			SelectDeclaredItem();
		else
			ApplySelectionToContainers(SelectedItem);
	}

	/// <summary>A XAML item declared with IsSelected="True" becomes the SelectedItem when none is selected yet.</summary>
	void SelectDeclaredItem()
	{
		if (SelectedItem != null || _updatingSelection)
			return;
		var declared = AllContainers().FirstOrDefault(c => c.IsSelected);
		if (declared != null)
			SelectDeclaredContainer(declared);
	}

	// Items ----------------------------------------------------------------------------------------------------

	void WatchMenuSource(object? source)
	{
		if (_menuSource != null)
			_menuSource.CollectionChanged -= OnMenuSourceChanged;
		_menuSource = source as INotifyCollectionChanged;
		if (_menuSource != null)
			_menuSource.CollectionChanged += OnMenuSourceChanged;
		RebuildMenu();
	}

	void WatchFooterSource(object? source)
	{
		if (_footerSource != null)
			_footerSource.CollectionChanged -= OnFooterSourceChanged;
		_footerSource = source as INotifyCollectionChanged;
		if (_footerSource != null)
			_footerSource.CollectionChanged += OnFooterSourceChanged;
		RebuildFooter();
	}

	void OnMenuSourceChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildMenu();

	void OnFooterSourceChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildFooter();

	void RebuildMenu()
	{
		if (!_templateBuilt)
			return;
		IEnumerable<object> data = MenuItemsSource is IEnumerable source ? source.Cast<object>() : _menuItems;
		_menu = _menuContainers.Build(data, MenuItemTemplate, MenuItemTemplateSelector);
		FillItems(_menuPanel, _menu);
	}

	void RebuildFooter()
	{
		if (!_templateBuilt)
			return;
		IEnumerable<object> data = FooterMenuItemsSource is IEnumerable source ? source.Cast<object>() : _footerItems;
		_footer = _footerContainers.Build(data, MenuItemTemplate, MenuItemTemplateSelector);
		FillFooter();
	}
}
