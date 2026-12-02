using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Appearance;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// TreeView items as WPF's Aero2 TreeViewItem draws them: a click on a header selects the item and focuses the tree,
/// the selected header is the system highlight with white text while the tree has keyboard focus within and the
/// inactive highlight (#F0F0F0) without it, and an explicit item Background wins.
/// </summary>
public class TreeViewSelectionChromeTests : WpfGtkTestBase
{
	static (WpfWindow Win, TreeView Tree, TextBox Other, TreeViewItem[] Items) Shown()
	{
		var child = new TreeViewItem { Header = "child" };
		var first = new TreeViewItem { Header = "first", IsExpanded = true };
		first.Items.Add(child);
		var second = new TreeViewItem { Header = "second" };
		var tree = new TreeView { Height = 150 };
		tree.Items.Add(first);
		tree.Items.Add(second);
		var other = new TextBox();
		var panel = new StackPanel();
		panel.Children.Add(other);
		panel.Children.Add(tree);
		var win = new WpfWindow { Content = panel, Width = 300, Height = 240 };
		win.Show();
		Assert.True(GtkPump.Until(() => tree.Widget.IsMapped && Header(second).IsMapped && Header(second).Width > 0),
			"never laid out");
		other.Focus();
		Assert.True(GtkPump.Until(() => other.IsKeyboardFocused && !tree.IsKeyboardFocusWithin), "the text box never got focus");
		GtkPump.For(250);
		return (win, tree, other, new[] { first, second, child });
	}

	static Gtk.Widget Header(TreeViewItem item) => ((Gtk.Expander)item.Widget).LabelWidget!;

	static (int R, int G, int B) HeaderColor(TreeViewItem item) => WidgetPixels.Capture(Header(item)).At(1, 1);

	static void Click(Gtk.Widget widget)
	{
		var model = widget.ObserveControllers();
		bool any = false;
		for (uint i = 0; i < model.NItems; i++)
			if (model.GetObject(i) is Gtk.GestureClick click)
			{
				GLib.Signal.Emit(click, "pressed", 1, 4.0, 4.0);
				any = true;
			}
		Assert.True(any, "the header has no click controller");
	}

	[Fact]
	public void A_click_on_a_header_selects_the_item_and_focuses_the_tree() => Run(() =>
	{
		var (win, tree, _, items) = Shown();
		try
		{
			Click(Header(items[1]));
			GtkPump.For(150);
			Assert.Same(items[1], tree.SelectedItem);
			Assert.True(items[1].IsSelected);
			Assert.True(tree.IsKeyboardFocusWithin, "the tree did not get keyboard focus");

			Click(Header(items[0]));
			Assert.Same(items[0], tree.SelectedItem);
			Assert.False(items[1].IsSelected);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_nested_item_selects_through_the_tree() => Run(() =>
	{
		var (win, tree, _, items) = Shown();
		try
		{
			Click(Header(items[2]));
			Assert.Same(items[2], tree.SelectedItem);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Selected_header_is_inactive_gray_until_the_tree_has_focus_then_the_highlight() => Run(() =>
	{
		var (win, tree, other, items) = Shown();
		try
		{
			items[1].IsSelected = true;
			GtkPump.For(150);
			Assert.False(tree.IsKeyboardFocusWithin);
			Assert.Equal((0xF0, 0xF0, 0xF0), HeaderColor(items[1]));
			Assert.NotEqual((0xF0, 0xF0, 0xF0), HeaderColor(items[0]));

			((Gtk.Expander)items[1].Widget).GrabFocus();
			Assert.True(GtkPump.Until(() => tree.IsKeyboardFocusWithin), "never focused");
			GtkPump.For(150);
			Assert.Equal((0x00, 0x78, 0xD7), HeaderColor(items[1]));

			other.Focus();
			Assert.True(GtkPump.Until(() => !tree.IsKeyboardFocusWithin), "the tree kept focus");
			GtkPump.For(150);
			Assert.Equal((0xF0, 0xF0, 0xF0), HeaderColor(items[1]));
		}
		finally { win.Close(); }
	});

	[Fact]
	public void SelectedItem_set_in_code_marks_the_header_and_clears_the_previous() => Run(() =>
	{
		var (win, tree, _, items) = Shown();
		try
		{
			tree.SelectedItem = items[0];
			GtkPump.For(150);
			Assert.Equal((0xF0, 0xF0, 0xF0), HeaderColor(items[0]));
			tree.SelectedItem = items[1];
			GtkPump.For(150);
			Assert.Equal((0xF0, 0xF0, 0xF0), HeaderColor(items[1]));
			Assert.NotEqual((0xF0, 0xF0, 0xF0), HeaderColor(items[0]));
		}
		finally { win.Close(); }
	});
}
