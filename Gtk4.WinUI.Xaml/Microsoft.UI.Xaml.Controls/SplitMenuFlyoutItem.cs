using System.Collections.Generic;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A menu item with a primary action and a submenu: a click on the text (or Enter) runs the item like a
/// <see cref="MenuFlyoutItem"/> (Click, the command, then the menu closes), and the arrow at the right edge opens the
/// <see cref="Items"/> in a submenu beside the item. The submenu and its items work as those of a
/// <see cref="MenuFlyoutSubItem"/>, which the item wraps; <see cref="SubMenuItemStyle"/> and
/// <see cref="SubMenuPresenterStyle"/> are stored (the submenu is not templated), and the keyboard navigation of the
/// menu does not enter the submenu of a split item (use the pointer).
/// </summary>
[Markup.ContentProperty(Name = "Items")]
public class SplitMenuFlyoutItem : MenuFlyoutItem
{
	readonly MenuFlyoutSubItem _sub = new MenuFlyoutSubItem();
	WpfC.Button? _arrow;

	public static DependencyProperty SubMenuItemStyleProperty { get; } = DependencyProperty.Register(
		nameof(SubMenuItemStyle), typeof(Style), typeof(SplitMenuFlyoutItem), new PropertyMetadata(null!));

	public static DependencyProperty SubMenuPresenterStyleProperty { get; } = DependencyProperty.Register(
		nameof(SubMenuPresenterStyle), typeof(Style), typeof(SplitMenuFlyoutItem), new PropertyMetadata(null!));

	/// <summary>The items of the submenu.</summary>
	public IList<MenuFlyoutItemBase> Items => _sub.Items;

	/// <summary>Stored: the items of the submenu are not styled through it.</summary>
	public Style SubMenuItemStyle
	{
		get => (Style)GetValue(SubMenuItemStyleProperty);
		set => SetValue(SubMenuItemStyleProperty, value);
	}

	/// <summary>Stored: the submenu is not templated.</summary>
	public Style SubMenuPresenterStyle
	{
		get => (Style)GetValue(SubMenuPresenterStyleProperty);
		set => SetValue(SubMenuPresenterStyleProperty, value);
	}

	/// <summary>The button that opens the submenu, for tests.</summary>
	internal WpfC.Button? ArrowButton => _arrow;

	/// <summary>True while the submenu is shown.</summary>
	internal bool IsSubmenuOpen => _sub.IsSubmenuOpen;

	internal override void AddTrailing(WpfC.Grid grid)
	{
		grid.ColumnDefinitions.Add(new WpfC.ColumnDefinition { Width = Wpf.GridLength.Auto });
		var arrow = new WpfC.Button
		{
			Content = "\u203A",
			Padding = new Wpf.Thickness(8, 0, 4, 0),
			BorderThickness = new Wpf.Thickness(0),
			Background = global::System.Windows.Media.Brushes.Transparent,
			VerticalAlignment = Wpf.VerticalAlignment.Stretch,
			IsEnabled = IsEnabled,
		};
		arrow.Click += (s, e) =>
		{
			// Click bubbles: the row must not run the primary action too.
			e.Handled = true;
			ToggleSubmenu();
		};
		WpfC.Grid.SetColumn(arrow, grid.ColumnDefinitions.Count - 1);
		grid.Children.Add(arrow);
		_arrow = arrow;
	}

	/// <summary>Opens the submenu beside the item, or closes it when it is open.</summary>
	internal void ToggleSubmenu()
	{
		if (!IsEnabled || _arrow == null)
			return;
		// The wrapped item takes the menu this item is in, so that its submenu and its items close that menu.
		_sub.Owner = Owner;
		_sub.ParentItem = ParentItem;
		_sub.ToggleSubmenu(_arrow);
	}

	internal override void CloseSubmenu() => _sub.CloseSubmenu();
}
