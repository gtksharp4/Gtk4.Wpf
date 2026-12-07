using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation;

/// <summary>Patterns of the shell controls: list item invocation, tabs, tree items and menu bar menus.</summary>
static partial class NativeProviders
{
	/// <summary>
	/// Invoke of a list item (available while the list raises ItemClick, as in WinUI) and ScrollItem. Invoking acts
	/// like a tap: ItemClick, then the selection change of the mode.
	/// </summary>
	public sealed class ListItemInvoke : IInvokeProvider, IScrollItemProvider
	{
		readonly SelectorItem _item;

		public ListItemInvoke(SelectorItem item) => _item = item;

		ListViewBase? Owner => ItemsControl.ItemsControlFromItemContainer(_item) as ListViewBase;

		public bool IsAvailable => Owner is { IsItemClickEnabled: true };

		public void Invoke()
		{
			RequireEnabled(_item);
			Owner?.HandleContainerTap(_item, false, false);
		}

		public void ScrollIntoView()
		{
			if (Owner is { } owner && owner.ItemFromContainer(_item) is { } item)
				owner.ScrollIntoView(item);
		}
	}

#if !GTK4_UWP || GTK4_UWP_WINUI2
	public sealed class TabViewSelection : ISelectionProvider
	{
		readonly TabView _tabs;

		public TabViewSelection(TabView tabs) => _tabs = tabs;

		public bool CanSelectMultiple => false;

		public bool IsSelectionRequired => true;

		public IRawElementProviderSimple[] GetSelection() =>
			new[] { ProviderOf(_tabs.ContainerFromIndex(_tabs.SelectedIndex) as UIElement) }
				.OfType<IRawElementProviderSimple>().ToArray();
	}
#endif

#if !GTK4_UWP || GTK4_UWP_WINUI2
	/// <summary>SelectionItem of a tab: exactly one tab is selected at a time.</summary>
	public sealed class TabItemSelection : ISelectionItemProvider
	{
		readonly TabViewItem _item;

		public TabItemSelection(TabViewItem item) => _item = item;

		int Index()
		{
			if (_item.Owner is not { } owner)
				return -1;
			for (int i = 0; owner.ContainerFromIndex(i) is { } c; i++)
				if (ReferenceEquals(c, _item))
					return i;
			return -1;
		}

		public bool IsSelected => _item.Owner is { } owner && Index() is var i && i >= 0 && owner.SelectedIndex == i;

		public IRawElementProviderSimple SelectionContainer => ProviderOf(_item.Owner)!;

		public void Select()
		{
			RequireEnabled(_item);
			if (_item.Owner is { } owner && Index() is var i && i >= 0)
				owner.SelectedIndex = i;
		}

		public void AddToSelection()
		{
			if (!IsSelected)
				throw new InvalidOperationException("A tab view allows only one selected tab.");
		}

		public void RemoveFromSelection() =>
			throw new InvalidOperationException("A tab view always has a selected tab.");
	}
#endif

	public sealed class TreeItemExpand : IExpandCollapseProvider
	{
		readonly TreeViewItem _item;

		public TreeItemExpand(TreeViewItem item) => _item = item;

		bool HasChildren => _item.Node is { } node && (node.HasChildren || node.HasUnrealizedChildren);

		public ExpandCollapseState ExpandCollapseState => !HasChildren ? ExpandCollapseState.LeafNode
			: _item.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

		public void Collapse()
		{
			RequireEnabled(_item);
			if (!HasChildren) throw new InvalidOperationException("The item has no child items.");
			_item.IsExpanded = false;
		}

		public void Expand()
		{
			RequireEnabled(_item);
			if (!HasChildren) throw new InvalidOperationException("The item has no child items.");
			_item.IsExpanded = true;
		}
	}

	public sealed class TreeItemSelection : ISelectionItemProvider
	{
		readonly TreeViewItem _item;

		public TreeItemSelection(TreeViewItem item) => _item = item;

		public bool IsSelected => _item.Owner is { } tree && _item.Node is { } node && tree.SelectedNodes.Contains(node);

		public IRawElementProviderSimple SelectionContainer => ProviderOf(_item.Owner)!;

		public void Select()
		{
			RequireEnabled(_item);
			RequireSelectable();
			if (_item.Owner is { } tree && _item.Node is { } node)
				tree.SelectedNode = node;
		}

		public void AddToSelection()
		{
			RequireEnabled(_item);
			RequireSelectable();
			if (_item.Owner is { SelectionMode: not TreeViewSelectionMode.Multiple } tree
				&& tree.SelectedNodes.Count > 0 && !IsSelected)
				throw new InvalidOperationException("The tree allows only one selected item.");
			Add();
		}

		public void RemoveFromSelection()
		{
			RequireEnabled(_item);
			if (_item.Owner is { } tree && _item.Node is { } node)
				tree.SelectedNodes.Remove(node);
		}

		void RequireSelectable()
		{
			if (_item.Owner is { SelectionMode: TreeViewSelectionMode.None })
				throw new InvalidOperationException("The tree does not allow selection.");
		}

		void Add()
		{
			if (_item.Owner is { } tree && _item.Node is { } node && !tree.SelectedNodes.Contains(node))
				tree.SelectedNodes.Add(node);
		}
	}

	public sealed class MenuBarItemExpand : IExpandCollapseProvider
	{
		readonly MenuBarItem _item;

		public MenuBarItemExpand(MenuBarItem item) => _item = item;

		public ExpandCollapseState ExpandCollapseState =>
			_item.IsMenuOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

		public void Collapse()
		{
			RequireEnabled(_item);
			_item.Close();
		}

		public void Expand()
		{
			RequireEnabled(_item);
			if (!_item.IsMenuOpen)
				_item.Open();
		}
	}
}
