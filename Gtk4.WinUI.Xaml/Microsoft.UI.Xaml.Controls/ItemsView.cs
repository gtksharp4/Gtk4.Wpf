using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

public enum ItemsViewSelectionMode
{
	None = 0,
	Single = 1,
	Multiple = 2,
	Extended = 3,
}

public sealed class ItemsViewItemInvokedEventArgs
{
	internal ItemsViewItemInvokedEventArgs(object invokedItem)
	{
		InvokedItem = invokedItem;
	}

	public object InvokedItem { get; }
}

public sealed class ItemsViewSelectionChangedEventArgs
{
	internal ItemsViewSelectionChangedEventArgs()
	{
	}
}

/// <summary>
/// A scrolling collection view: an <see cref="ItemsRepeater"/> (so <see cref="Layout"/> and <see cref="ItemTemplate"/>
/// work as there; the default layout is a <see cref="StackLayout"/>) inside a scroll viewer, with an item selection
/// and item invocation. The selection is tracked on the template root of each item; the items are not wrapped in an
/// <see cref="ItemContainer"/> (which draws the selection chrome in WinUI), so a selected item has no visual of its
/// own. The items scroll in a <see cref="ScrollView"/> (the ScrollView property), and the item transition provider
/// is passed to the inner repeater (ItemsView.Transitions.cs).
/// </summary>
public partial class ItemsView : Control
{
	readonly ItemsRepeater _repeater = new ItemsRepeater();
	readonly List<UIElement> _selected = new List<UIElement>();
	UIElement? _anchor;
	TypedEventHandler<ItemsView, ItemsViewItemInvokedEventArgs>? _itemInvoked;
	TypedEventHandler<ItemsView, ItemsViewSelectionChangedEventArgs>? _selectionChanged;

	public ItemsView()
	{
		_scrollView.ContentOrientation = ScrollingContentOrientation.Both;
		_scrollView.Content = _repeater;
		SetValue(ScrollViewProperty, _scrollView);
		((HostedPanel)_repeater.Peer).MinimumIsNatural = true;
		_repeater.ElementPrepared += (s, e) => e.Element.Tapped += OnElementTapped;
		_repeater.ElementClearing += OnElementClearing;
		ContentHost.Set(this, (WpfC.ContentControl)Peer, _scrollView);
		var host = (WpfC.ContentControl)Peer;
		host.HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
		host.VerticalContentAlignment = Wpf.VerticalAlignment.Stretch;
	}

	public static DependencyProperty CurrentItemIndexProperty { get; } = DependencyProperty.Register(
		nameof(CurrentItemIndex), typeof(int), typeof(ItemsView), new PropertyMetadata(-1));

	public static DependencyProperty IsItemInvokedEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsItemInvokedEnabled), typeof(bool), typeof(ItemsView), new PropertyMetadata(false));

	public static DependencyProperty ItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplate), typeof(IElementFactory), typeof(ItemsView),
		new PropertyMetadata(null!, (d, e) => ((ItemsView)d)._repeater.ItemTemplate = e.NewValue));

	public static DependencyProperty ItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(ItemsSource), typeof(object), typeof(ItemsView),
		new PropertyMetadata(null!, (d, e) => ((ItemsView)d)._repeater.ItemsSource = e.NewValue));

	public static DependencyProperty LayoutProperty { get; } = DependencyProperty.Register(
		nameof(Layout), typeof(Layout), typeof(ItemsView),
		new PropertyMetadata(null!, (d, e) => ((ItemsView)d)._repeater.Layout = (Layout)e.NewValue));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(object), typeof(ItemsView), new PropertyMetadata(null!));

	public static DependencyProperty SelectionModeProperty { get; } = DependencyProperty.Register(
		nameof(SelectionMode), typeof(ItemsViewSelectionMode), typeof(ItemsView),
		new PropertyMetadata(ItemsViewSelectionMode.Single, OnSelectionModeChanged));

	public int CurrentItemIndex
	{
		get => (int)GetValue(CurrentItemIndexProperty);
		private set => SetValue(CurrentItemIndexProperty, value);
	}

	/// <summary>When true, a tap on an item raises <see cref="ItemInvoked"/>.</summary>
	public bool IsItemInvokedEnabled
	{
		get => (bool)GetValue(IsItemInvokedEnabledProperty);
		set => SetValue(IsItemInvokedEnabledProperty, value);
	}

	public IElementFactory ItemTemplate
	{
		get => (IElementFactory)GetValue(ItemTemplateProperty);
		set => SetValue(ItemTemplateProperty, value);
	}

	public object ItemsSource
	{
		get => GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
	}

	public Layout Layout
	{
		get => (Layout)GetValue(LayoutProperty) ?? _repeater.Layout;
		set => SetValue(LayoutProperty, value);
	}

	public object SelectedItem
	{
		get => GetValue(SelectedItemProperty);
		private set => SetValue(SelectedItemProperty, value);
	}

	/// <summary>The selected items in item order.</summary>
	public IReadOnlyList<object> SelectedItems => SelectedIndexes().Select(i => _repeater.ItemsSourceView.GetAt(i)).ToList();

	public ItemsViewSelectionMode SelectionMode
	{
		get => (ItemsViewSelectionMode)GetValue(SelectionModeProperty);
		set => SetValue(SelectionModeProperty, value);
	}

	public event TypedEventHandler<ItemsView, ItemsViewItemInvokedEventArgs> ItemInvoked
	{
		add => _itemInvoked += value;
		remove => _itemInvoked -= value;
	}

	public event TypedEventHandler<ItemsView, ItemsViewSelectionChangedEventArgs> SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _scrollView };

	public bool IsSelected(int itemIndex) =>
		_repeater.TryGetElement(itemIndex) is { } element && _selected.Contains(element);

	public void Select(int itemIndex)
	{
		var element = Element(itemIndex);
		if (SelectionMode == ItemsViewSelectionMode.None || _selected.Contains(element))
			return;
		var next = SelectionMode == ItemsViewSelectionMode.Single ? new List<UIElement>() : _selected.ToList();
		next.Add(element);
		Apply(next);
	}

	public void Deselect(int itemIndex)
	{
		var element = Element(itemIndex);
		if (_selected.Contains(element))
			Apply(_selected.Where(e => e != element).ToList());
	}

	public void SelectAll()
	{
		if (SelectionMode is ItemsViewSelectionMode.Multiple or ItemsViewSelectionMode.Extended)
			Apply(Enumerable.Range(0, _repeater.ItemsSourceView?.Count ?? 0).Select(i => _repeater.TryGetElement(i)).ToList());
	}

	public void DeselectAll() => Apply(new List<UIElement>());

	public void InvertSelection()
	{
		if (SelectionMode is ItemsViewSelectionMode.Multiple or ItemsViewSelectionMode.Extended)
			Apply(Enumerable.Range(0, _repeater.ItemsSourceView?.Count ?? 0)
				.Select(i => _repeater.TryGetElement(i)).Where(e => !_selected.Contains(e)).ToList());
	}

	UIElement Element(int index) =>
		_repeater.TryGetElement(index) ?? throw new ArgumentOutOfRangeException(nameof(index));

	List<int> SelectedIndexes() => _selected.Select(e => _repeater.GetElementIndex(e)).Where(i => i >= 0).OrderBy(i => i).ToList();

	void Apply(List<UIElement> next)
	{
		if (next.Count == _selected.Count && next.All(_selected.Contains))
			return;
		_selected.Clear();
		_selected.AddRange(next.OrderBy(e => _repeater.GetElementIndex(e)));
		var indexes = SelectedIndexes();
		SelectedItem = indexes.Count > 0 ? _repeater.ItemsSourceView.GetAt(indexes[0]) : null!;
		_selectionChanged?.Invoke(this, new ItemsViewSelectionChangedEventArgs());
	}

	void OnElementClearing(ItemsRepeater sender, ItemsRepeaterElementClearingEventArgs e)
	{
		e.Element.Tapped -= OnElementTapped;
		if (_selected.Contains(e.Element))
			Apply(_selected.Where(x => x != e.Element).ToList());
		if (ReferenceEquals(_anchor, e.Element))
			_anchor = null;
	}

	void OnElementTapped(object sender, Input.TappedRoutedEventArgs e)
	{
		var modifiers = WpfInput.Keyboard.Modifiers;
		HandleElementTap((UIElement)sender,
			(modifiers & WpfInput.ModifierKeys.Control) != 0, (modifiers & WpfInput.ModifierKeys.Shift) != 0);
	}

	/// <summary>A tap on an item: invoke it, set the current item and change the selection by the mode.</summary>
	internal void HandleElementTap(UIElement element, bool control, bool shift)
	{
		int index = _repeater.GetElementIndex(element);
		if (index < 0)
			return;
		CurrentItemIndex = index;
		if (IsItemInvokedEnabled)
			_itemInvoked?.Invoke(this, new ItemsViewItemInvokedEventArgs(_repeater.ItemsSourceView.GetAt(index)));
		switch (SelectionMode)
		{
			case ItemsViewSelectionMode.Single:
				Apply(new List<UIElement> { element });
				_anchor = element;
				break;
			case ItemsViewSelectionMode.Multiple:
				Apply(Toggle(element));
				_anchor = element;
				break;
			case ItemsViewSelectionMode.Extended:
				if (shift && _anchor != null)
				{
					int from = _repeater.GetElementIndex(_anchor);
					Apply(Enumerable.Range(Math.Min(from, index), Math.Abs(index - from) + 1)
						.Select(i => _repeater.TryGetElement(i)).ToList());
				}
				else if (control)
				{
					Apply(Toggle(element));
					_anchor = element;
				}
				else
				{
					Apply(new List<UIElement> { element });
					_anchor = element;
				}
				break;
		}
	}

	List<UIElement> Toggle(UIElement element) =>
		_selected.Contains(element) ? _selected.Where(e => e != element).ToList() : _selected.Concat(new[] { element }).ToList();

	static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var view = (ItemsView)d;
		var mode = (ItemsViewSelectionMode)e.NewValue;
		if (mode == ItemsViewSelectionMode.None)
			view.Apply(new List<UIElement>());
		else if (mode == ItemsViewSelectionMode.Single && view._selected.Count > 1)
			view.Apply(view._selected.Take(1).ToList());
		view._anchor = null;
	}
}
