using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The base of the items of a menu flyout.</summary>
public class MenuFlyoutItemBase : Control
{
	internal MenuFlyoutItemBase()
	{
	}

	/// <summary>The menu whose Items hold the item (set by that list).</summary>
	internal MenuFlyout? Owner { get; set; }

	/// <summary>The submenu item whose Items hold the item (set by that list).</summary>
	internal MenuFlyoutSubItem? ParentItem { get; set; }

	/// <summary>The list that holds the item, for the radio groups.</summary>
	internal IList<MenuFlyoutItemBase>? Container { get; set; }

	internal virtual void CloseSubmenu()
	{
	}

	/// <summary>Brings the row up to date just before the item is shown (accelerators are a plain list).</summary>
	internal virtual void PrepareForShow()
	{
	}

	/// <summary>Closes the menu this item is in, with all its submenus.</summary>
	internal void CloseMenu()
	{
		var owner = Owner;
		for (var item = ParentItem; owner == null && item != null; item = item.ParentItem)
			owner = item.Owner;
		owner?.Dismiss();
	}
}

/// <summary>A command in a menu: text, an optional icon and accelerator text, and a Click event.</summary>
[Markup.ContentProperty(Name = "Text")]
public partial class MenuFlyoutItem : MenuFlyoutItemBase
{
	RoutedEventHandler? _click;

	public MenuFlyoutItem()
	{
		ButtonPeer.Click += (s, e) => Activate();
		Rebuild();
	}

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(MenuFlyoutItem), new PropertyMetadata(string.Empty));

	public static DependencyProperty IconProperty { get; } = DependencyProperty.Register(
		nameof(Icon), typeof(IconElement), typeof(MenuFlyoutItem), new PropertyMetadata(null!));

	public static DependencyProperty CommandProperty { get; } = DependencyProperty.Register(
		nameof(Command), typeof(ICommand), typeof(MenuFlyoutItem), new PropertyMetadata(null!));

	public static DependencyProperty CommandParameterProperty { get; } = DependencyProperty.Register(
		nameof(CommandParameter), typeof(object), typeof(MenuFlyoutItem), new PropertyMetadata(null!));

	public static DependencyProperty KeyboardAcceleratorTextOverrideProperty { get; } = DependencyProperty.Register(
		nameof(KeyboardAcceleratorTextOverride), typeof(string), typeof(MenuFlyoutItem),
		new PropertyMetadata(string.Empty));

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	public IconElement Icon
	{
		get => (IconElement)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	public ICommand Command
	{
		get => (ICommand)GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	public object CommandParameter
	{
		get => GetValue(CommandParameterProperty);
		set => SetValue(CommandParameterProperty, value);
	}

	public string KeyboardAcceleratorTextOverride
	{
		get => (string)GetValue(KeyboardAcceleratorTextOverrideProperty);
		set => SetValue(KeyboardAcceleratorTextOverrideProperty, value);
	}

	public event RoutedEventHandler Click
	{
		add => _click += value;
		remove => _click -= value;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new MenuItemButton();

	internal MenuItemButton ButtonPeer => (MenuItemButton)Peer;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == TextProperty || dp == IconProperty || dp == KeyboardAcceleratorTextOverrideProperty
			|| dp == IsEnabledProperty)
			Rebuild();
	}

	/// <summary>The text shown at the right: the override, else the first accelerator of the item.</summary>
	internal string AcceleratorText
	{
		get
		{
			if (!string.IsNullOrEmpty(KeyboardAcceleratorTextOverride))
				return KeyboardAcceleratorTextOverride;
			foreach (var accelerator in KeyboardAccelerators)
				return AcceleratorFormat.Format(accelerator);
			return string.Empty;
		}
	}

	/// <summary>The mark in the icon column (toggle and radio items), empty for a plain item.</summary>
	internal virtual string Mark => string.Empty;

	internal override void PrepareForShow() => Rebuild();

	/// <summary>The click of the item: its own state change, Click, the command, then the menu closes.</summary>
	internal void Activate()
	{
		if (!IsEnabled)
			return;
		OnActivated();
		_click?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
		var command = Command;
		if (command != null && command.CanExecute(CommandParameter))
			command.Execute(CommandParameter);
		CloseMenu();
	}

	/// <summary>Adds a control to the trailing column of the row (a split item shows its submenu button there).</summary>
	internal virtual void AddTrailing(WpfC.Grid grid)
	{
	}

	/// <summary>State change that happens before the Click event (a toggle flips, a radio selects).</summary>
	internal virtual void OnActivated()
	{
	}

	/// <summary>Builds the row: mark or icon column, text, accelerator text.</summary>
	internal void Rebuild()
	{
		var grid = MenuRow.NewGrid();
		string mark = Mark;
		if (mark.Length > 0)
			grid.Children.Add(new WpfC.TextBlock { Text = mark, VerticalAlignment = Wpf.VerticalAlignment.Center });
		else
			MenuRow.AddIcon(grid, Icon);
		MenuRow.AddText(grid, Text);
		string accelerator = AcceleratorText;
		if (accelerator.Length > 0)
		{
			var accel = new WpfC.TextBlock
			{
				Text = accelerator,
				VerticalAlignment = Wpf.VerticalAlignment.Center,
				Opacity = 0.7,
			};
			WpfC.Grid.SetColumn(accel, 2);
			grid.Children.Add(accel);
		}
		AddTrailing(grid);
		MenuRow.Apply(ButtonPeer, grid, IsEnabled);
	}
}

/// <summary>An item that can be checked, which toggles on each click.</summary>
public class ToggleMenuFlyoutItem : MenuFlyoutItem
{
	public ToggleMenuFlyoutItem()
	{
	}

	public static DependencyProperty IsCheckedProperty { get; } = DependencyProperty.Register(
		nameof(IsChecked), typeof(bool), typeof(ToggleMenuFlyoutItem), new PropertyMetadata(false));

	public bool IsChecked
	{
		get => (bool)GetValue(IsCheckedProperty);
		set => SetValue(IsCheckedProperty, value);
	}

	internal override string Mark => IsChecked ? "\u2713" : string.Empty;

	internal override void OnActivated() => IsChecked = !IsChecked;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsCheckedProperty)
			Rebuild();
	}
}

/// <summary>A radio item: checking it unchecks the other items of the same group in the same menu.</summary>
public partial class RadioMenuFlyoutItem : MenuFlyoutItem
{
	public RadioMenuFlyoutItem()
	{
	}

	public static DependencyProperty IsCheckedProperty { get; } = DependencyProperty.Register(
		nameof(IsChecked), typeof(bool), typeof(RadioMenuFlyoutItem), new PropertyMetadata(false));

	public static DependencyProperty GroupNameProperty { get; } = DependencyProperty.Register(
		nameof(GroupName), typeof(string), typeof(RadioMenuFlyoutItem), new PropertyMetadata(string.Empty));

	public bool IsChecked
	{
		get => (bool)GetValue(IsCheckedProperty);
		set => SetValue(IsCheckedProperty, value);
	}

	public string GroupName
	{
		get => (string)GetValue(GroupNameProperty);
		set => SetValue(GroupNameProperty, value);
	}

	internal override string Mark => IsChecked ? "\u25CF" : string.Empty;

	internal override void OnActivated() => IsChecked = true;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsCheckedProperty)
		{
			if ((bool)value!)
				UncheckOthers();
			Rebuild();
		}
	}

	void UncheckOthers()
	{
		var group = GroupName;
		var siblings = Container;
		if (siblings == null || string.IsNullOrEmpty(group))
			return;
		foreach (var other in siblings)
			if (!ReferenceEquals(other, this) && other is RadioMenuFlyoutItem radio && radio.GroupName == group)
				radio.IsChecked = false;
	}
}

public class MenuFlyoutSeparator : MenuFlyoutItemBase
{
	public MenuFlyoutSeparator()
	{
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Border
	{
		Height = 1,
		Margin = new Wpf.Thickness(0, 4, 0, 4),
		Background = global::System.Windows.Media.Brushes.Gray,
		Opacity = 0.5,
	};
}

/// <summary>An item that opens a submenu to the right.</summary>
[Markup.ContentProperty(Name = "Items")]
public sealed class MenuFlyoutSubItem : MenuFlyoutItemBase
{
	readonly SubItemList _items;
	OverlaySurface? _submenu;
	MenuFlyoutPresenter? _presenter;

	public MenuFlyoutSubItem()
	{
		_items = new SubItemList(this);
		ButtonPeer.Click += (s, e) => ToggleSubmenu();
		Rebuild();
	}

	public static DependencyProperty TextProperty { get; } = DependencyProperty.Register(
		nameof(Text), typeof(string), typeof(MenuFlyoutSubItem), new PropertyMetadata(string.Empty));

	public static DependencyProperty IconProperty { get; } = DependencyProperty.Register(
		nameof(Icon), typeof(IconElement), typeof(MenuFlyoutSubItem), new PropertyMetadata(null!));

	public string Text
	{
		get => (string)GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}

	public IconElement Icon
	{
		get => (IconElement)GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	public IList<MenuFlyoutItemBase> Items => _items;

	internal override Wpf.FrameworkElement CreatePeer() => new MenuItemButton();

	internal MenuItemButton ButtonPeer => (MenuItemButton)Peer;

	/// <summary>True while the submenu is shown.</summary>
	internal bool IsSubmenuOpen => _submenu != null;

	internal OverlaySurface? Submenu => _submenu;

	/// <summary>The menu flyout at the root of the chain of submenus this item is in.</summary>
	internal MenuFlyout? RootFlyout
	{
		get
		{
			MenuFlyoutItemBase item = this;
			while (item.ParentItem != null)
				item = item.ParentItem;
			return item.Owner;
		}
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == TextProperty || dp == IconProperty || dp == IsEnabledProperty)
			Rebuild();
	}

	void Rebuild()
	{
		var grid = MenuRow.NewGrid();
		MenuRow.AddIcon(grid, Icon);
		MenuRow.AddText(grid, Text);
		var chevron = new WpfC.TextBlock { Text = "\u203A", VerticalAlignment = Wpf.VerticalAlignment.Center };
		WpfC.Grid.SetColumn(chevron, 2);
		grid.Children.Add(chevron);
		MenuRow.Apply(ButtonPeer, grid, IsEnabled);
	}

	/// <summary>Opens the submenu to the right of the item, or closes it when it is open.</summary>
	internal void ToggleSubmenu() => ToggleSubmenu(ButtonPeer);

	/// <summary>Opens the submenu to the right of <paramref name="anchor"/> (the item or a control in it), or closes it.</summary>
	internal void ToggleSubmenu(Wpf.FrameworkElement anchor)
	{
		if (_submenu != null)
		{
			CloseSubmenu();
			return;
		}
		var surface = RootFlyout?.Surface;
		if (surface == null)
			return;
		var window = surface.Window;
		_presenter = new MenuFlyoutPresenter();
		if (RootFlyout?.MenuFlyoutPresenterStyle is { } presenterStyle)
			_presenter.Style = presenterStyle;
		_presenter.SetParentCore(this);
		foreach (var item in _items)
		{
			item.PrepareForShow();
			_presenter.Items.Add(item);
		}
		var chrome = _presenter.Peer;
		chrome.SetValue(
			global::System.Windows.Documents.TextElement.ForegroundProperty,
			ThemeResources.TextBrush(OverlaySurface.ThemeOf(this)));
		chrome.Measure(new Wpf.Size(double.PositiveInfinity, double.PositiveInfinity));
		var rect = window.RectInOverlay(anchor, null);
		var bounds = window.OverlaySize;
		Func<Wpf.Size, Wpf.Point> place = size => OverlayPlacement.Compute(
			FlyoutPlacementMode.RightEdgeAlignedTop, rect, size, bounds, 0, true);
		_submenu = new OverlaySurface(window, null, null);
		_submenu.Show(chrome, place(chrome.DesiredSize));
		_submenu.Follow(place);
	}

	internal override void CloseSubmenu()
	{
		var submenu = _submenu;
		if (submenu == null)
			return;
		_submenu = null;
		foreach (var item in _items)
			item.CloseSubmenu();
		submenu.Close();
		_presenter?.Items.Clear();
		_presenter?.SetParentCore(null);
		_presenter = null;
	}

	sealed class SubItemList : Collection<MenuFlyoutItemBase>
	{
		readonly MenuFlyoutSubItem _owner;

		public SubItemList(MenuFlyoutSubItem owner)
		{
			_owner = owner;
		}

		protected override void InsertItem(int index, MenuFlyoutItemBase item)
		{
			if (item == null) throw new ArgumentNullException(nameof(item));
			base.InsertItem(index, item);
			item.ParentItem = _owner;
			item.Container = this;
			_owner._presenter?.Items.Insert(index, item);
		}

		protected override void RemoveItem(int index)
		{
			var item = this[index];
			base.RemoveItem(index);
			item.ParentItem = null;
			item.Container = null;
			_owner._presenter?.Items.Remove(item);
		}

		protected override void ClearItems()
		{
			foreach (var item in this)
			{
				item.ParentItem = null;
				item.Container = null;
			}
			base.ClearItems();
			_owner._presenter?.Items.Clear();
		}

		protected override void SetItem(int index, MenuFlyoutItemBase item)
		{
			if (item == null) throw new ArgumentNullException(nameof(item));
			RemoveItem(index);
			InsertItem(index, item);
		}
	}
}

/// <summary>The row peer of an item: a flat button.</summary>
sealed class MenuItemButton : WpfC.Button
{
	public void PerformClick() => OnClick();
}

/// <summary>The layout of a menu row: icon column, text, trailing column.</summary>
static class MenuRow
{
	public static WpfC.Grid NewGrid()
	{
		var grid = new WpfC.Grid();
		grid.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = new Wpf.GridLength(28) });
		grid.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = new Wpf.GridLength(1, Wpf.GridUnitType.Star) });
		grid.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = Wpf.GridLength.Auto });
		return grid;
	}

	public static void AddIcon(WpfC.Grid grid, IconElement? icon)
	{
		if (icon == null)
			return;
		var peer = icon.Peer;
		if (peer.Parent is WpfC.Panel old)
			old.Children.Remove(peer);
		grid.Children.Add(peer);
	}

	public static void AddText(WpfC.Grid grid, string text)
	{
		var block = new WpfC.TextBlock
		{
			Text = text,
			VerticalAlignment = Wpf.VerticalAlignment.Center,
			Margin = new Wpf.Thickness(0, 0, 12, 0),
		};
		WpfC.Grid.SetColumn(block, 1);
		grid.Children.Add(block);
	}

	public static void Apply(MenuItemButton button, WpfC.Grid row, bool enabled)
	{
		button.Content = row;
		button.IsEnabled = enabled;
		button.HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
		button.Padding = new Wpf.Thickness(8, 7, 8, 7);
		button.BorderThickness = new Wpf.Thickness(0);
		button.Background = global::System.Windows.Media.Brushes.Transparent;
	}
}

/// <summary>Writes an accelerator as the menu shows it: modifiers then key, joined by plus signs.</summary>
static class AcceleratorFormat
{
	public static string Format(KeyboardAccelerator accelerator)
	{
		var parts = new List<string>();
		var modifiers = accelerator.Modifiers;
		if ((modifiers & global::Windows.System.VirtualKeyModifiers.Control) != 0) parts.Add("Ctrl");
		if ((modifiers & global::Windows.System.VirtualKeyModifiers.Menu) != 0) parts.Add("Alt");
		if ((modifiers & global::Windows.System.VirtualKeyModifiers.Shift) != 0) parts.Add("Shift");
		parts.Add(KeyName(accelerator.Key));
		return string.Join("+", parts);
	}

	static string KeyName(global::Windows.System.VirtualKey key)
	{
		string name = key.ToString();
		return name.StartsWith("Number", StringComparison.Ordinal) ? name.Substring(6) : name;
	}
}
