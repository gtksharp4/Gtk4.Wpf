using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>TreeView: keyboard navigation, selection events, node moves, data binding and layout.</summary>
public class TreeViewDepthTests : GtkTestBase
{
	static TreeViewNode Node(string content, params TreeViewNode[] children)
	{
		var node = new TreeViewNode { Content = content };
		foreach (var child in children)
			node.Children.Add(child);
		return node;
	}

	static string[] Rows(TreeView view) => view.VisibleNodes.Select(n => (string)n.Content).ToArray();

	static void Key(TreeView view, WpfInput.Key key) => view.Peer.RaiseKeyDownForTest(key);

	static TreeView Sample()
	{
		var view = new TreeView();
		view.RootNodes.Add(Node("a", Node("a1"), Node("a2")));
		view.RootNodes.Add(Node("b"));
		return view;
	}

	[Fact]
	public void Down_and_Up_move_the_keyboard_row_without_selecting()
	{
		Run(() =>
		{
			var view = Sample();
			view.RootNodes[0].IsExpanded = true;
			Key(view, WpfInput.Key.Down);
			Assert.Equal("a", (string)view.KeyNode!.Content);
			Key(view, WpfInput.Key.Down);
			Key(view, WpfInput.Key.Down);
			Assert.Equal("a2", (string)view.KeyNode!.Content);
			Key(view, WpfInput.Key.Up);
			Assert.Equal("a1", (string)view.KeyNode!.Content);
			Assert.Null(view.SelectedNode);
			Key(view, WpfInput.Key.End);
			Assert.Equal("b", (string)view.KeyNode!.Content);
			Key(view, WpfInput.Key.Home);
			Assert.Equal("a", (string)view.KeyNode!.Content);
		});
	}

	[Fact]
	public void Right_expands_then_enters_the_children_and_Left_collapses_then_returns_to_the_parent()
	{
		Run(() =>
		{
			var view = Sample();
			var a = view.RootNodes[0];
			Key(view, WpfInput.Key.Down);
			Key(view, WpfInput.Key.Right);
			Assert.True(a.IsExpanded);
			Assert.Equal("a", (string)view.KeyNode!.Content);
			Key(view, WpfInput.Key.Right);
			Assert.Equal("a1", (string)view.KeyNode!.Content);
			Key(view, WpfInput.Key.Left);
			Assert.Equal("a", (string)view.KeyNode!.Content);
			Key(view, WpfInput.Key.Left);
			Assert.False(a.IsExpanded);
			Assert.Equal(new[] { "a", "b" }, Rows(view));
		});
	}

	[Fact]
	public void Enter_and_Space_invoke_the_keyboard_row_like_a_tap()
	{
		Run(() =>
		{
			var view = Sample();
			var log = new List<string>();
			view.ItemInvoked += (s, e) => log.Add("invoked:" + ((TreeViewNode)e.InvokedItem).Content);
			view.SelectionChanged += (s, e) => log.Add("selected");
			Key(view, WpfInput.Key.Down);
			Key(view, WpfInput.Key.Return);
			Assert.Equal(new[] { "selected", "invoked:a" }, log);
			Assert.True(view.RootNodes[0].IsExpanded);
			Assert.Same(view.RootNodes[0], view.SelectedNode);
			Key(view, WpfInput.Key.Space);
			Assert.False(view.RootNodes[0].IsExpanded);
		});
	}

	[Fact]
	public void Keys_do_nothing_on_an_empty_or_disabled_tree()
	{
		Run(() =>
		{
			var empty = new TreeView();
			Assert.False(empty.HandleKey(Windows.System.VirtualKey.Down));
			var view = Sample();
			view.IsEnabled = false;
			Assert.False(view.HandleKey(Windows.System.VirtualKey.Down));
			Assert.Null(view.KeyNode);
		});
	}

	[Fact]
	public void The_keyboard_row_is_dropped_when_its_parent_collapses()
	{
		Run(() =>
		{
			var view = Sample();
			view.RootNodes[0].IsExpanded = true;
			Key(view, WpfInput.Key.End);
			Key(view, WpfInput.Key.Up);
			Assert.Equal("a2", (string)view.KeyNode!.Content);
			view.RootNodes[0].IsExpanded = false;
			Assert.Null(view.KeyNode);
		});
	}

	[Fact]
	public void SelectionChanged_reports_added_and_removed_items_in_Multiple_mode()
	{
		Run(() =>
		{
			var view = Sample();
			view.SelectionMode = TreeViewSelectionMode.Multiple;
			var log = new List<string>();
			view.SelectionChanged += (s, e) => log.Add(
				string.Join("", e.AddedItems.Cast<TreeViewNode>().Select(n => "+" + n.Content))
				+ string.Join("", e.RemovedItems.Cast<TreeViewNode>().Select(n => "-" + n.Content)));
			view.InvokeNode(view.RootNodes[0]);
			view.InvokeNode(view.RootNodes[1]);
			view.InvokeNode(view.RootNodes[0]);
			Assert.Equal(new[] { "+a", "+b", "-a" }, log);
			Assert.Equal(new object[] { view.RootNodes[1] }, view.SelectedItems.ToArray());
		});
	}

	[Fact]
	public void SelectAll_selects_the_visible_rows_only()
	{
		Run(() =>
		{
			var view = Sample();
			view.SelectionMode = TreeViewSelectionMode.Multiple;
			view.SelectAll();
			Assert.Equal(2, view.SelectedNodes.Count);
			view.RootNodes[0].IsExpanded = true;
			view.SelectAll();
			Assert.Equal(4, view.SelectedNodes.Count);
		});
	}

	[Fact]
	public void A_node_moved_to_another_parent_changes_its_depth_and_rows()
	{
		Run(() =>
		{
			var view = Sample();
			var a = view.RootNodes[0];
			var b = view.RootNodes[1];
			a.IsExpanded = true;
			var a1 = a.Children[0];
			a.Children.Remove(a1);
			b.Children.Add(a1);
			Assert.Equal(1, a1.Depth);
			Assert.Same(b, a1.Parent);
			b.IsExpanded = true;
			Assert.Equal(new[] { "a", "a2", "b", "a1" }, Rows(view));
		});
	}

	[Fact]
	public void Removing_a_parent_removes_its_rows_and_its_selected_descendants()
	{
		Run(() =>
		{
			var view = Sample();
			var a = view.RootNodes[0];
			a.IsExpanded = true;
			view.SelectedNode = a.Children[1];
			Assert.Equal(new[] { "a", "a1", "a2", "b" }, Rows(view));
			view.RootNodes.Remove(a);
			Assert.Equal(new[] { "b" }, Rows(view));
			Assert.Null(view.SelectedNode);
		});
	}

	[Fact]
	public void Select_through_automation_is_one_selection_change_and_None_mode_refuses_it()
	{
		Run(() =>
		{
			var view = Sample();
			var changes = 0;
			view.SelectionChanged += (s, e) => changes++;
			var item = (TreeViewItem)view.ContainerFromNode(view.RootNodes[1]);
			var peer = Microsoft.UI.Xaml.Automation.Peers.FrameworkElementAutomationPeer.CreatePeerForElement(item);
			var select = (Microsoft.UI.Xaml.Automation.Provider.ISelectionItemProvider)peer.GetPattern(
				Microsoft.UI.Xaml.Automation.Peers.PatternInterface.SelectionItem)!;
			select.Select();
			Assert.Equal(1, changes);
			Assert.Same(view.RootNodes[1], view.SelectedNode);
			view.SelectionMode = TreeViewSelectionMode.None;
			Assert.Throws<System.InvalidOperationException>(() => select.Select());
		});
	}

	[Fact]
	public void A_disabled_row_cannot_be_tapped_into_the_selection()
	{
		Run(() =>
		{
			var view = Sample();
			((TreeViewItem)view.ContainerFromNode(view.RootNodes[1])).IsEnabled = false;
			var item = (TreeViewItem)view.ContainerFromNode(view.RootNodes[1]);
			var p = new Wpf.Point(2, 2);
			item.GlyphElement.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
			item.GlyphElement.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
			Assert.Null(view.SelectedNode);
		});
	}

	[Fact]
	public void ItemsSource_changes_add_and_remove_root_nodes()
	{
		Run(() =>
		{
			var source = new ObservableCollection<string> { "x", "y" };
			var view = new TreeView { ItemsSource = source };
			Assert.Equal(new[] { "x", "y" }, view.RootNodes.Select(n => (string)n.Content).ToArray());
			source.Add("z");
			source.RemoveAt(0);
			Assert.Equal(new[] { "y", "z" }, view.RootNodes.Select(n => (string)n.Content).ToArray());
			Assert.Equal(new[] { "y", "z" }, Rows(view));
		});
	}

	[Fact]
	public void Expanding_and_Collapsed_carry_the_data_item_of_an_ItemsSource_node()
	{
		Run(() =>
		{
			var source = new ObservableCollection<string> { "x" };
			var view = new TreeView { ItemsSource = source };
			var seen = new List<object>();
			view.Expanding += (s, e) => seen.Add(e.Item);
			view.Collapsed += (s, e) => seen.Add(e.Item);
			var node = view.RootNodes[0];
			node.HasUnrealizedChildren = true;
			view.Expand(node);
			view.Collapse(node);
			Assert.Equal(new object[] { "x", "x" }, seen);
		});
	}

	[Fact]
	public void Selecting_through_SelectedItems_and_SelectedNodes_agree_and_None_mode_ignores_them()
	{
		Run(() =>
		{
			var view = Sample();
			view.SelectedNodes.Add(view.RootNodes[1]);
			Assert.Same(view.RootNodes[1], view.SelectedNode);
			Assert.Equal(1, view.SelectedItems.Count);
			view.SelectionMode = TreeViewSelectionMode.None;
			Assert.Empty(view.SelectedNodes);
			view.SelectedNodes.Add(view.RootNodes[0]);
			Assert.Empty(view.SelectedNodes);
		});
	}

	[Fact]
	public void The_tree_scrolls_in_a_real_window_when_the_rows_do_not_fit()
	{
		Run(() =>
		{
			var view = new TreeView();
			for (var i = 0; i < 30; i++)
				view.RootNodes.Add(Node("row" + i));
			using var h = new LayoutHarness(view, 300, 150);
			Assert.True(LayoutHarness.Pump(() => view.RowsPanel.Peer.ActualHeight > 150));
			var viewer = (System.Windows.Controls.ScrollViewer)LogicalViewer(view);
			Assert.True(viewer.ExtentHeight > viewer.ViewportHeight);
			Assert.True(viewer.ViewportHeight <= 150);
		});
	}

	static Wpf.DependencyObject LogicalViewer(TreeView view)
	{
		var d = view.RowsPanel.Peer as Wpf.DependencyObject;
		while (d != null && d is not System.Windows.Controls.ScrollViewer)
			d = Wpf.Media.VisualTreeHelper.GetParent(d) ?? (d as Wpf.FrameworkElement)?.Parent;
		return d!;
	}

	[Fact]
	public void The_selected_row_background_follows_the_requested_theme()
	{
		Run(() =>
		{
			var view = Sample();
			view.SelectedNode = view.RootNodes[0];
			using var h = new LayoutHarness(view, 300, 150);
			var item = (TreeViewItem)view.ContainerFromNode(view.RootNodes[0]);
			view.RequestedTheme = ElementTheme.Light;
			Assert.Equal(ElementTheme.Light, item.ActualTheme);
			view.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(ElementTheme.Dark, item.ActualTheme);
			Assert.Equal(ElementTheme.Dark, view.ActualTheme);
		});
	}
}
