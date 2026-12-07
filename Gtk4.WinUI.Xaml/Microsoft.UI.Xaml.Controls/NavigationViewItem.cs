using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Reads Fluent brushes for the controls that draw themselves from theme resources.</summary>
static class FluentBrush
{
	static readonly SolidColorBrush Clear = new SolidColorBrush(global::Windows.UI.Color.FromArgb(0, 0, 0, 0));

	public static Brush Get(FrameworkElement owner, string key) =>
		FluentResources.TryGet(key, owner.ActualTheme, out var brush) && brush is Brush b ? b : Clear;

	public static Brush Transparent => Clear;
}

public class NavigationViewItemBase : ContentControl
{
	internal NavigationViewItemBase()
	{
	}

	public static DependencyProperty IsSelectedProperty { get; } = DependencyProperty.Register(
		nameof(IsSelected), typeof(bool), typeof(NavigationViewItemBase), new PropertyMetadata(false));

	public bool IsSelected
	{
		get => (bool)GetValue(IsSelectedProperty);
		set => SetValue(IsSelectedProperty, value);
	}

	internal NavigationView? Owner { get; private set; }

	/// <summary>0 for a top-level item, one more for each parent item.</summary>
	internal int Depth { get; private set; }

	/// <summary>The data object this container shows, null when the container itself was the item.</summary>
	internal object? Wrapped { get; set; }

	internal object DataItem => Wrapped ?? this;

	internal bool IsCompactMode { get; private set; }

	internal bool IsSettings { get; set; }

	internal bool Silent { get; set; }

	internal void Attach(NavigationView? owner, int depth, bool compact)
	{
		Owner = owner;
		Depth = depth;
		IsCompactMode = compact;
		OnAttached();
	}

	internal virtual void OnAttached()
	{
	}

	internal virtual IEnumerable<NavigationViewItemBase> ChildContainers => Array.Empty<NavigationViewItemBase>();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsSelectedProperty && !Silent)
			Owner?.OnContainerSelectedChanged(this, (bool)value!);
	}
}

/// <summary>
/// A menu item: an icon box, the content and, with child items, a chevron and the children below. Drawn from a
/// Grid/Border/ContentPresenter composite with Fluent brushes; the Fluent states (hover, selected) follow the pointer
/// and IsSelected. Keyboard navigation is not implemented.
/// </summary>
public partial class NavigationViewItem : NavigationViewItemBase
{
	readonly Grid _root = new Grid();
	readonly Grid _row = new Grid { Height = 40 };
	readonly Border _background = new Border { CornerRadius = new CornerRadius(4), Margin = new Thickness(4, 2, 4, 2) };
	readonly Border _indicator = new Border
	{
		Width = 3, Height = 16, CornerRadius = new CornerRadius(1.5), HorizontalAlignment = HorizontalAlignment.Left,
		VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0),
		Visibility = Visibility.Collapsed,
	};
	readonly Border _iconHost = new Border { Width = 48, HorizontalAlignment = HorizontalAlignment.Left };
	readonly ContentPresenter _presenter = new ContentPresenter
	{
		VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
		Margin = new Thickness(0, 0, 12, 0),
	};
	readonly TextBlock _chevron = new TextBlock
	{
		Text = "\u2304", FontSize = 14, VerticalAlignment = VerticalAlignment.Center,
		HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 12, 0),
		Visibility = Visibility.Collapsed,
	};
	readonly StackPanel _childPanel = new StackPanel { Visibility = Visibility.Collapsed };
	readonly NotifyingList<object> _menuItems;
	readonly ItemContainers _containers = new ItemContainers();
	List<NavigationViewItemBase> _children = new List<NavigationViewItemBase>();
	bool _hover;
	INotifyCollectionChanged? _watching;

	public NavigationViewItem()
	{
		_menuItems = new NotifyingList<object>(RebuildChildren);
		_row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_row.ColumnDefinitions.Add(new ColumnDefinition());
		_row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_background.Background = FluentBrush.Transparent;
		Grid.SetColumnSpan(_background, 3);
		Grid.SetColumnSpan(_indicator, 3);
		Grid.SetColumn(_presenter, 1);
		Grid.SetColumn(_chevron, 2);
		_row.Children.Add(_background);
		_row.Children.Add(_indicator);
		_row.Children.Add(_iconHost);
		_row.Children.Add(_presenter);
		_row.Children.Add(_chevron);
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		_root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		Grid.SetRow(_childPanel, 1);
		_root.Children.Add(_row);
		_root.Children.Add(_childPanel);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		_row.PointerEntered += (s, e) => { _hover = true; UpdateVisual(); };
		_row.PointerExited += (s, e) => { _hover = false; UpdateVisual(); };
		_row.Tapped += (s, e) =>
		{
			if (!e.Handled && IsEnabled)
				Owner?.OnItemInvoked(this);
		};
		_chevron.Tapped += (s, e) =>
		{
			e.Handled = true;
			IsExpanded = !IsExpanded;
		};
		HorizontalContentAlignment = HorizontalAlignment.Stretch;
		HorizontalAlignment = HorizontalAlignment.Stretch;
		InitializeMembers();
		UpdateVisual();
	}

	public static DependencyProperty IconProperty { get; } = DependencyProperty.Register(
		nameof(Icon), typeof(IconElement), typeof(NavigationViewItem), new PropertyMetadata(null!));

	public static DependencyProperty IsExpandedProperty { get; } = DependencyProperty.Register(
		nameof(IsExpanded), typeof(bool), typeof(NavigationViewItem), new PropertyMetadata(false));

	public static DependencyProperty IsChildSelectedProperty { get; } = DependencyProperty.Register(
		nameof(IsChildSelected), typeof(bool), typeof(NavigationViewItem), new PropertyMetadata(false));

	public static DependencyProperty HasUnrealizedChildrenProperty { get; } = DependencyProperty.Register(
		nameof(HasUnrealizedChildren), typeof(bool), typeof(NavigationViewItem), new PropertyMetadata(false));

	public static DependencyProperty SelectsOnInvokedProperty { get; } = DependencyProperty.Register(
		nameof(SelectsOnInvoked), typeof(bool), typeof(NavigationViewItem), new PropertyMetadata(true));

	public static DependencyProperty MenuItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(MenuItemsSource), typeof(object), typeof(NavigationViewItem), new PropertyMetadata(null!));

	public static DependencyProperty MenuItemsProperty { get; } = DependencyProperty.Register(
		nameof(MenuItems), typeof(IList<object>), typeof(NavigationViewItem), new PropertyMetadata(null!));

	public static DependencyProperty CompactPaneLengthProperty { get; } = DependencyProperty.Register(
		nameof(CompactPaneLength), typeof(double), typeof(NavigationViewItem), new PropertyMetadata(48.0));

	public IconElement Icon
	{
		get => (IconElement)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	public bool IsExpanded
	{
		get => (bool)GetValue(IsExpandedProperty);
		set => SetValue(IsExpandedProperty, value);
	}

	public bool IsChildSelected
	{
		get => (bool)GetValue(IsChildSelectedProperty);
		set => SetValue(IsChildSelectedProperty, value);
	}

	/// <summary>Shows the chevron and lets the item expand with no children yet; Expanding then supplies them.</summary>
	public bool HasUnrealizedChildren
	{
		get => (bool)GetValue(HasUnrealizedChildrenProperty);
		set => SetValue(HasUnrealizedChildrenProperty, value);
	}

	public bool SelectsOnInvoked
	{
		get => (bool)GetValue(SelectsOnInvokedProperty);
		set => SetValue(SelectsOnInvokedProperty, value);
	}

	public IList<object> MenuItems => _menuItems;

	public object MenuItemsSource
	{
		get => GetValue(MenuItemsSourceProperty);
		set => SetValue(MenuItemsSourceProperty, value);
	}

	public double CompactPaneLength => (double)GetValue(CompactPaneLengthProperty);

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override IEnumerable<NavigationViewItemBase> ChildContainers => _children;

	internal bool HasChildren => _children.Count > 0;

	internal bool CanExpand => HasChildren || HasUnrealizedChildren;

	/// <summary>The element a tap on the item lands on (the item row, without the child items).</summary>
	internal UIElement TapTarget => _row;

	internal override void PresentContent(object? content)
	{
		_presenter.ContentTemplate = ContentTemplate;
		_presenter.ContentTemplateSelector = ContentTemplateSelector;
		_presenter.Content = content!;
	}

	internal override void OnAttached()
	{
		_row.Margin = new Thickness(Depth * 16, 0, 0, 0);
		foreach (var child in _children)
			child.Attach(Owner, Depth + 1, IsCompactMode);
		UpdateVisual();
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme) => UpdateVisual();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		ApplyMemberToPeer(dp, value);
		if (dp == IconProperty)
			_iconHost.Child = (IconElement)value!;
		else if (dp == IsExpandedProperty)
		{
			if ((bool)value!) Owner?.OnItemExpanding(this);
			else Owner?.OnItemCollapsed(this);
			UpdateVisual();
		}
		else if (dp == IsSelectedProperty || dp == IsChildSelectedProperty || dp == IsEnabledProperty
			|| dp == HasUnrealizedChildrenProperty)
			UpdateVisual();
		else if (dp == MenuItemsSourceProperty)
			WatchSource(value);
	}

	void WatchSource(object? source)
	{
		if (_watching != null)
			_watching.CollectionChanged -= OnSourceChanged;
		_watching = source as INotifyCollectionChanged;
		if (_watching != null)
			_watching.CollectionChanged += OnSourceChanged;
		RebuildChildren();
	}

	void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e) => RebuildChildren();

	IEnumerable<object> Data => MenuItemsSource is IEnumerable source ? source.Cast<object>() : _menuItems;

	void RebuildChildren()
	{
		var built = _containers.Build(Data, Owner?.MenuItemTemplate, Owner?.MenuItemTemplateSelector);
		_childPanel.Children.Clear();
		foreach (var c in built)
			_childPanel.Children.Add(c);
		_children = built;
		foreach (var c in built)
			c.Attach(Owner, Depth + 1, IsCompactMode);
		Owner?.OnTreeChanged();
		UpdateVisual();
	}

	internal void UpdateVisual()
	{
		bool selected = IsSelected;
		_background.Background = selected || _hover ? FluentBrush.Get(this, "SubtleFillColorSecondaryBrush")
			: FluentBrush.Transparent;
		_indicator.Background = FluentBrush.Get(this, "AccentFillColorDefaultBrush");
		_indicator.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
		_chevron.Visibility = CanExpand && !IsCompactMode ? Visibility.Visible : Visibility.Collapsed;
		_chevron.Text = IsExpanded ? "\u2303" : "\u2304";
		_presenter.Visibility = IsCompactMode ? Visibility.Collapsed : Visibility.Visible;
		_childPanel.Visibility = IsExpanded && HasChildren && !IsCompactMode ? Visibility.Visible : Visibility.Collapsed;
		_root.Opacity = IsEnabled ? 1 : 0.4;
#if !GTK4_UWP
		UpdateInfoBadge();
#endif
	}
}

public class NavigationViewItemHeader : NavigationViewItemBase
{
	readonly Border _root = new Border { Height = 40, Padding = new Thickness(16, 0, 12, 0) };
	readonly ContentPresenter _presenter = new ContentPresenter
	{
		VerticalAlignment = VerticalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
	};

	public NavigationViewItemHeader()
	{
		_root.Child = _presenter;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		HorizontalAlignment = HorizontalAlignment.Stretch;
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void PresentContent(object? content)
	{
		_presenter.ContentTemplate = ContentTemplate;
		_presenter.ContentTemplateSelector = ContentTemplateSelector;
		_presenter.Content = content!;
	}

	internal override void OnAttached() =>
		_root.Visibility = IsCompactMode ? Visibility.Collapsed : Visibility.Visible;
}

public class NavigationViewItemSeparator : NavigationViewItemBase
{
	readonly Border _line = new Border { Height = 1, Margin = new Thickness(4, 2, 4, 2) };

	public NavigationViewItemSeparator()
	{
		_line.Background = FluentBrush.Get(this, "DividerStrokeColorDefaultBrush");
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _line);
		HorizontalAlignment = HorizontalAlignment.Stretch;
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _line };

	internal override void PresentContent(object? content)
	{
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme) =>
		_line.Background = FluentBrush.Get(this, "DividerStrokeColorDefaultBrush");
}
