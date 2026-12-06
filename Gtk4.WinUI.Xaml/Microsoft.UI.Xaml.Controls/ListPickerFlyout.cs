using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>How many items of a <see cref="ListPickerFlyout"/> can be picked.</summary>
public enum ListPickerFlyoutSelectionMode
{
	Single = 0,
	Multiple = 1,
}

/// <summary>The items a <see cref="ListPickerFlyout"/> picked now, and the ones that were picked before and are not.</summary>
public sealed class ItemsPickedEventArgs : DependencyObject
{
	public ItemsPickedEventArgs()
	{
	}

	public IList<object> AddedItems { get; internal set; } = new List<object>();

	public IList<object> RemovedItems { get; internal set; } = new List<object>();
}

/// <summary>
/// A flyout with a list of items. A single selection picks the item that is chosen and closes the flyout; a multiple
/// selection shows accept and dismiss buttons. <see cref="ShowAtAsync"/> completes with the picked items, or null when
/// the flyout was dismissed. SelectedIndex, SelectedItem and SelectedValue (through SelectedValuePath) follow each
/// other; they hold the last pick.
/// </summary>
public sealed class ListPickerFlyout : PickerFlyoutBase
{
	readonly List<object> _selected = new List<object>();
	TypedEventHandler<ListPickerFlyout, ItemsPickedEventArgs>? _itemsPicked;
	ListView? _list;
	bool _syncing;
	bool _populating;

	public ListPickerFlyout()
	{
	}

	public static DependencyProperty DisplayMemberPathProperty { get; } = DependencyProperty.Register(
		nameof(DisplayMemberPath), typeof(string), typeof(ListPickerFlyout), new PropertyMetadata(string.Empty));

	public static DependencyProperty ItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ItemTemplate), typeof(DataTemplate), typeof(ListPickerFlyout), new PropertyMetadata(null!));

	public static DependencyProperty ItemsSourceProperty { get; } = DependencyProperty.Register(
		nameof(ItemsSource), typeof(object), typeof(ListPickerFlyout), new PropertyMetadata(null!, OnItemsSourceChanged));

	public static DependencyProperty SelectedIndexProperty { get; } = DependencyProperty.Register(
		nameof(SelectedIndex), typeof(int), typeof(ListPickerFlyout), new PropertyMetadata(-1, OnSelectedIndexChanged));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(object), typeof(ListPickerFlyout), new PropertyMetadata(null!, OnSelectedItemChanged));

	public static DependencyProperty SelectedValuePathProperty { get; } = DependencyProperty.Register(
		nameof(SelectedValuePath), typeof(string), typeof(ListPickerFlyout), new PropertyMetadata(string.Empty));

	public static DependencyProperty SelectedValueProperty { get; } = DependencyProperty.Register(
		nameof(SelectedValue), typeof(object), typeof(ListPickerFlyout),
		new PropertyMetadata(null!, OnSelectedValueChanged));

	public static DependencyProperty SelectionModeProperty { get; } = DependencyProperty.Register(
		nameof(SelectionMode), typeof(ListPickerFlyoutSelectionMode), typeof(ListPickerFlyout),
		new PropertyMetadata(ListPickerFlyoutSelectionMode.Single));

	/// <summary>A property of each item shown as its text when there is no ItemTemplate.</summary>
	public string DisplayMemberPath
	{
		get => (string)GetValue(DisplayMemberPathProperty);
		set => SetValue(DisplayMemberPathProperty, value);
	}

	public DataTemplate ItemTemplate
	{
		get => (DataTemplate)GetValue(ItemTemplateProperty);
		set => SetValue(ItemTemplateProperty, value);
	}

	public object ItemsSource
	{
		get => GetValue(ItemsSourceProperty);
		set => SetValue(ItemsSourceProperty, value);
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

	/// <summary>The items of the last pick (one with a single selection).</summary>
	public IList<object> SelectedItems => new List<object>(SelectionMode == ListPickerFlyoutSelectionMode.Single
		? (SelectedItem == null ? Array.Empty<object>() : new[] { SelectedItem }) : _selected);

	public object SelectedValue
	{
		get => GetValue(SelectedValueProperty);
		set => SetValue(SelectedValueProperty, value);
	}

	/// <summary>The property of the selected item that <see cref="SelectedValue"/> returns.</summary>
	public string SelectedValuePath
	{
		get => (string)GetValue(SelectedValuePathProperty);
		set => SetValue(SelectedValuePathProperty, value);
	}

	public ListPickerFlyoutSelectionMode SelectionMode
	{
		get => (ListPickerFlyoutSelectionMode)GetValue(SelectionModeProperty);
		set => SetValue(SelectionModeProperty, value);
	}

	/// <summary>Raised when the user picks, after the selection properties took the picked items.</summary>
	public event TypedEventHandler<ListPickerFlyout, ItemsPickedEventArgs> ItemsPicked
	{
		add => _itemsPicked += value;
		remove => _itemsPicked -= value;
	}

	/// <summary>Shows the flyout at <paramref name="target"/>; completes with the picked items, or null when dismissed.</summary>
	public IAsyncOperation<IReadOnlyList<object>> ShowAtAsync(FrameworkElement target) =>
		global::Windows.Foundation.Async.FromTask(
			ShowAsyncCore<IReadOnlyList<object>>(target, () => SelectedItems.ToList()));

	/// <summary>The list shown while the flyout is open (tests).</summary>
	internal ListView? List => _list;

	protected override bool ShouldShowConfirmationButtons() => SelectionMode == ListPickerFlyoutSelectionMode.Multiple;

	protected override Control CreatePresenter()
	{
		var presenter = new ListPickerFlyoutPresenter();
		bool multiple = SelectionMode == ListPickerFlyoutSelectionMode.Multiple;
		var list = new ListView
		{
			Height = 300, MinWidth = 200,
			SelectionMode = multiple ? ListViewSelectionMode.Multiple : ListViewSelectionMode.Single,
		};
		if (ItemTemplate != null)
			list.ItemTemplate = ItemTemplate;
		if (!string.IsNullOrEmpty(DisplayMemberPath))
			list.DisplayMemberPath = DisplayMemberPath;
		list.ItemsSource = ItemsSource;
		_populating = true;
		try
		{
			if (multiple)
				foreach (var item in _selected.Where(i => list.Items.Contains(i)).ToList())
					list.SelectedItems.Add(item);
			else if (SelectedIndex >= 0 && SelectedIndex < list.Items.Count)
				list.SelectedIndex = SelectedIndex;
		}
		finally
		{
			_populating = false;
		}
		// A single selection picks as the user chooses, and the flyout closes.
		list.SelectionChanged += (s, e) =>
		{
			if (!_populating && !multiple && list.SelectedIndex >= 0)
				Confirm();
		};
		// Choosing the item that is already selected raises no SelectionChanged: pick it on the click.
		if (!multiple)
		{
			list.IsItemClickEnabled = true;
			list.ItemClick += (s, e) =>
			{
				if (_populating || !IsOpen)
					return;
				list.SelectedItem = e.ClickedItem;
				if (IsOpen)
					Confirm();
			};
		}
		presenter.Surface.Body.Child = list;
		_list = list;
		return presenter;
	}

	internal override void OnPresenterClosed()
	{
		base.OnPresenterClosed();
		_list = null;
	}

	protected override void OnConfirmed()
	{
		var list = _list;
		if (list == null)
			return;
		var before = SelectionMode == ListPickerFlyoutSelectionMode.Single
			? (SelectedItem == null ? new List<object>() : new List<object> { SelectedItem })
			: new List<object>(_selected);
		var now = list.SelectedItems.ToList();
		_syncing = true;
		try
		{
			_selected.Clear();
			_selected.AddRange(now);
			SelectedIndex = now.Count > 0 ? list.Items.IndexOf(now[0]) : -1;
			SelectedItem = now.Count > 0 ? now[0] : null!;
			SelectedValue = now.Count > 0 ? ValueOf(now[0])! : null!;
		}
		finally
		{
			_syncing = false;
		}
		_itemsPicked?.Invoke(this, new ItemsPickedEventArgs
		{
			AddedItems = now.Where(i => !before.Contains(i)).ToList(),
			RemovedItems = before.Where(i => !now.Contains(i)).ToList(),
		});
	}

	List<object> Items() => ItemsSource is IEnumerable source && ItemsSource is not string
		? source.Cast<object>().ToList() : new List<object>();

	object? ValueOf(object item)
	{
		string path = SelectedValuePath;
		if (string.IsNullOrEmpty(path))
			return item;
		return item.GetType().GetProperty(path)?.GetValue(item);
	}

	static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var flyout = (ListPickerFlyout)d;
		flyout._selected.Clear();
		flyout.SetSelection(-1, null);
	}

	static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var flyout = (ListPickerFlyout)d;
		if (flyout._syncing)
			return;
		var items = flyout.Items();
		int index = (int)e.NewValue;
		flyout.SetSelection(index, index >= 0 && index < items.Count ? items[index] : null);
	}

	static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var flyout = (ListPickerFlyout)d;
		if (flyout._syncing)
			return;
		var item = e.NewValue;
		flyout.SetSelection(item == null ? -1 : flyout.Items().IndexOf(item), item);
	}

	static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var flyout = (ListPickerFlyout)d;
		if (flyout._syncing)
			return;
		var items = flyout.Items();
		int index = items.FindIndex(i => Equals(flyout.ValueOf(i), e.NewValue));
		flyout.SetSelection(index, index >= 0 ? items[index] : null, setValue: false);
	}

	void SetSelection(int index, object? item, bool setValue = true)
	{
		if (_syncing)
			return;
		_syncing = true;
		try
		{
			if (item == null)
				index = -1;
			SelectedIndex = index;
			SelectedItem = item!;
			if (setValue)
				SelectedValue = item == null ? null! : ValueOf(item)!;
			if (SelectionMode == ListPickerFlyoutSelectionMode.Multiple)
			{
				_selected.Clear();
				if (item != null)
					_selected.Add(item);
			}
		}
		finally
		{
			_syncing = false;
		}
	}
}
