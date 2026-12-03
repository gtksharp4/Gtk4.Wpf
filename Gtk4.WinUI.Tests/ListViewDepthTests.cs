using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.System;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>ListView and GridView: source changes, click and selection order, keyboard rules and layout.</summary>
public class ListViewDepthTests : GtkTestBase
{
	sealed class Person
	{
		public string Name { get; set; } = "";

		public int Age { get; set; }

		public override string ToString() => Name;
	}

	static ListView Make(params object[] items)
	{
		var list = new ListView();
		foreach (var item in items)
			list.Items.Add(item);
		return list;
	}

	static ListViewItem Row(ListViewBase list, int index) => (ListViewItem)list.ContainerFromIndex(index);

	[Fact]
	public void Moving_an_item_in_the_source_keeps_the_containers_and_the_selection_consistent()
	{
		Run(() =>
		{
			var source = new ObservableCollection<string> { "a", "b", "c" };
			var list = new ListView { ItemsSource = source };
			list.SelectedItem = "b";
			source.Move(1, 2);
			Assert.Equal(new object[] { "a", "c", "b" }, Enumerable.Range(0, 3).Select(i => list.ItemFromContainer(list.ContainerFromIndex(i))).ToArray());
			Assert.Equal(list.SelectedIndex >= 0 ? "b" : null, list.SelectedItem);
			for (var i = 0; i < 3; i++)
				Assert.Equal(i == list.SelectedIndex, Row(list, i).IsSelected);
		});
	}

	[Fact]
	public void Replacing_the_ItemsSource_detaches_the_old_collection_and_clears_the_selection()
	{
		Run(() =>
		{
			var first = new ObservableCollection<string> { "a", "b" };
			var list = new ListView { ItemsSource = first };
			list.SelectedIndex = 1;
			var removed = new List<object>();
			list.SelectionChanged += (s, e) => removed.AddRange(e.RemovedItems);
			list.ItemsSource = new ObservableCollection<string> { "x" };
			Assert.Equal(-1, list.SelectedIndex);
			Assert.Equal(new object[] { "b" }, removed);
			first.Add("late");
			Assert.Equal(1, list.Items.Count);
			Assert.Null(list.ContainerFromIndex(1));
			list.ItemsSource = null!;
			Assert.Equal(0, list.Items.Count);
		});
	}

	[Fact]
	public void ItemClick_is_raised_only_when_enabled_and_before_SelectionChanged()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			var log = new List<string>();
			list.ItemClick += (s, e) => log.Add("click:" + e.ClickedItem);
			list.SelectionChanged += (s, e) => log.Add("selection");
			list.HandleContainerTap(Row(list, 0), false, false);
			Assert.Equal(new[] { "selection" }, log);
			log.Clear();
			list.IsItemClickEnabled = true;
			list.HandleContainerTap(Row(list, 1), false, false);
			Assert.Equal(new[] { "click:b", "selection" }, log);
		});
	}

	[Fact]
	public void ItemClick_is_raised_in_every_selection_mode_including_None()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			list.IsItemClickEnabled = true;
			var clicked = new List<object>();
			list.ItemClick += (s, e) => clicked.Add(e.ClickedItem);
			list.SelectionMode = ListViewSelectionMode.None;
			list.HandleContainerTap(Row(list, 1), false, false);
			Assert.Equal(new object[] { "b" }, clicked);
			Assert.Equal(-1, list.SelectedIndex);
			list.SelectionMode = ListViewSelectionMode.Multiple;
			list.HandleContainerTap(Row(list, 0), false, false);
			list.HandleContainerTap(Row(list, 0), false, false);
			Assert.Equal(3, clicked.Count);
			Assert.Equal(-1, list.SelectedIndex);
		});
	}

	[Fact]
	public void A_disabled_item_is_not_selected_by_the_pointer()
	{
		Run(() =>
		{
			var list = new ListView();
			list.Items.Add(new ListViewItem { Content = "off", IsEnabled = false });
			list.Items.Add(new ListViewItem { Content = "on" });
			var clicks = 0;
			list.IsItemClickEnabled = true;
			list.ItemClick += (s, e) => clicks++;
			var peer = Row(list, 0).Peer;
			peer.RaiseMouseButton(System.Windows.Input.MouseButton.Left, new System.Windows.Point(2, 2), 1, true);
			peer.RaiseMouseButton(System.Windows.Input.MouseButton.Left, new System.Windows.Point(2, 2), 1, false);
			Assert.Equal(-1, list.SelectedIndex);
			Assert.Equal(0, clicks);
		});
	}

	[Fact]
	public void Down_and_Up_move_the_single_selection_and_stop_at_the_ends()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			list.SelectedIndex = 0;
			Assert.True(list.HandleKey(VirtualKey.Down, false, false));
			Assert.Equal(1, list.SelectedIndex);
			list.HandleKey(VirtualKey.Down, false, false);
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(2, list.SelectedIndex);
			list.HandleKey(VirtualKey.Up, false, false);
			list.HandleKey(VirtualKey.Up, false, false);
			list.HandleKey(VirtualKey.Up, false, false);
			Assert.Equal(0, list.SelectedIndex);
			list.HandleKey(VirtualKey.End, false, false);
			Assert.Equal(2, list.SelectedIndex);
			list.HandleKey(VirtualKey.Home, false, false);
			Assert.Equal(0, list.SelectedIndex);
		});
	}

	[Fact]
	public void The_first_arrow_key_on_a_list_without_selection_selects_the_first_item()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(0, list.SelectedIndex);
			var other = Make("a", "b", "c");
			other.HandleKey(VirtualKey.Up, false, false);
			Assert.Equal(0, other.SelectedIndex);
		});
	}

	[Fact]
	public void Letter_keys_and_an_empty_list_leave_keys_unhandled()
	{
		Run(() =>
		{
			Assert.False(Make().HandleKey(VirtualKey.Down, false, false));
			var list = Make("a");
			Assert.False(list.HandleKey(VirtualKey.B, false, false));
			Assert.False(list.HandleKey(VirtualKey.Enter, false, false));
		});
	}

	[Fact]
	public void Shift_arrows_extend_an_extended_selection_from_the_anchor()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c", "d", "e");
			list.SelectionMode = ListViewSelectionMode.Extended;
			list.HandleContainerTap(Row(list, 1), false, false);
			list.HandleKey(VirtualKey.Down, false, true);
			list.HandleKey(VirtualKey.Down, false, true);
			Assert.Equal(new object[] { "b", "c", "d" }, list.SelectedItems.ToArray());
			list.HandleKey(VirtualKey.Up, false, true);
			Assert.Equal(new object[] { "b", "c" }, list.SelectedItems.ToArray());
			list.HandleKey(VirtualKey.Up, false, true);
			list.HandleKey(VirtualKey.Up, false, true);
			Assert.Equal(new object[] { "a", "b" }, list.SelectedItems.ToArray());
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(new object[] { "b" }, list.SelectedItems.ToArray());
		});
	}

	[Fact]
	public void Ctrl_arrows_move_without_changing_an_extended_selection_and_Ctrl_Space_toggles()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c", "d");
			list.SelectionMode = ListViewSelectionMode.Extended;
			list.HandleContainerTap(Row(list, 0), false, false);
			list.HandleKey(VirtualKey.Down, true, false);
			list.HandleKey(VirtualKey.Down, true, false);
			Assert.Equal(new object[] { "a" }, list.SelectedItems.ToArray());
			list.HandleKey(VirtualKey.Space, true, false);
			Assert.Equal(new object[] { "a", "c" }, list.SelectedItems.ToArray());
			list.HandleKey(VirtualKey.Space, true, false);
			Assert.Equal(new object[] { "a" }, list.SelectedItems.ToArray());
		});
	}

	[Fact]
	public void Ctrl_A_selects_everything_in_the_multiple_modes_only()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			Assert.False(list.HandleKey(VirtualKey.A, true, false));
			Assert.Empty(list.SelectedItems);
			list.SelectionMode = ListViewSelectionMode.Multiple;
			Assert.True(list.HandleKey(VirtualKey.A, true, false));
			Assert.Equal(3, list.SelectedItems.Count);
			list.SelectionMode = ListViewSelectionMode.Single;
			Assert.Equal(1, list.SelectedItems.Count);
			Assert.Equal("a", list.SelectedItem);
		});
	}

	[Fact]
	public void A_GridView_moves_by_columns_with_Up_and_Down_and_by_one_with_Left_and_Right()
	{
		Run(() =>
		{
			var grid = new GridView { ColumnsOverride = 3 };
			for (var i = 0; i < 8; i++)
				grid.Items.Add("t" + i);
			grid.SelectedIndex = 1;
			grid.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(4, grid.SelectedIndex);
			grid.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(7, grid.SelectedIndex);
			grid.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(7, grid.SelectedIndex);
			grid.HandleKey(VirtualKey.Left, false, false);
			Assert.Equal(6, grid.SelectedIndex);
			grid.HandleKey(VirtualKey.Up, false, false);
			Assert.Equal(3, grid.SelectedIndex);
			grid.HandleKey(VirtualKey.Right, false, false);
			Assert.Equal(4, grid.SelectedIndex);
		});
	}

	[Fact]
	public void DisplayMemberPath_and_ItemTemplateSelector_decide_what_an_item_shows()
	{
		Run(() =>
		{
			var list = new ListView { DisplayMemberPath = "Name" };
			list.Items.Add(new Person { Name = "Ada", Age = 36 });
			var item = Row(list, 0);
			Assert.Equal("Ada", Texts(item).Single());
			var tall = new ListView { ItemsSource = new[] { new Person { Name = "Bo", Age = 50 } } };
			tall.ItemTemplate = Microsoft.UI.Xaml.Markup.GtkTemplateRuntime.CreateDataTemplate(_ => new TextBlock { Text = "tmpl" });
			Assert.Equal("tmpl", Texts(Row(tall, 0)).Single());
		});
	}

	static IEnumerable<string> Texts(DependencyObject root) => Flatten(root).OfType<TextBlock>().Select(t => t.Text);

	static IEnumerable<DependencyObject> Flatten(DependencyObject d) =>
		d is FrameworkElement e
			? new[] { d }.Concat(e.LogicalChildrenForTests().SelectMany(Flatten))
			: new[] { d };

	[Fact]
	public void The_container_lookups_round_trip_and_unknown_containers_give_minus_one()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			var second = list.ContainerFromItem("b");
			Assert.Equal(1, list.IndexFromContainer(second));
			Assert.Equal("b", list.ItemFromContainer(second));
			Assert.Same(list, ItemsControl.ItemsControlFromItemContainer(second));
			Assert.Equal(-1, list.IndexFromContainer(new ListViewItem()));
			Assert.Null(list.ContainerFromItem("missing"));
			Assert.Null(list.ContainerFromIndex(5));
		});
	}

	[Fact]
	public void SelectionChanged_sender_is_the_list_and_selecting_the_selected_item_again_is_silent()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			object? sender = null;
			var count = 0;
			list.SelectionChanged += (s, e) => { sender = s; count++; };
			list.SelectedItem = "a";
			list.SelectedItem = "a";
			list.SelectedIndex = 0;
			Assert.Same(list, sender);
			Assert.Equal(1, count);
		});
	}

	[Fact]
	public void SelectedIndex_out_of_range_and_an_unknown_item_clear_the_selection()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			list.SelectedIndex = 1;
			list.SelectedIndex = 9;
			Assert.Equal(-1, list.SelectedIndex);
			list.SelectedIndex = 0;
			list.SelectedItem = "missing";
			Assert.Equal(-1, list.SelectedIndex);
			Assert.Null(list.SelectedItem);
		});
	}

	[Fact]
	public void The_selected_background_follows_the_requested_theme()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			list.SelectedIndex = 0;
			using var h = new LayoutHarness(list, 200, 100);
			var item = Row(list, 0);
			var light = ColorOf(item);
			list.RequestedTheme = ElementTheme.Dark;
			Assert.NotEqual(light, ColorOf(item));
		});
	}

	static object ColorOf(ListViewItem item)
	{
		// The selection plate is the template part "Root", a sibling of the layout under the template's overlay grid.
		var root = FrameworkElement.FindNameIn(item.TemplateRoot!, "Root") as Border;
		Assert.NotNull(root);
		return (root.Background as Microsoft.UI.Xaml.Media.SolidColorBrush)?.Color ?? default(Windows.UI.Color);
	}

	[Fact]
	public void Rows_are_stacked_in_a_real_window_and_stretch_to_the_list_width()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			using var h = new LayoutHarness(list, 240, 300);
			var rows = Enumerable.Range(0, 3).Select(i => h.Allocation(Row(list, i))).ToArray();
			Assert.True(rows[1].Y >= rows[0].Y + rows[0].Height - 1);
			Assert.True(rows[2].Y >= rows[1].Y + rows[1].Height - 1);
			Assert.All(rows, r => Assert.InRange(r.Width, 200, 240));
		});
	}

	[Fact]
	public void A_GridView_wraps_tiles_in_a_real_window_so_the_second_row_starts_at_the_left()
	{
		Run(() =>
		{
			var grid = new GridView();
			for (var i = 0; i < 6; i++)
				grid.Items.Add(new GridViewItem { Content = "t" + i, Width = 100, Height = 40 });
			using var h = new LayoutHarness(grid, 330, 300);
			var first = h.Allocation(grid.ContainerFromIndex(0) as UIElement ?? throw new System.Exception());
			var last = h.Allocation((UIElement)grid.ContainerFromIndex(3));
			Assert.True(last.Y > first.Y);
			Assert.True(last.X < 150);
		});
	}
}
