using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// A column of items of which the selected one sits in the middle row: the picker column of a date or time picker.
/// The rows are <see cref="LoopingSelectorItem"/>s on a <see cref="LoopingSelectorPanel"/>; as many rows as fit the
/// height are shown (an odd number, the selected item in the middle one), each <see cref="ItemHeight"/> tall and
/// <see cref="ItemWidth"/> wide (the control's width while that is 0). With <see cref="ShouldLoop"/> the rows beyond
/// the first and last item show the other end, otherwise they are empty. Tapping a row, the pointer wheel and the Up,
/// Down, Home and End keys select. The layer moves the selection in steps: the rows are not scrolled smoothly.
/// </summary>
public sealed class LoopingSelector : Control
{
	readonly Grid _root = new Grid();
	readonly LoopingSelectorPanel _panel = new LoopingSelectorPanel();
	readonly List<LoopingSelectorItem> _rows = new List<LoopingSelectorItem>();
	SelectionChangedEventHandler? _selectionChanged;
	INotifyCollectionChanged? _observed;
	bool _syncing;

	internal LoopingSelector()
	{
		SetValue(ItemsProperty, new List<object>());
		_root.Children.Add(_panel);
		_root.SizeChanged += (s, e) => Rebuild();
		var peer = (global::System.Windows.Controls.ContentControl)Peer;
		peer.HorizontalContentAlignment = global::System.Windows.HorizontalAlignment.Stretch;
		peer.VerticalContentAlignment = global::System.Windows.VerticalAlignment.Stretch;
		ContentHost.Set(this, peer, _root);
		Rebuild();
	}

	public static DependencyProperty ItemHeightProperty { get; } = DependencyProperty.Register(
		nameof(ItemHeight), typeof(int), typeof(LoopingSelector), new PropertyMetadata(40));

	public static DependencyProperty ItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplate), typeof(DataTemplate), typeof(LoopingSelector), new PropertyMetadata(null!));

	public static DependencyProperty ItemWidthProperty { get; } = DependencyProperty.Register(
		nameof(ItemWidth), typeof(int), typeof(LoopingSelector), new PropertyMetadata(0));

	public static DependencyProperty ItemsProperty { get; } = DependencyProperty.Register(
		nameof(Items), typeof(IList<object>), typeof(LoopingSelector), new PropertyMetadata(null!));

	public static DependencyProperty SelectedIndexProperty { get; } = DependencyProperty.Register(
		nameof(SelectedIndex), typeof(int), typeof(LoopingSelector), new PropertyMetadata(-1));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(object), typeof(LoopingSelector), new PropertyMetadata(null!));

	public static DependencyProperty ShouldLoopProperty { get; } = DependencyProperty.Register(
		nameof(ShouldLoop), typeof(bool), typeof(LoopingSelector), new PropertyMetadata(true));

	/// <summary>The height of a row; 40 until set.</summary>
	public int ItemHeight
	{
		get => (int)GetValue(ItemHeightProperty);
		set => SetValue(ItemHeightProperty, value);
	}

	public DataTemplate ItemTemplate
	{
		get => (DataTemplate)GetValue(ItemTemplateProperty);
		set => SetValue(ItemTemplateProperty, value);
	}

	/// <summary>The width of a row; 0 (the default) makes the rows as wide as the control.</summary>
	public int ItemWidth
	{
		get => (int)GetValue(ItemWidthProperty);
		set => SetValue(ItemWidthProperty, value);
	}

	public IList<object> Items
	{
		get => (IList<object>)GetValue(ItemsProperty);
		set => SetValue(ItemsProperty, value);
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

	public bool ShouldLoop
	{
		get => (bool)GetValue(ShouldLoopProperty);
		set => SetValue(ShouldLoopProperty, value);
	}

	public event SelectionChangedEventHandler SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	/// <summary>The rows from top to bottom (tests).</summary>
	internal IReadOnlyList<LoopingSelectorItem> Rows => _rows;

	internal LoopingSelectorPanel Panel => _panel;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (_syncing)
			return;
		if (dp == SelectedIndexProperty)
		{
			var items = Items;
			int index = (int)value!;
			var oldItem = SelectedItem;
			var newItem = items != null && index >= 0 && index < items.Count ? items[index] : null;
			if (items != null && index >= items.Count)
			{
				Sync(() => SelectedIndex = -1);
				newItem = null;
			}
			Sync(() => SelectedItem = newItem!);
			RaiseSelectionChanged(oldItem, newItem);
			Rebuild();
		}
		else if (dp == SelectedItemProperty)
		{
			var items = Items;
			int index = value == null || items == null ? -1 : items.IndexOf(value);
			if (index != SelectedIndex)
			{
				var old = items != null && SelectedIndex >= 0 && SelectedIndex < items.Count ? items[SelectedIndex] : null;
				Sync(() => SelectedIndex = index);
				if (index < 0)
					Sync(() => SelectedItem = null!);
				RaiseSelectionChanged(old, index < 0 ? null : value);
			}
			Rebuild();
		}
		else if (dp == ItemsProperty)
		{
			Observe(value as IList<object>);
			Sync(() => SelectedIndex = -1);
			Sync(() => SelectedItem = null!);
			Rebuild();
		}
		else if (dp == ItemHeightProperty || dp == ItemWidthProperty || dp == ItemTemplateProperty
			|| dp == ShouldLoopProperty)
			Rebuild();
	}

	protected override void OnKeyDown(KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled)
			return;
		var items = Items;
		if (items == null || items.Count == 0)
			return;
		int index = SelectedIndex;
		switch (e.Key)
		{
			case global::Windows.System.VirtualKey.Up: Move(-1); break;
			case global::Windows.System.VirtualKey.Down: Move(1); break;
			case global::Windows.System.VirtualKey.Home: SelectedIndex = 0; break;
			case global::Windows.System.VirtualKey.End: SelectedIndex = items.Count - 1; break;
			default: return;
		}
		e.Handled = true;
	}

	protected override void OnPointerWheelChanged(PointerRoutedEventArgs e)
	{
		base.OnPointerWheelChanged(e);
		int delta = e.GetCurrentPoint(this).Properties.MouseWheelDelta;
		if (delta == 0)
			return;
		Move(delta > 0 ? -1 : 1);
		e.Handled = true;
	}

	/// <summary>Selects the item <paramref name="steps"/> rows away, wrapping when the selector loops.</summary>
	internal void Move(int steps)
	{
		var items = Items;
		if (items == null || items.Count == 0)
			return;
		int target = (SelectedIndex < 0 ? 0 : SelectedIndex) + steps;
		if (SelectedIndex < 0)
			target = steps > 0 ? 0 : items.Count - 1;
		SelectedIndex = ShouldLoop ? Wrap(target, items.Count) : Math.Max(0, Math.Min(items.Count - 1, target));
	}

	static int Wrap(int index, int count) => ((index % count) + count) % count;

	void Sync(Action change)
	{
		bool was = _syncing;
		_syncing = true;
		try { change(); }
		finally { _syncing = was; }
	}

	void Observe(IList<object>? items)
	{
		if (_observed != null)
			_observed.CollectionChanged -= OnItemsChanged;
		_observed = items as INotifyCollectionChanged;
		if (_observed != null)
			_observed.CollectionChanged += OnItemsChanged;
	}

	void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		var items = Items;
		if (SelectedIndex >= (items?.Count ?? 0))
		{
			Sync(() => SelectedIndex = -1);
			Sync(() => SelectedItem = null!);
		}
		Rebuild();
	}

	void RaiseSelectionChanged(object? removed, object? added)
	{
		if (ReferenceEquals(removed, added) || _selectionChanged == null)
			return;
		var removedList = removed == null ? new List<object>() : new List<object> { removed };
		var addedList = added == null ? new List<object>() : new List<object> { added };
		_selectionChanged(this, new SelectionChangedEventArgs(removedList, addedList));
	}

	// Fills the rows for the current height: an odd number of rows, the selected (or first) item in the middle one.
	void Rebuild()
	{
		int rowHeight = Math.Max(1, ItemHeight);
		double height = _root.ActualHeight;
		int count = height > 0 ? (int)Math.Floor(height / rowHeight) : 1;
		count = Math.Max(1, count % 2 == 0 ? count - 1 : count);
		double width = ItemWidth > 0 ? ItemWidth : _root.ActualWidth;
		while (_rows.Count > count)
		{
			var extra = _rows[_rows.Count - 1];
			_rows.RemoveAt(_rows.Count - 1);
			_panel.Children.Remove(extra);
		}
		while (_rows.Count < count)
		{
			var row = new LoopingSelectorItem { Selector = this };
			row.Tapped += OnRowTapped;
			_rows.Add(row);
			_panel.Children.Add(row);
		}
		_panel.SetRowHeight(rowHeight);
		var items = Items;
		int n = items?.Count ?? 0;
		int middle = count / 2;
		int anchor = Math.Max(0, SelectedIndex);
		for (int i = 0; i < count; i++)
		{
			var row = _rows[i];
			int index = anchor + (i - middle);
			if (n == 0)
				index = -1;
			else if (ShouldLoop)
				index = Wrap(index, n);
			else if (index < 0 || index >= n)
				index = -1;
			row.ItemIndex = index;
			row.Height = rowHeight;
			if (width > 0)
				row.Width = width;
			Canvas.SetTop(row, i * rowHeight);
			Canvas.SetLeft(row, 0);
			row.ContentTemplate = ItemTemplate;
			row.Content = index < 0 ? null! : items![index];
			bool selected = index >= 0 && index == SelectedIndex && i == middle;
			row.Background = selected ? FluentBrush.Get(this, "AccentFillColorDefaultBrush") : FluentBrush.Transparent;
			row.Foreground = selected
				? FluentBrush.Get(this, "TextOnAccentFillColorPrimaryBrush")
				: FluentBrush.Get(this, "TextFillColorPrimaryBrush");
		}
		_panel.Width = width;
		_panel.Height = count * rowHeight;
	}

	void OnRowTapped(object sender, TappedRoutedEventArgs e)
	{
		if (sender is LoopingSelectorItem { ItemIndex: >= 0 } row)
		{
			SelectedIndex = row.ItemIndex;
			e.Handled = true;
		}
	}
}
