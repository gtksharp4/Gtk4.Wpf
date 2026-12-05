using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A group of <see cref="RadioButton"/> items with one selection: Items (or ItemsSource) become radio buttons, laid
/// out column by column when MaxColumns is above 1 (rows = ceil(count / columns)). A RadioButton item is used as its
/// own container; any other item is the Content of a generated RadioButton (shown through ItemTemplate when that is a
/// DataTemplate or DataTemplateSelector). The arrow keys move the selection (and the focus) without wrapping: Up and
/// Down by one item, Left and Right by one column. The keyboard focus is not modelled apart from the selection.
/// </summary>
[Markup.ContentProperty(Name = "Items")]
public partial class RadioButtons : Control
{
	readonly ItemCollection _items = new ItemCollection();
	readonly List<RadioButton> _buttons = new List<RadioButton>();
	readonly StackPanel _root = new StackPanel();
	readonly ContentPresenter _header = new ContentPresenter { Visibility = Visibility.Collapsed };
	readonly Grid _grid = new Grid();
	readonly string _group = "RadioButtons." + Guid.NewGuid().ToString("N");
	SelectionChangedEventHandler? _selectionChanged;
	object? _selectedItem;
	bool _applying;
	bool _syncing;

	public RadioButtons()
	{
		_header.Margin = new Thickness(0, 0, 0, 4);
		_root.Children.Add(_header);
		_root.Children.Add(_grid);
		_items.VectorChanged += (s, e) => OnItemsChanged();
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		HorizontalAlignment = HorizontalAlignment.Left;
	}

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(RadioButtons), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(RadioButtons), new PropertyMetadata(null!));

	public static DependencyProperty ItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplate), typeof(object), typeof(RadioButtons), new PropertyMetadata(null!));

	public static DependencyProperty ItemsProperty { get; } = DependencyProperty.Register(
		nameof(Items), typeof(global::System.Collections.Generic.IList<object>), typeof(RadioButtons),
		new PropertyMetadata(null!));

	public static DependencyProperty ItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(ItemsSource), typeof(object), typeof(RadioButtons), new PropertyMetadata(null!));

	public static DependencyProperty MaxColumnsProperty { get; } = DependencyProperty.Register(
		nameof(MaxColumns), typeof(int), typeof(RadioButtons), new PropertyMetadata(1));

	public static DependencyProperty SelectedIndexProperty { get; } = DependencyProperty.Register(
		nameof(SelectedIndex), typeof(int), typeof(RadioButtons), new PropertyMetadata(-1));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(object), typeof(RadioButtons), new PropertyMetadata(null!));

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

	/// <summary>A DataTemplate or a DataTemplateSelector for the generated radio buttons.</summary>
	public object ItemTemplate
	{
		get => GetValue(ItemTemplateProperty);
		set => SetValue(ItemTemplateProperty, value);
	}

	public global::System.Collections.Generic.IList<object> Items => _items;

	/// <summary>The collection the items come from. Set it only while <see cref="Items"/> is empty.</summary>
	public object ItemsSource
	{
		get => GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
	}

	/// <summary>The number of columns the items are spread over, at least 1; default 1.</summary>
	public int MaxColumns
	{
		get => (int)GetValue(MaxColumnsProperty);
		set => SetValue(MaxColumnsProperty, value);
	}

	/// <summary>The index of the selected item, or -1. An index out of range clears the selection.</summary>
	public int SelectedIndex
	{
		get => (int)GetValue(SelectedIndexProperty);
		set => SetValue(SelectedIndexProperty, value);
	}

	/// <summary>The selected item, or null. An object that is not an item clears the selection.</summary>
	public object SelectedItem
	{
		get => GetValue(SelectedItemProperty);
		set => SetValue(SelectedItemProperty, value);
	}

	public event SelectionChangedEventHandler SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	public UIElement ContainerFromIndex(int index) =>
		index >= 0 && index < _buttons.Count ? _buttons[index] : null!;

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren =>
		new DependencyObject[] { _root };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (_applying)
			return;
		if (dp == HeaderProperty)
		{
			_header.Content = value!;
			_header.Visibility = value == null ? Visibility.Collapsed : Visibility.Visible;
		}
		else if (dp == HeaderTemplateProperty)
			_header.ContentTemplate = (DataTemplate)value!;
		else if (dp == ItemsSourceProperty)
		{
			if (value != null && _items.HasLocalItems)
				throw new InvalidOperationException("Items must be empty before ItemsSource is set.");
			_items.SetSource(value);
		}
		else if (dp == ItemTemplateProperty)
			RebuildButtons();
		else if (dp == MaxColumnsProperty)
		{
			if ((int)value! < 1)
				Coerce(MaxColumnsProperty, 1);
			ArrangeButtons();
		}
		else if (dp == SelectedIndexProperty)
			Commit(ResolveIndex((int)value!), false, _items.Count == 0);
		else if (dp == SelectedItemProperty)
			Commit(value == null ? -1 : _items.IndexOf(value), false, _items.Count == 0);
	}

	void Coerce(DependencyProperty dp, object value)
	{
		_applying = true;
		try { SetValue(dp, value); }
		finally { _applying = false; }
	}

	// An index past the items is kept while there are none yet (XAML sets SelectedIndex before the items exist).
	int ResolveIndex(int index) => index >= 0 && index < _items.Count ? index : -1;

	void OnItemsChanged()
	{
		object? previous = _selectedItem;
		RebuildButtons();
		int index = -1;
		if (previous != null)
			index = _items.IndexOf(previous);
		else
		{
			index = ResolveIndex(SelectedIndex);
			if (index < 0 && GetValue(SelectedItemProperty) is { } wanted)
				index = _items.IndexOf(wanted);
			if (index < 0)
				index = CheckedContainerIndex();
		}
		Commit(index, false, index < 0 && previous == null && SelectedIndex >= _items.Count);
	}

	int CheckedContainerIndex()
	{
		for (int i = 0; i < _buttons.Count; i++)
			if (_buttons[i].IsChecked == true)
				return i;
		return -1;
	}

	void RebuildButtons()
	{
		_syncing = true;
		try
		{
			_grid.Children.Clear();
			foreach (var old in _buttons)
				old.Checked -= OnButtonChecked;
			_buttons.Clear();
			for (int i = 0; i < _items.Count; i++)
			{
				var button = CreateButton(_items[i]);
				_buttons.Add(button);
				_grid.Children.Add(button);
			}
			ArrangeButtons();
		}
		finally { _syncing = false; }
	}

	RadioButton CreateButton(object item)
	{
		var button = item as RadioButton;
		if (button == null)
		{
			button = new RadioButton { Content = item };
			if (ItemTemplate is DataTemplate template)
				button.ContentTemplate = template;
			else if (ItemTemplate is DataTemplateSelector selector)
				button.ContentTemplateSelector = selector;
			if (item is not UIElement)
				button.DataContext = item;
		}
		button.GroupName = _group;
		button.Checked += OnButtonChecked;
		return button;
	}

	void OnButtonChecked(object sender, RoutedEventArgs e)
	{
		if (_syncing || _applying)
			return;
		int index = _buttons.IndexOf((RadioButton)sender);
		if (index >= 0)
			Commit(index, true);
	}

	void ArrangeButtons()
	{
		_grid.RowDefinitions.Clear();
		_grid.ColumnDefinitions.Clear();
		int count = _buttons.Count;
		if (count == 0)
			return;
		int columns = Math.Max(1, Math.Min(MaxColumns, count));
		int rows = (count + columns - 1) / columns;
		for (int r = 0; r < rows; r++)
			_grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		for (int c = 0; c < columns; c++)
			_grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		for (int i = 0; i < count; i++)
		{
			Grid.SetRow(_buttons[i], i % rows);
			Grid.SetColumn(_buttons[i], i / rows);
		}
	}

	/// <summary>Makes <paramref name="index"/> (or none, -1) the selection and raises SelectionChanged when it changed.</summary>
	void Commit(int index, bool focus, bool keepPending = false)
	{
		object? oldItem = _selectedItem;
		object? newItem = index >= 0 ? _items[index] : null;
		bool changed = !ReferenceEquals(oldItem, newItem) && !Equals(oldItem, newItem);
		_selectedItem = newItem;
		_applying = true;
		_syncing = true;
		try
		{
			if (!keepPending)
			{
				SetValue(SelectedIndexProperty, index);
				SetValue(SelectedItemProperty, newItem!);
			}
			for (int i = 0; i < _buttons.Count; i++)
				_buttons[i].IsChecked = i == index;
		}
		finally
		{
			_syncing = false;
			_applying = false;
		}
		if (focus && index >= 0)
			_buttons[index].Focus(FocusState.Keyboard);
		if (changed)
		{
			var removed = oldItem == null ? new List<object>() : new List<object> { oldItem };
			var added = newItem == null ? new List<object>() : new List<object> { newItem };
			_selectionChanged?.Invoke(this, new SelectionChangedEventArgs(removed, added));
		}
	}

	protected override void OnKeyDown(Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
	{
		base.OnKeyDown(e);
		if (e.Handled || !IsEnabled || _buttons.Count == 0)
			return;
		int count = _buttons.Count;
		int columns = Math.Max(1, Math.Min(MaxColumns, count));
		int rows = (count + columns - 1) / columns;
		int current = SelectedIndex;
		int target;
		switch (e.Key)
		{
			case global::Windows.System.VirtualKey.Down:
				target = current < 0 ? 0 : current + 1;
				break;
			case global::Windows.System.VirtualKey.Up:
				target = current < 0 ? 0 : current - 1;
				break;
			case global::Windows.System.VirtualKey.Right:
				target = current < 0 ? 0 : current + rows;
				break;
			case global::Windows.System.VirtualKey.Left:
				target = current < 0 ? 0 : current - rows;
				break;
			default:
				return;
		}
		e.Handled = true;
		if (target < 0 || target >= count)
			return;
		Commit(target, true);
	}
}
