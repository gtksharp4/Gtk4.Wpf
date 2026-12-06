using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>A list of commands shown in a flyout, as a menu.</summary>
[Markup.ContentProperty(Name = "Items")]
public partial class MenuFlyout : FlyoutBase
{
	readonly ItemList _items;
	MenuFlyoutPresenter? _presenter;

	public MenuFlyout()
	{
		_items = new ItemList(this);
	}

	public IList<MenuFlyoutItemBase> Items => _items;

	/// <summary>Shows the menu with its top left corner at <paramref name="point"/> in <paramref name="targetElement"/>.</summary>
	public void ShowAt(UIElement targetElement, Point point)
	{
		if (targetElement == null) throw new ArgumentNullException(nameof(targetElement));
		if (targetElement is not FrameworkElement element)
			throw new ArgumentException("The target must be a FrameworkElement.", nameof(targetElement));
		ShowAt(element, new FlyoutShowOptions { Position = point });
	}

	internal override FlyoutPlacementMode PositionPlacement => FlyoutPlacementMode.BottomEdgeAlignedLeft;

	protected override Control CreatePresenter()
	{
		var presenter = new MenuFlyoutPresenter();
		presenter.SetAnchorWidth(Target?.ActualWidth ?? 0);
		if (MenuFlyoutPresenterStyle != null)
			presenter.Style = MenuFlyoutPresenterStyle;
		foreach (var item in _items)
		{
			item.PrepareForShow();
			presenter.Items.Add(item);
		}
		_presenter = presenter;
		return presenter;
	}

	internal override void OnPresenterClosed()
	{
		foreach (var item in _items)
			item.CloseSubmenu();
		_presenter?.Items.Clear();
		_presenter = null;
	}

	/// <summary>Closes the menu as an item was invoked.</summary>
	internal void Dismiss() => Hide();

	sealed class ItemList : Collection<MenuFlyoutItemBase>
	{
		readonly MenuFlyout _owner;

		public ItemList(MenuFlyout owner)
		{
			_owner = owner;
		}

		protected override void InsertItem(int index, MenuFlyoutItemBase item)
		{
			if (item == null) throw new ArgumentNullException(nameof(item));
			base.InsertItem(index, item);
			item.Owner = _owner;
			item.Container = this;
			_owner._presenter?.Items.Insert(index, item);
		}

		protected override void RemoveItem(int index)
		{
			var item = this[index];
			base.RemoveItem(index);
			item.Owner = null;
			item.Container = null;
			_owner._presenter?.Items.Remove(item);
		}

		protected override void ClearItems()
		{
			foreach (var item in this)
			{
				item.Owner = null;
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
