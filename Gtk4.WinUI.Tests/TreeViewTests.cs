using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class TreeViewTests : GtkTestBase
{
	public sealed class Folder
	{
		public string Name { get; set; } = "";

		public ObservableCollection<Folder> Children { get; } = new ObservableCollection<Folder>();
	}

	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static TreeViewNode Node(string content, params TreeViewNode[] children)
	{
		var node = new TreeViewNode { Content = content };
		foreach (var child in children)
			node.Children.Add(child);
		return node;
	}

	static IEnumerable<DependencyObject> Flatten(DependencyObject d) =>
		d is FrameworkElement e
			? new[] { d }.Concat(e.LogicalChildrenForTests().SelectMany(Flatten))
			: new[] { d };

	static string[] Rows(TreeView view) => view.VisibleNodes.Select(n => (string)n.Content).ToArray();

	[Fact]
	public void Nodes_track_parent_depth_and_children()
	{
		Run(() =>
		{
			var leaf = Node("leaf");
			var mid = Node("mid", leaf);
			var top = Node("top", mid);
			Assert.Null(top.Parent);
			Assert.Same(top, mid.Parent);
			Assert.True(top.HasChildren);
			Assert.False(leaf.HasChildren);
			var view = new TreeView();
			view.RootNodes.Add(top);
			Assert.Equal(0, top.Depth);
			Assert.Equal(1, mid.Depth);
			Assert.Equal(2, leaf.Depth);
			Assert.Equal(1, view.RootNodes.Count);
			mid.Children.Remove(leaf);
			Assert.False(mid.HasChildren);
			Assert.Throws<System.ArgumentException>(() => top.Children.Add(mid));
		});
	}

	[Fact]
	public void Only_the_nodes_under_expanded_parents_are_rows_and_expansion_raises_the_events()
	{
		Run(() =>
		{
			var view = new TreeView();
			var a1 = Node("a1");
			var a = Node("a", a1, Node("a2"));
			var b = Node("b");
			view.RootNodes.Add(a);
			view.RootNodes.Add(b);
			var log = new List<string>();
			view.Expanding += (s, e) => log.Add("expanding:" + e.Node.Content + ":" + ReferenceEquals(e.Item, e.Node));
			view.Collapsed += (s, e) => log.Add("collapsed:" + e.Node.Content);
			Assert.Equal(new[] { "a", "b" }, Rows(view));
			view.Expand(a);
			Assert.Equal(new[] { "a", "a1", "a2", "b" }, Rows(view));
			Assert.True(a.IsExpanded);
			view.Collapse(a);
			Assert.Equal(new[] { "a", "b" }, Rows(view));
			a.IsExpanded = true;
			a1.Children.Add(Node("deep"));
			a1.IsExpanded = true;
			Assert.Equal(new[] { "a", "a1", "deep", "a2", "b" }, Rows(view));
			a.IsExpanded = false;
			Assert.Equal(new[] { "a", "b" }, Rows(view));
			a.IsExpanded = true;
			Assert.Equal(new[] { "a", "a1", "deep", "a2", "b" }, Rows(view));
			Assert.Equal(new[]
			{
				"expanding:a:True", "collapsed:a", "expanding:a:True", "expanding:a1:True", "collapsed:a",
				"expanding:a:True",
			}, log);
			Assert.Same(a1, view.NodeFromContainer(view.ContainerFromNode(a1)));
			Assert.Null(view.ContainerFromNode(b.Children.Count == 0 ? Node("x") : b));
		});
	}

	[Fact]
	public void Nodes_added_and_removed_while_shown_update_the_rows()
	{
		Run(() =>
		{
			var view = new TreeView();
			var a = Node("a", Node("a1"));
			a.IsExpanded = true;
			view.RootNodes.Add(a);
			view.RootNodes.Add(Node("b"));
			Assert.Equal(new[] { "a", "a1", "b" }, Rows(view));
			a.Children.Insert(0, Node("a0"));
			view.RootNodes.Insert(1, Node("mid"));
			Assert.Equal(new[] { "a", "a0", "a1", "mid", "b" }, Rows(view));
			view.RootNodes.Remove(a);
			Assert.Equal(new[] { "mid", "b" }, Rows(view));
			view.RootNodes.Clear();
			Assert.Empty(Rows(view));
		});
	}

	[Fact]
	public void Tapping_a_row_selects_it_raises_ItemInvoked_and_toggles_a_parent()
	{
		Run(() =>
		{
			var view = new TreeView();
			var a = Node("a", Node("a1"));
			var b = Node("b");
			view.RootNodes.Add(a);
			view.RootNodes.Add(b);
			var log = new List<string>();
			view.ItemInvoked += (s, e) => log.Add("invoked:" + ((TreeViewNode)e.InvokedItem).Content);
			view.SelectionChanged += (s, e) => log.Add(
				"sel:+" + string.Join(",", e.AddedItems.Cast<TreeViewNode>().Select(n => n.Content))
				+ "-" + string.Join(",", e.RemovedItems.Cast<TreeViewNode>().Select(n => n.Content)));

			Tap((UIElement)view.ContainerFromNode(a));
			Assert.Same(a, view.SelectedNode);
			Assert.Same(a, view.SelectedItem);
			Assert.True(a.IsExpanded, "a tap on a parent expands it");
			Tap((UIElement)view.ContainerFromNode(b));
			Assert.Same(b, view.SelectedNode);
			Assert.True(((TreeViewItem)view.ContainerFromNode(b)).IsSelected);
			Assert.False(((TreeViewItem)view.ContainerFromNode(a)).IsSelected);
			Assert.Equal(new[] { "sel:+a-", "invoked:a", "sel:+b-a", "invoked:b" }, log);
		});
	}

	[Fact]
	public void Handling_ItemInvoked_stops_the_expansion_and_the_glyph_toggles_without_invoking()
	{
		Run(() =>
		{
			var view = new TreeView();
			var a = Node("a", Node("a1"));
			view.RootNodes.Add(a);
			int invoked = 0;
			view.ItemInvoked += (s, e) => { invoked++; e.Handled = true; };
			Tap((UIElement)view.ContainerFromNode(a));
			Assert.False(a.IsExpanded);
			Assert.Equal(1, invoked);

			Tap(((TreeViewItem)view.ContainerFromNode(a)).GlyphElement);
			Assert.True(a.IsExpanded);
			Assert.Equal(1, invoked);
			Assert.True(((TreeViewItem)view.ContainerFromNode(a)).IsExpanded);
		});
	}

	[Fact]
	public void SelectionMode_Multiple_toggles_rows_and_None_selects_nothing()
	{
		Run(() =>
		{
			var view = new TreeView { SelectionMode = TreeViewSelectionMode.Multiple };
			var a = Node("a");
			var b = Node("b");
			var c = Node("c");
			foreach (var n in new[] { a, b, c })
				view.RootNodes.Add(n);
			Tap((UIElement)view.ContainerFromNode(a));
			Tap((UIElement)view.ContainerFromNode(c));
			Assert.Equal(new[] { a, c }, view.SelectedNodes.ToArray());
			Assert.Equal(new object[] { a, c }, view.SelectedItems.ToArray());
			Tap((UIElement)view.ContainerFromNode(a));
			Assert.Equal(new[] { c }, view.SelectedNodes.ToArray());
			view.SelectAll();
			Assert.Equal(3, view.SelectedNodes.Count);
			view.SelectedNodes.Remove(b);
			Assert.Equal(new[] { a, c }, view.SelectedNodes.ToArray());

			view.SelectionMode = TreeViewSelectionMode.Single;
			Assert.Single(view.SelectedNodes);
			view.SelectionMode = TreeViewSelectionMode.None;
			Assert.Empty(view.SelectedNodes);
			Assert.Null(view.SelectedItem);
			Tap((UIElement)view.ContainerFromNode(b));
			Assert.Empty(view.SelectedNodes);
		});
	}

	[Fact]
	public void SelectedItem_and_SelectedNode_set_in_code_select_the_row_and_a_removed_node_leaves_the_selection()
	{
		Run(() =>
		{
			var view = new TreeView();
			var a = Node("a");
			var b = Node("b");
			view.RootNodes.Add(a);
			view.RootNodes.Add(b);
			var changes = new List<string>();
			view.SelectionChanged += (s, e) => changes.Add(e.AddedItems.Count + "/" + e.RemovedItems.Count);
			view.SelectedItem = b;
			Assert.True(((TreeViewItem)view.ContainerFromNode(b)).IsSelected);
			view.SelectedNode = a;
			Assert.False(((TreeViewItem)view.ContainerFromNode(b)).IsSelected);
			view.RootNodes.Remove(a);
			Assert.Null(view.SelectedNode);
			Assert.Null(view.SelectedItem);
			Assert.Equal(new[] { "1/0", "1/1", "0/1" }, changes);
		});
	}

	[Fact]
	public void HasUnrealizedChildren_shows_an_expander_and_Expanding_fills_the_children()
	{
		Run(() =>
		{
			var view = new TreeView();
			var lazy = Node("lazy");
			lazy.HasUnrealizedChildren = true;
			view.RootNodes.Add(lazy);
			view.Expanding += (s, e) =>
			{
				if (e.Node.Children.Count == 0)
				{
					e.Node.Children.Add(Node("loaded1"));
					e.Node.Children.Add(Node("loaded2"));
					e.Node.HasUnrealizedChildren = false;
				}
			};
			var row = (TreeViewItem)view.ContainerFromNode(lazy);
			Assert.True(row.HasUnrealizedChildren);
			Assert.Equal(Visibility.Visible, row.TreeViewItemTemplateSettings.CollapsedGlyphVisibility);
			Tap(row);
			Assert.True(lazy.IsExpanded);
			Assert.Equal(new[] { "lazy", "loaded1", "loaded2" }, Rows(view));
			Assert.False(row.HasUnrealizedChildren);
			Assert.Equal(Visibility.Visible, row.TreeViewItemTemplateSettings.ExpandedGlyphVisibility);
		});
	}

	static DataTemplate FolderTemplate()
	{
		var template = new DataTemplate();
		template.TreeFactory = _ =>
		{
			var item = new TreeViewItem();
			item.SetBinding(TreeViewItem.ItemsSourceProperty, new Binding { Path = new PropertyPath("Children") });
			item.SetBinding(ContentControl.ContentProperty, new Binding { Path = new PropertyPath("Name") });
			return item;
		};
		return template;
	}

	[Fact]
	public void ItemsSource_with_a_TreeViewItem_template_builds_the_hierarchy_from_the_data()
	{
		Run(() =>
		{
			var docs = new Folder { Name = "docs" };
			docs.Children.Add(new Folder { Name = "a.txt" });
			docs.Children.Add(new Folder { Name = "b.txt" });
			var pics = new Folder { Name = "pics" };
			var data = new ObservableCollection<Folder> { docs, pics };
			var view = new TreeView { ItemTemplate = FolderTemplate(), ItemsSource = data };
			Assert.Equal(2, view.RootNodes.Count);
			Assert.Equal(new object[] { "docs", "pics" }, view.VisibleNodes.Select(n => ((Folder)n.Content).Name).ToArray());
			var docsNode = view.RootNodes[0];
			Assert.True(docsNode.HasChildren);
			Assert.Equal(2, docsNode.Children.Count);
			Assert.False(view.RootNodes[1].HasChildren);

			view.Expand(docsNode);
			Assert.Equal(4, view.VisibleNodes.Count);
			Assert.Equal("a.txt", ((TreeViewItem)view.ContainerFromNode(docsNode.Children[0])).Content);

			docs.Children.Add(new Folder { Name = "c.txt" });
			Assert.Equal(5, view.VisibleNodes.Count);
			Assert.Equal(3, docsNode.Children.Count);
			data.Add(new Folder { Name = "music" });
			Assert.Equal(6, view.VisibleNodes.Count);

			object? invoked = null;
			view.ItemInvoked += (s, e) => invoked = e.InvokedItem;
			Tap((UIElement)view.ContainerFromNode(docsNode.Children[1]));
			Assert.Same(docs.Children[1], invoked);
			Assert.Same(docs.Children[1], view.SelectedItem);
			Assert.Same(docs.Children[1], view.SelectedItems.Single());
			Assert.Same(view.ContainerFromNode(docsNode.Children[1]), view.ContainerFromItem(docs.Children[1]));
			Assert.Same(docs.Children[1], view.ItemFromContainer(view.ContainerFromNode(docsNode.Children[1])));

			data.Remove(pics);
			Assert.Equal(5, view.VisibleNodes.Count);
			Assert.Throws<System.InvalidOperationException>(() => new TreeView { RootNodes = { Node("x") } }.ItemsSource = data);
		});
	}

	[Fact]
	public void ItemsSource_with_a_plain_template_shows_each_item_through_it()
	{
		Run(() =>
		{
			var template = new DataTemplate();
			template.TreeFactory = _ =>
			{
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
				return text;
			};
			var view = new TreeView
			{
				ItemTemplate = template, ItemsSource = new List<Person> { new Person { Name = "x" }, new Person { Name = "y" } },
			};
			var row = (TreeViewItem)view.ContainerFromNode(view.RootNodes[1]);
			Assert.Contains(row.LogicalChildrenForTests().SelectMany(Flatten), d => d is TextBlock { Text: "y" });
			Assert.IsType<Person>(row.Content);
		});
	}

	[Fact]
	public void A_plain_item_template_is_realised_once_per_item()
	{
		Run(() =>
		{
			int built = 0;
			var template = new DataTemplate();
			template.TreeFactory = _ =>
			{
				built++;
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
				return text;
			};
			var view = new TreeView { ItemTemplate = template, ItemsSource = new List<Person> { new Person { Name = "x" } } };
			var row = (TreeViewItem)view.ContainerFromNode(view.RootNodes[0]);
			Assert.Contains(row.LogicalChildrenForTests().SelectMany(Flatten), d => d is TextBlock { Text: "x" });
			Assert.Equal(1, built);
		});
	}

	[Fact]
	public void Rows_are_stacked_and_indented_by_depth_in_a_real_window()
	{
		Run(() =>
		{
			var view = new TreeView();
			var child = Node("child", Node("grand"));
			child.IsExpanded = true;
			var root = Node("root", child);
			root.IsExpanded = true;
			view.RootNodes.Add(root);
			view.RootNodes.Add(Node("other"));
			using var h = new LayoutHarness(view, 300, 400);
			Assert.True(LayoutHarness.Pump(() => view.VisibleNodes.All(n => h.Allocation(
				(UIElement)view.ContainerFromNode(n)).Height > 0)));
			double Glyph(string name) =>
				h.Allocation(((TreeViewItem)view.ContainerFromNode(view.VisibleNodes.First(n => (string)n.Content == name)))
					.GlyphElement).X;
			double Top(string name) =>
				h.Allocation((UIElement)view.ContainerFromNode(view.VisibleNodes.First(n => (string)n.Content == name))).Y;
			Assert.Equal(16, Glyph("child") - Glyph("root"), 1);
			Assert.Equal(16, Glyph("grand") - Glyph("child"), 1);
			Assert.True(Top("child") > Top("root") && Top("grand") > Top("child") && Top("other") > Top("grand"));
			Assert.True(h.Allocation((UIElement)view.ContainerFromNode(root)).Height >= 32 - 1);
		});
	}
}
