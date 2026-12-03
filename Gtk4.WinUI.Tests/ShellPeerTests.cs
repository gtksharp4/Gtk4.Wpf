using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using ExpandCollapseState = Microsoft.UI.Xaml.Automation.ExpandCollapseState;

namespace Gtk4.WinUI.Tests;

/// <summary>The automation peers of the list, tab, tree and menu bar controls and their patterns.</summary>
public class ShellPeerTests : GtkTestBase
{
	static AutomationPeer PeerOf(UIElement e) => FrameworkElementAutomationPeer.CreatePeerForElement(e);

	static T Pattern<T>(UIElement e, PatternInterface pattern) where T : class =>
		(T)PeerOf(e).GetPattern(pattern)!;

	static ListView List(params string[] items)
	{
		var list = new ListView();
		foreach (var i in items)
			list.Items.Add(i);
		return list;
	}

	static UIElement[] Selected(ISelectionProvider provider) =>
		provider.GetSelection().Select(p => ((FrameworkElementAutomationPeer)p.Peer).Owner).ToArray();

	[Fact]
	public void A_ListView_has_the_list_peer_with_the_selection_pattern_following_the_mode()
	{
		Run(() =>
		{
			var list = List("a", "b", "c");
			var peer = PeerOf(list);
			Assert.IsType<ListViewAutomationPeer>(peer);
			Assert.Equal(AutomationControlType.List, peer.GetAutomationControlType());
			var selection = Pattern<ISelectionProvider>(list, PatternInterface.Selection);
			Assert.False(selection.CanSelectMultiple);
			Assert.Empty(selection.GetSelection());
			list.SelectionMode = ListViewSelectionMode.Extended;
			Assert.True(selection.CanSelectMultiple);
			list.SelectedIndex = 2;
			Assert.Equal(new UIElement[] { (UIElement)list.ContainerFromIndex(2) }, Selected(selection));
		});
	}

	[Fact]
	public void A_GridView_and_its_items_get_their_own_peer_types()
	{
		Run(() =>
		{
			var grid = new GridView();
			grid.Items.Add("tile");
			Assert.IsType<GridViewAutomationPeer>(PeerOf(grid));
			var item = (GridViewItem)grid.ContainerFromIndex(0);
			Assert.IsType<GridViewItemAutomationPeer>(PeerOf(item));
			Assert.Equal(AutomationControlType.ListItem, PeerOf(item).GetAutomationControlType());
			Assert.Equal("tile", PeerOf(item).GetName());
			var selection = Pattern<ISelectionItemProvider>(item, PatternInterface.SelectionItem);
			selection.Select();
			Assert.True(item.IsSelected);
			Assert.True(selection.IsSelected);
			Assert.Same(grid, ((FrameworkElementAutomationPeer)selection.SelectionContainer.Peer).Owner);
		});
	}

	[Fact]
	public void The_item_peer_names_the_content_and_selects_through_SelectionItem()
	{
		Run(() =>
		{
			var list = List("a", "b");
			var second = (ListViewItem)list.ContainerFromIndex(1);
			var peer = PeerOf(second);
			Assert.Equal("b", peer.GetName());
			Assert.Equal(AutomationControlType.ListItem, peer.GetAutomationControlType());
			var item = Pattern<ISelectionItemProvider>(second, PatternInterface.SelectionItem);
			Assert.False(item.IsSelected);
			item.Select();
			Assert.Equal("b", list.SelectedItem);
			Assert.True(item.IsSelected);
			item.RemoveFromSelection();
			Assert.Equal(-1, list.SelectedIndex);
		});
	}

	[Fact]
	public void AddToSelection_fails_in_single_mode_when_another_item_is_selected_and_works_in_multiple_mode()
	{
		Run(() =>
		{
			var list = List("a", "b", "c");
			list.SelectedIndex = 0;
			var third = Pattern<ISelectionItemProvider>((UIElement)list.ContainerFromIndex(2), PatternInterface.SelectionItem);
			Assert.Throws<InvalidOperationException>(() => third.AddToSelection());
			list.SelectionMode = ListViewSelectionMode.Multiple;
			third.AddToSelection();
			Assert.Equal(new object[] { "a", "c" }, list.SelectedItems.ToArray());
			Assert.Equal(2, Selected(Pattern<ISelectionProvider>(list, PatternInterface.Selection)).Length);
		});
	}

	[Fact]
	public void A_disabled_item_refuses_selection_through_automation()
	{
		Run(() =>
		{
			var list = new ListView();
			list.Items.Add(new ListViewItem { Content = "off", IsEnabled = false });
			var item = Pattern<ISelectionItemProvider>((UIElement)list.ContainerFromIndex(0), PatternInterface.SelectionItem);
			Assert.Throws<System.Windows.Automation.ElementNotEnabledException>(() => item.Select());
			Assert.Equal(-1, list.SelectedIndex);
		});
	}

	[Fact]
	public void Invoke_exists_on_a_list_item_only_while_ItemClick_is_enabled_and_raises_it()
	{
		Run(() =>
		{
			var list = List("a", "b");
			var item = (ListViewItem)list.ContainerFromIndex(1);
			Assert.Null(PeerOf(item).GetPattern(PatternInterface.Invoke));
			list.IsItemClickEnabled = true;
			var clicked = new System.Collections.Generic.List<object>();
			list.ItemClick += (s, e) => clicked.Add(e.ClickedItem);
			Pattern<IInvokeProvider>(item, PatternInterface.Invoke).Invoke();
			Assert.Equal(new object[] { "b" }, clicked);
			Assert.Equal("b", list.SelectedItem);
		});
	}

	[Fact]
	public void ScrollItem_scrolls_the_item_into_view_without_failing_before_layout()
	{
		Run(() =>
		{
			var list = List("a", "b", "c");
			var scroll = Pattern<IScrollItemProvider>((UIElement)list.ContainerFromIndex(2), PatternInterface.ScrollItem);
			scroll.ScrollIntoView();
		});
	}

	[Fact]
	public void TabView_and_its_tabs_have_tab_peers_with_one_selected_tab()
	{
		Run(() =>
		{
			var tabs = new TabView();
			var one = new TabViewItem { Header = "One", Content = new Border() };
			var two = new TabViewItem { Header = "Two", Content = new Border() };
			tabs.TabItems.Add(one);
			tabs.TabItems.Add(two);
			Assert.IsType<TabViewAutomationPeer>(PeerOf(tabs));
			Assert.Equal(AutomationControlType.Tab, PeerOf(tabs).GetAutomationControlType());
			Assert.IsType<TabViewItemAutomationPeer>(PeerOf(two));
			Assert.Equal(AutomationControlType.TabItem, PeerOf(two).GetAutomationControlType());
			Assert.Equal("Two", PeerOf(two).GetName());
			var selection = Pattern<ISelectionProvider>(tabs, PatternInterface.Selection);
			Assert.False(selection.CanSelectMultiple);
			Assert.True(selection.IsSelectionRequired);
			Assert.Equal(new UIElement[] { one }, Selected(selection));
			var item = Pattern<ISelectionItemProvider>(two, PatternInterface.SelectionItem);
			Assert.False(item.IsSelected);
			item.Select();
			Assert.Equal(1, tabs.SelectedIndex);
			Assert.True(item.IsSelected);
			Assert.Equal(new UIElement[] { two }, Selected(selection));
			Assert.Throws<InvalidOperationException>(() => item.RemoveFromSelection());
		});
	}

	static TreeView Tree()
	{
		var tree = new TreeView();
		var root = new TreeViewNode { Content = "root" };
		root.Children.Add(new TreeViewNode { Content = "leaf" });
		tree.RootNodes.Add(root);
		return tree;
	}

	[Fact]
	public void A_TreeViewItem_peer_expands_collapses_and_selects_through_patterns()
	{
		Run(() =>
		{
			var tree = Tree();
			var root = tree.RootNodes[0];
			var item = (TreeViewItem)tree.ContainerFromNode(root);
			var peer = PeerOf(item);
			Assert.IsType<TreeViewItemAutomationPeer>(peer);
			Assert.Equal(AutomationControlType.TreeItem, peer.GetAutomationControlType());
			var expand = Pattern<IExpandCollapseProvider>(item, PatternInterface.ExpandCollapse);
			Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
			expand.Expand();
			Assert.True(root.IsExpanded);
			Assert.Equal(ExpandCollapseState.Expanded, expand.ExpandCollapseState);
			var leaf = (TreeViewItem)tree.ContainerFromNode(root.Children[0]);
			Assert.Equal(ExpandCollapseState.LeafNode,
				Pattern<IExpandCollapseProvider>(leaf, PatternInterface.ExpandCollapse).ExpandCollapseState);
			Assert.Throws<InvalidOperationException>(
				() => Pattern<IExpandCollapseProvider>(leaf, PatternInterface.ExpandCollapse).Expand());
			var selection = Pattern<ISelectionItemProvider>(leaf, PatternInterface.SelectionItem);
			selection.Select();
			Assert.Same(root.Children[0], tree.SelectedNode);
			Assert.True(selection.IsSelected);
			expand.Collapse();
			Assert.False(root.IsExpanded);
		});
	}

	[Fact]
	public void A_MenuBar_and_its_menus_have_peers_and_invoke_opens_the_menu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 300);
			var file = new MenuBarItem { Title = "File" };
			file.Items.Add(new MenuFlyoutItem { Text = "New" });
			var bar = new MenuBar { VerticalAlignment = VerticalAlignment.Top };
			bar.Items.Add(file);
			h.Root.Children.Add(bar);
			OverlayHarness.Settle(bar);
			Assert.IsType<MenuBarAutomationPeer>(PeerOf(bar));
			Assert.Equal(AutomationControlType.MenuBar, PeerOf(bar).GetAutomationControlType());
			var peer = PeerOf(file);
			Assert.IsType<MenuBarItemAutomationPeer>(peer);
			Assert.Equal(AutomationControlType.MenuItem, peer.GetAutomationControlType());
			Assert.Equal("File", peer.GetName());
			var expand = Pattern<IExpandCollapseProvider>(file, PatternInterface.ExpandCollapse);
			Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
			Pattern<IInvokeProvider>(file, PatternInterface.Invoke).Invoke();
			Assert.Equal(ExpandCollapseState.Expanded, expand.ExpandCollapseState);
			expand.Collapse();
			Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
		});
	}
}
