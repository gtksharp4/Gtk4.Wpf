using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Content that reveals commands when it is dragged: right reveals LeftItems, left reveals RightItems, down
/// TopItems, up BottomItems. In Reveal mode a drag of at least <see cref="RevealThreshold"/> opens the items (each
/// <see cref="ItemSize"/> wide or tall) and a tap invokes one; in Execute mode a drag of at least
/// <see cref="ExecuteThreshold"/> invokes the first item at once. <see cref="Close"/> shuts it. The content moves by
/// an offset margin (transforms are not implemented), so it keeps its size while the items show behind it. Touch
/// gestures and animations are not modelled; the mouse drags. A press that does not move outside the open items closes
/// them, and opening one swipe closes the one opened before it. The control listens to its items only while open, so a
/// <see cref="SwipeItems"/> shared through resources does not keep the controls made from a template alive.
/// </summary>
public class SwipeControl : ContentControl
{
	internal const double ItemSize = 68;
	internal const double RevealThreshold = 30;
	internal const double ExecuteThreshold = 100;

	enum Side
	{
		None,
		Left,
		Right,
		Top,
		Bottom,
	}

	readonly Grid _root = new Grid();
	readonly ContentPresenter _content = new ContentPresenter();
	readonly Grid _itemsLayer = new Grid();
	Side _open;
	Side _dragSide;
	bool _dragging;
	global::Windows.Foundation.Point _start;
	SwipeItems? _subscribed;
	static WeakReference<SwipeControl>? s_lastOpen;

	public SwipeControl()
	{
		_root.Children.Add(_itemsLayer);
		_root.Children.Add(_content);
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		PointerPressed += OnPointerPressed;
		PointerMoved += OnPointerMoved;
		PointerReleased += OnPointerReleased;
		Unloaded += (s, e) => Close();
	}

	public static DependencyProperty BottomItemsProperty { get; } = DependencyProperty.Register(
		nameof(BottomItems), typeof(SwipeItems), typeof(SwipeControl), new PropertyMetadata(null!));

	public static DependencyProperty LeftItemsProperty { get; } = DependencyProperty.Register(
		nameof(LeftItems), typeof(SwipeItems), typeof(SwipeControl), new PropertyMetadata(null!));

	public static DependencyProperty RightItemsProperty { get; } = DependencyProperty.Register(
		nameof(RightItems), typeof(SwipeItems), typeof(SwipeControl), new PropertyMetadata(null!));

	public static DependencyProperty TopItemsProperty { get; } = DependencyProperty.Register(
		nameof(TopItems), typeof(SwipeItems), typeof(SwipeControl), new PropertyMetadata(null!));

	public SwipeItems BottomItems
	{
		get => (SwipeItems)GetValue(BottomItemsProperty);
		set => SetValue(BottomItemsProperty, value);
	}

	public SwipeItems LeftItems
	{
		get => (SwipeItems)GetValue(LeftItemsProperty);
		set => SetValue(LeftItemsProperty, value);
	}

	public SwipeItems RightItems
	{
		get => (SwipeItems)GetValue(RightItemsProperty);
		set => SetValue(RightItemsProperty, value);
	}

	public SwipeItems TopItems
	{
		get => (SwipeItems)GetValue(TopItemsProperty);
		set => SetValue(TopItemsProperty, value);
	}

	/// <summary>True while the items of a side are open.</summary>
	internal bool IsOpen => _open != Side.None;

	/// <summary>The Margin offset of the content: x and y of how far it moved.</summary>
	internal global::Windows.Foundation.Point ContentOffset => new global::Windows.Foundation.Point(_content.Margin.Left, _content.Margin.Top);

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	/// <summary>Hides the revealed items and puts the content back.</summary>
	public void Close()
	{
		_open = Side.None;
		_dragging = false;
		Subscribe(null);
		_content.Margin = new Thickness(0);
		_itemsLayer.Children.Clear();
	}

	internal override void PresentContent(object? value)
	{
		_content.ContentTemplate = ContentTemplate;
		_content.ContentTemplateSelector = ContentTemplateSelector;
		_content.Content = value!;
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == LeftItemsProperty || dp == RightItemsProperty || dp == TopItemsProperty || dp == BottomItemsProperty)
			OnItemsChanged();
	}

	void Subscribe(SwipeItems? items)
	{
		if (ReferenceEquals(_subscribed, items))
			return;
		if (_subscribed != null)
			_subscribed.Changed -= OnItemsChanged;
		_subscribed = items;
		if (items != null)
			items.Changed += OnItemsChanged;
	}

	void OnItemsChanged()
	{
		if (_open == Side.None)
			return;
		var items = ItemsOf(_open);
		if (items == null || items.Count == 0)
			Close();
		else
			Show(_open, Extent(_open));
	}

	SwipeItems? ItemsOf(Side side) => side switch
	{
		Side.Left => LeftItems,
		Side.Right => RightItems,
		Side.Top => TopItems,
		Side.Bottom => BottomItems,
		_ => null,
	};

	double Extent(Side side) => (ItemsOf(side)?.Count ?? 0) * ItemSize;

	static bool Horizontal(Side side) => side == Side.Left || side == Side.Right;

	/// <summary>The side a drag of (dx, dy) opens: the dominant axis, and only a side that has items.</summary>
	Side SideFor(double dx, double dy)
	{
		Side side = Math.Abs(dx) >= Math.Abs(dy)
			? (dx > 0 ? Side.Left : dx < 0 ? Side.Right : Side.None)
			: (dy > 0 ? Side.Top : Side.Bottom);
		var items = ItemsOf(side);
		return items == null || items.Count == 0 ? Side.None : side;
	}

	internal void Drag(double dx, double dy)
	{
		var side = _dragSide != Side.None ? _dragSide : SideFor(dx, dy);
		if (side == Side.None)
			return;
		_dragSide = side;
		double distance = Horizontal(side) ? Math.Abs(dx) : Math.Abs(dy);
		bool execute = ItemsOf(side)!.Mode == SwipeMode.Execute;
		Show(side, execute ? distance : Math.Min(distance, Extent(side)));
	}

	/// <summary>Ends a drag of (dx, dy) from the press: opens, executes or closes by the mode and the distance.</summary>
	internal new void Drop(double dx, double dy)
	{
		var side = _dragSide != Side.None ? _dragSide : SideFor(dx, dy);
		_dragSide = Side.None;
		if (side == Side.None)
		{
			Close();
			return;
		}
		double distance = Horizontal(side) ? Math.Abs(dx) : Math.Abs(dy);
		var items = ItemsOf(side)!;
		if (items.Mode == SwipeMode.Execute)
		{
			if (distance >= ExecuteThreshold)
				Invoke(items[0]);
			else
				Close();
		}
		else if (distance >= RevealThreshold)
			Show(side, Extent(side));
		else
			Close();
	}

	/// <summary>Invokes <paramref name="item"/> and then closes or keeps the swipe open as its behaviour says.</summary>
	internal void Invoke(SwipeItem item)
	{
		item.Invoke(this);
		var side = SideOf(item);
		bool execute = side != Side.None && ItemsOf(side)!.Mode == SwipeMode.Execute;
		bool close = item.BehaviorOnInvoked == SwipeBehaviorOnInvoked.Close
			|| (item.BehaviorOnInvoked == SwipeBehaviorOnInvoked.Auto && !execute);
		if (close)
			Close();
		else if (side != Side.None)
			Show(side, Extent(side));
	}

	Side SideOf(SwipeItem item)
	{
		foreach (var side in new[] { Side.Left, Side.Right, Side.Top, Side.Bottom })
		{
			var items = ItemsOf(side);
			if (items == null)
				continue;
			foreach (var candidate in items)
				if (ReferenceEquals(candidate, item))
					return side;
		}
		return Side.None;
	}

	void Show(Side side, double amount)
	{
		_open = amount > 0 ? side : Side.None;
		var items = ItemsOf(side)!;
		_itemsLayer.Children.Clear();
		if (_open == Side.None)
		{
			Subscribe(null);
			_content.Margin = new Thickness(0);
			return;
		}
		Subscribe(items);
		if (s_lastOpen != null && s_lastOpen.TryGetTarget(out var previous) && !ReferenceEquals(previous, this))
			previous.Close();
		s_lastOpen = new WeakReference<SwipeControl>(this);
		var panel = new StackPanel
		{
			Orientation = Horizontal(side) ? Orientation.Horizontal : Orientation.Vertical,
			HorizontalAlignment = side == Side.Right ? HorizontalAlignment.Right
				: Horizontal(side) ? HorizontalAlignment.Left : HorizontalAlignment.Stretch,
			VerticalAlignment = side == Side.Bottom ? VerticalAlignment.Bottom
				: side == Side.Top ? VerticalAlignment.Top : VerticalAlignment.Stretch,
		};
		foreach (var item in items)
			panel.Children.Add(Cell(item, Horizontal(side), items.Mode == SwipeMode.Execute && ReferenceEquals(item, items[0])
				? amount : ItemSize));
		_itemsLayer.Children.Add(panel);
		_content.Margin = side switch
		{
			Side.Left => new Thickness(amount, 0, -amount, 0),
			Side.Right => new Thickness(-amount, 0, amount, 0),
			Side.Top => new Thickness(0, amount, 0, -amount),
			_ => new Thickness(0, -amount, 0, amount),
		};
	}

	UIElement Cell(SwipeItem item, bool horizontal, double length)
	{
		var stack = new StackPanel
		{
			HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
		};
		var foreground = item.Foreground ?? FluentBrush.Get(this, "TextFillColorPrimaryBrush");
		var icon = IconSourceElements.Create(item.IconSource);
		if (icon is IconElement iconElement)
		{
			iconElement.Foreground = foreground;
			stack.Children.Add(iconElement);
		}
		if (!string.IsNullOrEmpty(item.Text))
			stack.Children.Add(new TextBlock { Text = item.Text, FontSize = 12, Foreground = foreground });
		var cell = new Border
		{
			Background = item.Background ?? FluentBrush.Get(this, "ControlFillColorDefaultBrush"),
			Width = horizontal ? Math.Max(length, 0) : double.NaN,
			Height = horizontal ? double.NaN : ItemSize,
			Child = stack,
		};
		cell.Tapped += (s, e) => Invoke(item);
		return cell;
	}

	bool InsideItems(global::Windows.Foundation.Point p)
	{
		double extent = Extent(_open);
		return _open switch
		{
			Side.Left => p.X < extent,
			Side.Right => p.X > ActualWidth - extent,
			Side.Top => p.Y < extent,
			_ => p.Y > ActualHeight - extent,
		};
	}

	void OnPointerPressed(object sender, PointerRoutedEventArgs e)
	{
		_dragging = true;
		_dragSide = Side.None;
		_start = e.GetCurrentPoint(this).Position;
	}

	void OnPointerMoved(object sender, PointerRoutedEventArgs e)
	{
		if (!_dragging)
			return;
		var p = e.GetCurrentPoint(this).Position;
		Drag(p.X - _start.X, p.Y - _start.Y);
	}

	void OnPointerReleased(object sender, PointerRoutedEventArgs e)
	{
		if (!_dragging)
			return;
		_dragging = false;
		var p = e.GetCurrentPoint(this).Position;
		if (p.X == _start.X && p.Y == _start.Y && _dragSide == Side.None)
		{
			if (IsOpen && !InsideItems(p))
				Close();
			return;
		}
		Drop(p.X - _start.X, p.Y - _start.Y);
	}
}
