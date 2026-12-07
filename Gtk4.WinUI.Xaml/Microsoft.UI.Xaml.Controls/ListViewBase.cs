using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The shared base of ListView and GridView: selection modes, item click, header and footer, scrolling. Pointer taps
/// on a container select it (Extended mode honours Ctrl to toggle and Shift to extend from the anchor). Keyboard
/// selection, drag and reorder, incremental loading, grouping and the multi-select checkbox are not
/// implemented.
/// </summary>
public partial class ListViewBase : Selector
{
	readonly SelectedItemList _selectedItems;
	ItemClickEventHandler? _itemClick;
	int _anchor = -1;

	protected ListViewBase()
	{
		_selectedItems = new SelectedItemList(this);
		var scroll = (WpfC.ScrollViewer)Peer;
		scroll.HorizontalScrollBarVisibility = WpfC.ScrollBarVisibility.Disabled;
		scroll.VerticalScrollBarVisibility = WpfC.ScrollBarVisibility.Auto;
	}

	public static DependencyProperty SelectionModeProperty { get; } = DependencyProperty.Register(
		nameof(SelectionMode), typeof(ListViewSelectionMode), typeof(ListViewBase),
		new PropertyMetadata(ListViewSelectionMode.Single, OnSelectionModeChanged));

	public static DependencyProperty IsItemClickEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsItemClickEnabled), typeof(bool), typeof(ListViewBase), new PropertyMetadata(false));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(ListViewBase), new PropertyMetadata(null!, OnHeaderFooterChanged));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(ListViewBase),
		new PropertyMetadata(null!, OnHeaderFooterChanged));

	public static DependencyProperty FooterProperty { get; } = DependencyProperty.Register(
		nameof(Footer), typeof(object), typeof(ListViewBase), new PropertyMetadata(null!, OnHeaderFooterChanged));

	public static DependencyProperty FooterTemplateProperty { get; } = DependencyProperty.Register(
		nameof(FooterTemplate), typeof(DataTemplate), typeof(ListViewBase),
		new PropertyMetadata(null!, OnHeaderFooterChanged));

	public ListViewSelectionMode SelectionMode
	{
		get => (ListViewSelectionMode)GetValue(SelectionModeProperty);
		set => SetValue(SelectionModeProperty, value);
	}

	/// <summary>When true, a tap on an item raises <see cref="ItemClick"/> (and still selects it).</summary>
	public bool IsItemClickEnabled
	{
		get => (bool)GetValue(IsItemClickEnabledProperty);
		set => SetValue(IsItemClickEnabledProperty, value);
	}

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public object Footer
	{
		get => GetValue(FooterProperty);
		set => SetValue(FooterProperty, value);
	}

	public DataTemplate FooterTemplate
	{
		get => (DataTemplate)GetValue(FooterTemplateProperty);
		set => SetValue(FooterTemplateProperty, value);
	}

	/// <summary>The selected items in item order; adding or removing here changes the selection.</summary>
	public IList<object> SelectedItems => _selectedItems;

	public event ItemClickEventHandler ItemClick
	{
		add => _itemClick += value;
		remove => _itemClick -= value;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.ScrollViewer();

	internal override bool AllowsMultipleSelection =>
		SelectionMode == ListViewSelectionMode.Multiple || SelectionMode == ListViewSelectionMode.Extended;

	internal override bool SelectionEnabled => SelectionMode != ListViewSelectionMode.None;

	/// <summary>The container type of this view; ListView and GridView return their own item type.</summary>
	internal virtual bool IsContainer(object item) => false;

	internal virtual SelectorItem NewContainer() => throw new NotSupportedException();

	protected override bool IsItemItsOwnContainerOverride(object item) => IsContainer(item);

	protected override DependencyObject GetContainerForItemOverride() => NewContainer();

	internal override void OnContainerAdded(DependencyObject container, object item, int index)
	{
		base.OnContainerAdded(container, item, index);
		if (container is SelectorItem focusable && index == _focusIndex)
			focusable.KeyFocused = true;
		((UIElement)container).Tapped += OnContainerTapped;
		RaiseContainerContentChanging(container, item, index, false);
	}

	protected override void ClearContainerForItemOverride(DependencyObject element, object item)
	{
		((UIElement)element).Tapped -= OnContainerTapped;
		RaiseContainerContentChanging(element, item, IndexFromContainer(element), true);
		base.ClearContainerForItemOverride(element, item);
	}

	void OnContainerTapped(object sender, TappedRoutedEventArgs e)
	{
		var modifiers = Wpf.Input.Keyboard.Modifiers;
		HandleContainerTap((DependencyObject)sender,
			(modifiers & Wpf.Input.ModifierKeys.Control) != 0, (modifiers & Wpf.Input.ModifierKeys.Shift) != 0);
	}

	/// <summary>The tap logic: ItemClick, then the selection change for the current mode.</summary>
	internal void HandleContainerTap(DependencyObject container, bool control, bool shift)
	{
		int index = IndexFromContainer(container);
		if (index < 0)
			return;
		if (SemanticZoomOwner?.ZoomFromTap(this, Items[index]) == true)
			return;
		_focusIndex = index;
		if (IsItemClickEnabled)
			_itemClick?.Invoke(this, new ItemClickEventArgs { ClickedItem = Items[index], OriginalSource = container });
		var selected = SelectedIndexes;
		switch (SelectionMode)
		{
			case ListViewSelectionMode.Single:
				SetSelection(new[] { index });
				_anchor = index;
				break;
			case ListViewSelectionMode.Multiple:
				SetSelection(selected.Contains(index) ? selected.Where(i => i != index) : selected.Concat(new[] { index }));
				_anchor = index;
				break;
			case ListViewSelectionMode.Extended:
				if (shift && _anchor >= 0)
					SetSelection(Enumerable.Range(Math.Min(_anchor, index), Math.Abs(index - _anchor) + 1));
				else if (control)
				{
					SetSelection(selected.Contains(index) ? selected.Where(i => i != index) : selected.Concat(new[] { index }));
					_anchor = index;
				}
				else
				{
					SetSelection(new[] { index });
					_anchor = index;
				}
				break;
		}
	}

	public void SelectAll()
	{
		if (AllowsMultipleSelection)
			SetSelection(Enumerable.Range(0, Items.Count));
	}

	public void ScrollIntoView(object item) => ScrollIntoView(item, ScrollIntoViewAlignment.Default);

	/// <summary>
	/// Scrolls the item's container into view (to the leading edge for <see cref="ScrollIntoViewAlignment.Leading"/>).
	/// There are no virtualised containers to realise first. Before the control is loaded the scroll waits for it.
	/// </summary>
	public void ScrollIntoView(object item, ScrollIntoViewAlignment alignment)
	{
		if (item != null && ItemsPanelRoot is OrientedVirtualizingPanel { Owner: not null } virtualPanel
			&& Items.IndexOf(item) is var at and >= 0 && !IsRealized(at))
		{
			virtualPanel.ScrollItemIntoView(at, alignment == ScrollIntoViewAlignment.Leading);
			return;
		}
		if (item == null || ContainerFromItem(item) is not UIElement container)
			return;
		if (TryScrollTo(container, alignment))
			return;
		if (Peer.IsLoaded)
			return;
		void OnLoaded(object? s, Wpf.RoutedEventArgs e)
		{
			Peer.Loaded -= OnLoaded;
			Peer.Dispatcher.BeginInvoke(
				new Action(() => TryScrollTo(container, alignment)), Wpf.Threading.DispatcherPriority.ApplicationIdle);
		}
		Peer.Loaded += OnLoaded;
	}

	bool TryScrollTo(UIElement container, ScrollIntoViewAlignment alignment)
	{
		var scroll = (WpfC.ScrollViewer)Peer;
		if (!container.Peer.IsLoaded || !Presenter.Peer.IsLoaded
			|| !container.Peer.Widget.ComputeBounds(Presenter.Peer.Widget, out var bounds))
			return false;
		double Target(double start, double size, double offset, double viewport) =>
			alignment == ScrollIntoViewAlignment.Leading || start < offset ? start
				: start + size > offset + viewport ? start + size - viewport : offset;
		scroll.ScrollToVerticalOffset(Target(bounds.Y, bounds.Height, scroll.VerticalOffset, scroll.ViewportHeight));
		scroll.ScrollToHorizontalOffset(Target(bounds.X, bounds.Width, scroll.HorizontalOffset, scroll.ViewportWidth));
		return true;
	}

	static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (ListViewBase)d;
		var mode = (ListViewSelectionMode)e.NewValue;
		if (mode == ListViewSelectionMode.None)
			owner.SetSelection(Array.Empty<int>());
		else if (mode == ListViewSelectionMode.Single && owner.SelectedIndexes.Count > 1)
			owner.SetSelection(owner.SelectedIndexes.Take(1).ToList());
		owner._anchor = -1;
		owner.RefreshItemStates();
	}

	static void OnHeaderFooterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (ListViewBase)d;
		var presenter = owner.Presenter;
		presenter.Header = owner.Header;
		presenter.HeaderTemplate = owner.HeaderTemplate;
		presenter.Footer = owner.Footer;
		presenter.FooterTemplate = owner.FooterTemplate;
		owner.ApplyHeaderFooterTransitions();
	}

	sealed class SelectedItemList : IList<object>
	{
		readonly ListViewBase _owner;

		public SelectedItemList(ListViewBase owner)
		{
			_owner = owner;
		}

		IEnumerable<object> Current => _owner.SelectedIndexes.Select(i => _owner.Items[i]);

		public int Count => _owner.SelectedIndexes.Count;

		public bool IsReadOnly => false;

		public object this[int index]
		{
			get => _owner.Items[_owner.SelectedIndexes[index]];
			set => throw new NotSupportedException();
		}

		public void Add(object item)
		{
			int at = _owner.Items.IndexOf(item);
			if (at < 0)
				return;
			// Single mode: the added item replaces the selection, as in WinUI.
			_owner.SetSelection(_owner.AllowsMultipleSelection
				? _owner.SelectedIndexes.Concat(new[] { at })
				: new[] { at });
		}

		public bool Remove(object item)
		{
			int at = _owner.Items.IndexOf(item);
			if (at < 0 || !_owner.SelectedIndexes.Contains(at))
				return false;
			_owner.SetSelection(_owner.SelectedIndexes.Where(i => i != at));
			return true;
		}

		public void Clear() => _owner.SetSelection(Array.Empty<int>());

		public bool Contains(object item) => Current.Contains(item);

		public int IndexOf(object item) => Current.ToList().IndexOf(item);

		public void CopyTo(object[] array, int arrayIndex) => Current.ToList().CopyTo(array, arrayIndex);

		public void Insert(int index, object item) => Add(item);

		public void RemoveAt(int index) => Remove(this[index]);

		public IEnumerator<object> GetEnumerator() => Current.ToList().GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}
}

public class ListView : ListViewBase
{
	public ListView()
	{
	}

	internal override Panel CreateDefaultPanel() => new ItemsStackPanel();

	internal override bool IsContainer(object item) => item is ListViewItem;

	internal override SelectorItem NewContainer() => new ListViewItem();
}

public class GridView : ListViewBase
{
	public GridView()
	{
	}

	internal override Panel CreateDefaultPanel() => new ItemsWrapGrid { Orientation = Orientation.Horizontal };

	internal override bool IsContainer(object item) => item is GridViewItem;

	internal override SelectorItem NewContainer() => new GridViewItem();
}

/// <summary>A row of a ListView: Fluent padding (16,0,12,0), 88 pixel minimum width and 40 pixel minimum height.</summary>
public partial class ListViewItem : SelectorItem
{
	public ListViewItem()
	{
		RefreshStyle();
	}
}

/// <summary>A tile of a GridView (Fluent margin 0,0,4,4).</summary>
public partial class GridViewItem : SelectorItem
{
	public GridViewItem()
	{
		RefreshStyle();
	}
}
