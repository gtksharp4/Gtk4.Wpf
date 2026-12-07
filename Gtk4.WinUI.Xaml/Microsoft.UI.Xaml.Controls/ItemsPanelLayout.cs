using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// What <see cref="ItemsStackPanel"/> and <see cref="ItemsWrapGrid"/> report about their children: the range in view
/// (found from the viewport of the scroll viewer the panel is in), the scrolling direction, and the realized range
/// (these panels realize every child, so the cache range is the whole range and CacheLength is stored).
/// </summary>
sealed class ItemsPanelLayout
{
	readonly Panel _panel;
	readonly Func<Orientation> _orientation;
	WpfC.ScrollViewer? _scroller;
	ScrollViewer? _owner;
	PanelScrollingDirection _direction;

	public ItemsPanelLayout(Panel panel, Func<Orientation> orientation)
	{
		_panel = panel;
		_orientation = orientation;
		panel.Peer.Loaded += (s, e) => Attach();
		panel.Peer.Unloaded += (s, e) => Detach();
	}

	public PanelScrollingDirection ScrollingDirection => _direction;

	public int FirstCacheIndex => _panel.Children.Count > 0 ? 0 : -1;

	public int LastCacheIndex => _panel.Children.Count - 1;

	void Attach()
	{
		Detach();
		for (var node = _panel as FrameworkElement; node != null && _scroller == null;
			node = node.ParentCore as FrameworkElement)
		{
			_scroller = node.Peer as WpfC.ScrollViewer;
			_owner = _scroller != null ? node as ScrollViewer : null;
		}
		if (_scroller != null)
			_scroller.ScrollChanged += OnScrolled;
	}

	void Detach()
	{
		if (_scroller != null)
			_scroller.ScrollChanged -= OnScrolled;
		_scroller = null;
		_owner = null;
		_direction = PanelScrollingDirection.None;
	}

	void OnScrolled(object? sender, WpfC.ScrollChangedEventArgs e)
	{
		double change = _orientation() == Orientation.Vertical ? e.VerticalChange : e.HorizontalChange;
		if (change > 0)
			_direction = PanelScrollingDirection.Forward;
		else if (change < 0)
			_direction = PanelScrollingDirection.Backward;
	}

	/// <summary>The first and last child index that show in the viewport; -1 for both when none does.</summary>
	public (int First, int Last) Visible()
	{
		int count = _panel.Children.Count;
		if (count == 0 || !_panel.Peer.IsLoaded || _panel.Peer.ActualWidth <= 0)
			return (-1, -1);
		bool vertical = _orientation() == Orientation.Vertical;
		double from = double.NegativeInfinity, to = double.PositiveInfinity;
		if (_scroller != null && (_owner?.ContentPeerForBounds ?? _scroller.Content) is Wpf.FrameworkElement content
			&& content.HasBackingWidget
			&& _panel.Peer.Widget.ComputeBounds(content.Widget, out var origin))
		{
			double offset = vertical ? _scroller.VerticalOffset : _scroller.HorizontalOffset;
			double viewport = vertical ? _scroller.ViewportHeight : _scroller.ViewportWidth;
			double start = vertical ? origin.Y : origin.X;
			from = offset - start;
			to = offset + viewport - start;
		}
		int first = -1, last = -1;
		for (int i = 0; i < count; i++)
		{
			var child = _panel.Children[i];
			if (child.Visibility == Visibility.Collapsed || !child.Peer.HasBackingWidget
				|| !child.Peer.Widget.ComputeBounds(_panel.Peer.Widget, out var b))
				continue;
			double a = vertical ? b.Y : b.X, z = a + (vertical ? b.Height : b.Width);
			if (z <= from || a >= to)
				continue;
			if (first < 0)
				first = i;
			last = i;
		}
		return (first, last);
	}
}

public sealed partial class ItemsStackPanel
{
	ItemsPanelLayout? _layout;

	public static DependencyProperty CacheLengthProperty { get; } = DependencyProperty.Register(
		nameof(CacheLength), typeof(double), typeof(ItemsStackPanel), new PropertyMetadata(4.0));

	public static DependencyProperty GroupHeaderPlacementProperty { get; } = DependencyProperty.Register(
		nameof(GroupHeaderPlacement), typeof(GroupHeaderPlacement), typeof(ItemsStackPanel),
		new PropertyMetadata(GroupHeaderPlacement.Top, (d, e) => ItemsControl.GetItemsOwner((Panel)d)?.RefreshGroupLayout()));

	public static DependencyProperty GroupPaddingProperty { get; } = DependencyProperty.Register(
		nameof(GroupPadding), typeof(Thickness), typeof(ItemsStackPanel),
		new PropertyMetadata(default(Thickness), (d, e) => ItemsControl.GetItemsOwner((Panel)d)?.RefreshGroupLayout()));

	/// <summary>Stored: every container is realized, so there is no cache around the viewport to size.</summary>
	public double CacheLength
	{
		get => (double)GetValue(CacheLengthProperty);
		set => SetValue(CacheLengthProperty, value);
	}

	/// <summary>Whether a group's header sits above (Top) or left of (Left) its items, in the groups of the control.</summary>
	public GroupHeaderPlacement GroupHeaderPlacement
	{
		get => (GroupHeaderPlacement)GetValue(GroupHeaderPlacementProperty);
		set => SetValue(GroupHeaderPlacementProperty, value);
	}

	/// <summary>The space around each group (header and items) of the control.</summary>
	public Thickness GroupPadding
	{
		get => (Thickness)GetValue(GroupPaddingProperty);
		set => SetValue(GroupPaddingProperty, value);
	}

	/// <summary>The index of the first child (every child is realized): 0, or -1 without children.</summary>
	public int FirstCacheIndex => Layout.FirstCacheIndex;

	public int LastCacheIndex => Layout.LastCacheIndex;

	/// <summary>The index of the first child that shows in the viewport, or -1.</summary>
	public int FirstVisibleIndex => Layout.Visible().First;

	public int LastVisibleIndex => Layout.Visible().Last;

	/// <summary>The direction of the latest scroll of the scroll viewer the panel is in.</summary>
	public PanelScrollingDirection ScrollingDirection => Layout.ScrollingDirection;

	ItemsPanelLayout Layout => _layout ??= new ItemsPanelLayout(this, () => Orientation);

	void HookItemsLayout() => _ = Layout;
}

public partial class ItemsWrapGrid
{
	ItemsPanelLayout? _layout;

	public static DependencyProperty AreStickyGroupHeadersEnabledProperty { get; } = DependencyProperty.Register(
		nameof(AreStickyGroupHeadersEnabled), typeof(bool), typeof(ItemsWrapGrid), new PropertyMetadata(true));

	public static DependencyProperty CacheLengthProperty { get; } = DependencyProperty.Register(
		nameof(CacheLength), typeof(double), typeof(ItemsWrapGrid), new PropertyMetadata(4.0));

	public static DependencyProperty GroupHeaderPlacementProperty { get; } = DependencyProperty.Register(
		nameof(GroupHeaderPlacement), typeof(GroupHeaderPlacement), typeof(ItemsWrapGrid),
		new PropertyMetadata(GroupHeaderPlacement.Top, (d, e) => ItemsControl.GetItemsOwner((Panel)d)?.RefreshGroupLayout()));

	public static DependencyProperty GroupPaddingProperty { get; } = DependencyProperty.Register(
		nameof(GroupPadding), typeof(Thickness), typeof(ItemsWrapGrid),
		new PropertyMetadata(default(Thickness), (d, e) => ItemsControl.GetItemsOwner((Panel)d)?.RefreshGroupLayout()));

	/// <summary>Stored only: group headers are not kept in view while their group scrolls.</summary>
	public bool AreStickyGroupHeadersEnabled
	{
		get => (bool)GetValue(AreStickyGroupHeadersEnabledProperty);
		set => SetValue(AreStickyGroupHeadersEnabledProperty, value);
	}

	/// <summary>Stored: every container is realized, so there is no cache around the viewport to size.</summary>
	public double CacheLength
	{
		get => (double)GetValue(CacheLengthProperty);
		set => SetValue(CacheLengthProperty, value);
	}

	public GroupHeaderPlacement GroupHeaderPlacement
	{
		get => (GroupHeaderPlacement)GetValue(GroupHeaderPlacementProperty);
		set => SetValue(GroupHeaderPlacementProperty, value);
	}

	public Thickness GroupPadding
	{
		get => (Thickness)GetValue(GroupPaddingProperty);
		set => SetValue(GroupPaddingProperty, value);
	}

	public int FirstCacheIndex => Layout.FirstCacheIndex;

	public int LastCacheIndex => Layout.LastCacheIndex;

	public int FirstVisibleIndex => Layout.Visible().First;

	public int LastVisibleIndex => Layout.Visible().Last;

	public PanelScrollingDirection ScrollingDirection => Layout.ScrollingDirection;

	// The items flow along Orientation and the control scrolls across it.
	ItemsPanelLayout Layout => _layout ??= new ItemsPanelLayout(this,
		() => Orientation == Orientation.Vertical ? Orientation.Horizontal : Orientation.Vertical);

	void HookItemsLayout() => _ = Layout;
}
