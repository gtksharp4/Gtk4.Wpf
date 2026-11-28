using System.Collections.Generic;
using System.Linq;

namespace System.Windows.Controls;

/// <summary>
/// The container of one group of a grouped <see cref="ItemsControl"/>: its <see cref="ContentControl.Content"/> and
/// data context are the <see cref="Data.CollectionViewGroup"/>, and the group header is presented from it, so
/// <c>{RelativeSource FindAncestor, AncestorType=GroupItem}</c> resolves from a header template.
/// </summary>
/// <remarks>
/// A plain <see cref="ItemsControl"/> whose <see cref="GroupStyle"/> sets <see cref="GroupStyle.ContainerStyle"/>,
/// <see cref="GroupStyle.ContainerStyleSelector"/> or <see cref="GroupStyle.Panel"/> nests the group's items in the
/// group item (an <see cref="ItemsPresenter"/> of its template, or a default one below the header). Otherwise, and
/// always in a <see cref="ListBox"/> (whose rows must stay direct rows of the native list for selection), the group
/// item wraps only the header and the items stay siblings.
/// </remarks>
public class GroupItem : ContentControl
{
	ItemsPresenter? _items;
	ItemsPresenter? _defaultItems;

	/// <summary>Creates an empty group item.</summary>
	public GroupItem()
	{
	}

	/// <summary>The panel template of the group's items (GroupStyle.Panel).</summary>
	internal ItemsPanelTemplate? GroupPanel { get; set; }

	internal void AddGroupedItem(UIElement container) => ItemsHost().AddItem(container);

	internal void RemoveGroupedItem(UIElement container) => _items?.RemoveItem(container);

	ItemsPresenter ItemsHost()
	{
		if (_items != null) return _items;
		_ = Widget;
		_items = FindPresenter(TemplateRootInternal);
		if (_items == null)
		{
			_items = _defaultItems = new ItemsPresenter { LogicalParent = this };
			_box!.Add(_items.Widget);
		}
		_items.PanelTemplate = GroupPanel;
		return _items;
	}

	static ItemsPresenter? FindPresenter(UIElement? node)
	{
		if (node == null) return null;
		if (node is ItemsPresenter presenter) return presenter;
		foreach (var child in node.VisualChildren)
		{
			var found = FindPresenter(child);
			if (found != null) return found;
		}
		return null;
	}

	/// <summary>Drops the content and the group data context so a rebuilt group releases what it showed.</summary>
	internal void ReleaseGroup()
	{
		Content = null;
		ClearValue(FrameworkElement.DataContextProperty);
		_items = _defaultItems = null;
	}

	/// <inheritdoc/>
	internal override IEnumerable<UIElement> VisualChildren =>
		_defaultItems == null ? base.VisualChildren : base.VisualChildren.Concat(new UIElement[] { _defaultItems });
}
