using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Collections.Specialized;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public sealed class SelectorBarSelectionChangedEventArgs
{
	internal SelectorBarSelectionChangedEventArgs()
	{
	}
}

/// <summary>
/// One entry of a <see cref="SelectorBar"/>: an optional <see cref="Icon"/> and <see cref="Text"/>. The selected item
/// draws its text in the primary colour with an accent bar under it.
/// </summary>
public class SelectorBarItem : ItemContainer
{
	readonly StackPanel _row = new StackPanel { Orientation = Orientation.Horizontal };
	readonly ContentPresenter _icon = new ContentPresenter
	{
		VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed,
	};
	readonly TextBlock _text = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
	readonly Border _indicator = new Border
	{
		Height = 3, CornerRadius = new CornerRadius(1.5), HorizontalAlignment = HorizontalAlignment.Center,
		VerticalAlignment = VerticalAlignment.Bottom,
	};
	readonly Grid _visual = new Grid { MinHeight = 36 };

	public SelectorBarItem()
	{
		_icon.Margin = new Thickness(0, 0, 8, 0);
		_row.Margin = new Thickness(12, 0, 12, 4);
		_row.VerticalAlignment = VerticalAlignment.Center;
		_row.Children.Add(_icon);
		_row.Children.Add(_text);
		_indicator.Width = 16;
		_visual.Background = FluentBrush.Transparent;
		_visual.Children.Add(_row);
		_visual.Children.Add(_indicator);
		Present(_visual);
		Update();
	}

	public static DependencyProperty IconProperty { get; } = DependencyProperty.Register(
		nameof(Icon), typeof(IconElement), typeof(SelectorBarItem), new PropertyMetadata(null!));

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(SelectorBarItem), new PropertyMetadata(string.Empty));

	public IconElement Icon
	{
		get => (IconElement)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value ?? string.Empty);
	}

	internal SelectorBar? Owner { get; set; }

	internal override bool UsesOwnVisual => true;

	internal override void OnIsSelectedChanged(bool selected)
	{
		Update();
		Owner?.ItemSelectionChanged(this, selected);
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme) => Update();

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == TextProperty)
			_text.Text = (string?)value ?? string.Empty;
		else if (dp == IconProperty)
		{
			_icon.Content = value!;
			_icon.Visibility = value == null ? Visibility.Collapsed : Visibility.Visible;
		}
		if (dp == TextProperty || dp == IconProperty || dp == IsEnabledProperty)
			Update();
	}

	void Update()
	{
		string text = IsSelected ? "TextFillColorPrimaryBrush" : "TextFillColorSecondaryBrush";
		if (!IsEnabled)
			text = "TextFillColorDisabledBrush";
		_text.Foreground = FluentBrush.Get(this, text);
		_indicator.Background = IsSelected
			? FluentBrush.Get(this, "AccentFillColorDefaultBrush")
			: FluentBrush.Transparent;
	}
}

/// <summary>
/// A row of <see cref="SelectorBarItem"/>s with at most one selected: tapping an item selects it; an item whose
/// IsSelected is set selects it too. Nothing is selected by default (the first item is not selected for you).
/// SelectionChanged is raised for every change of SelectedItem, from a tap or from code. There is no keyboard
/// navigation beyond focus.
/// </summary>
[Markup.ContentProperty(Name = "Items")]
public class SelectorBar : Control
{
	readonly ObservableCollection<SelectorBarItem> _items = new ObservableCollection<SelectorBarItem>();
	readonly StackPanel _row = new StackPanel { Orientation = Orientation.Horizontal };
	TypedEventHandler<SelectorBar, SelectorBarSelectionChangedEventArgs>? _selectionChanged;
	SelectorBarItem? _selected;
	bool _applying;

	public SelectorBar()
	{
		_items.CollectionChanged += OnItemsChanged;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _row);
		HorizontalAlignment = HorizontalAlignment.Left;
	}

	public static DependencyProperty ItemsProperty { get; } = DependencyProperty.Register(
		nameof(Items), typeof(IList<SelectorBarItem>), typeof(SelectorBar), new PropertyMetadata(null!));

	public static DependencyProperty SelectedItemProperty { get; } = DependencyProperty.Register(
		nameof(SelectedItem), typeof(SelectorBarItem), typeof(SelectorBar), new PropertyMetadata(null!));

	public IList<SelectorBarItem> Items => _items;

	/// <summary>The selected item, or null. An item that is not in <see cref="Items"/> clears the selection.</summary>
	public SelectorBarItem SelectedItem
	{
		get => (SelectorBarItem)GetValue(SelectedItemProperty);
		set => SetValue(SelectedItemProperty, value);
	}

	public event TypedEventHandler<SelectorBar, SelectorBarSelectionChangedEventArgs> SelectionChanged
	{
		add => _selectionChanged += value;
		remove => _selectionChanged -= value;
	}

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _row };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (_applying)
			return;
		if (dp == SelectedItemProperty)
			Select(value as SelectorBarItem);
	}

	void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		_row.Children.Clear();
		foreach (var item in _items)
		{
			if (item.Owner != this)
			{
				item.Owner = this;
				item.Tapped += OnItemTapped;
			}
			_row.Children.Add(item);
		}
		if (e.OldItems != null)
			foreach (SelectorBarItem old in e.OldItems)
				if (!_items.Contains(old))
				{
					old.Owner = null;
					old.Tapped -= OnItemTapped;
				}
		var selected = _selected;
		if (selected != null && !_items.Contains(selected))
			Select(null);
		else if (selected == null)
			foreach (var item in _items)
				if (item.IsSelected)
				{
					Select(item);
					break;
				}
	}

	void OnItemTapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e)
	{
		if (IsEnabled && sender is SelectorBarItem { IsEnabled: true } item)
			Select(item);
	}

	internal void ItemSelectionChanged(SelectorBarItem item, bool selected)
	{
		if (_applying)
			return;
		if (selected)
			Select(item);
		else if (ReferenceEquals(_selected, item))
			Select(null);
	}

	void Select(SelectorBarItem? item)
	{
		if (item != null && !_items.Contains(item))
			item = null;
		if (!ReferenceEquals(SelectedItem, item))
		{
			_applying = true;
			try { SetValue(SelectedItemProperty, item!); }
			finally { _applying = false; }
		}
		if (ReferenceEquals(_selected, item))
			return;
		_selected = item;
		_applying = true;
		try
		{
			foreach (var other in _items)
				other.IsSelected = ReferenceEquals(other, item);
			SetValue(SelectedItemProperty, item!);
		}
		finally { _applying = false; }
		_selectionChanged?.Invoke(this, new SelectorBarSelectionChangedEventArgs());
	}
}
