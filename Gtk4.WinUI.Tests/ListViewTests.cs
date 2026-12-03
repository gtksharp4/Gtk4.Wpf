using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class ListViewTests : GtkTestBase
{
	static ListView Make(params string[] items)
	{
		var list = new ListView();
		foreach (var item in items)
			list.Items.Add(item);
		return list;
	}

	static ListViewItem Row(ListView list, int index) => (ListViewItem)list.ContainerFromIndex(index);

	[Fact]
	public void A_ListView_wraps_plain_items_in_ListViewItems_and_defaults_to_single_selection()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			Assert.Equal(ListViewSelectionMode.Single, list.SelectionMode);
			Assert.IsType<ItemsStackPanel>(list.ItemsPanelRoot);
			Assert.IsType<ListViewItem>(list.ContainerFromIndex(0));
			Assert.Equal(-1, list.SelectedIndex);
			Assert.Null(list.SelectedItem);
		});
	}

	[Fact]
	public void SelectedIndex_and_SelectedItem_select_and_raise_one_SelectionChanged()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			var events = new List<SelectionChangedEventArgs>();
			list.SelectionChanged += (s, e) => events.Add(e);

			list.SelectedIndex = 1;
			Assert.Equal("b", list.SelectedItem);
			Assert.True(Row(list, 1).IsSelected);
			Assert.False(Row(list, 0).IsSelected);
			Assert.Single(events);
			Assert.Equal(new object[] { "b" }, events[0].AddedItems.ToArray());
			Assert.Empty(events[0].RemovedItems);

			list.SelectedItem = "c";
			Assert.Equal(2, list.SelectedIndex);
			Assert.False(Row(list, 1).IsSelected);
			Assert.True(Row(list, 2).IsSelected);
			Assert.Equal(2, events.Count);
			Assert.Equal(new object[] { "b" }, events[1].RemovedItems.ToArray());
			Assert.Equal(new object[] { "c" }, events[1].AddedItems.ToArray());

			list.SelectedIndex = -1;
			Assert.Null(list.SelectedItem);
			Assert.Equal(3, events.Count);
			Assert.False(Row(list, 2).IsSelected);
		});
	}

	[Fact]
	public void A_selection_set_before_the_items_exist_is_applied_when_they_arrive()
	{
		Run(() =>
		{
			var list = new ListView { SelectedIndex = 1 };
			list.Items.Add("a");
			list.Items.Add("b");
			Assert.Equal("b", list.SelectedItem);
			Assert.True(Row(list, 1).IsSelected);
		});
	}

	[Fact]
	public void SelectionMode_None_clears_and_ignores_the_selection()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			list.SelectedIndex = 0;
			list.SelectionMode = ListViewSelectionMode.None;
			Assert.Equal(-1, list.SelectedIndex);
			Assert.False(Row(list, 0).IsSelected);
			list.SelectedIndex = 1;
			Assert.Equal(-1, list.SelectedIndex);
			list.SelectedItem = "b";
			Assert.Null(list.SelectedItem);
		});
	}

	[Fact]
	public void Multiple_selection_collects_SelectedItems_in_item_order()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c", "d");
			list.SelectionMode = ListViewSelectionMode.Multiple;
			var events = new List<SelectionChangedEventArgs>();
			list.SelectionChanged += (s, e) => events.Add(e);
			list.HandleContainerTap(Row(list, 2), false, false);
			list.HandleContainerTap(Row(list, 0), false, false);
			Assert.Equal(new object[] { "a", "c" }, list.SelectedItems.ToArray());
			Assert.Equal("a", list.SelectedItem);
			Assert.Equal(0, list.SelectedIndex);
			list.HandleContainerTap(Row(list, 2), false, false);
			Assert.Equal(new object[] { "a" }, list.SelectedItems.ToArray());
			Assert.Equal(3, events.Count);
			Assert.Equal(new object[] { "c" }, events[2].RemovedItems.ToArray());

			list.SelectAll();
			Assert.Equal(4, list.SelectedItems.Count);
			Assert.All(Enumerable.Range(0, 4), i => Assert.True(Row(list, i).IsSelected));
			list.SelectedItems.Clear();
			Assert.Empty(list.SelectedItems);
			list.SelectedItems.Add("b");
			Assert.Equal("b", list.SelectedItem);
		});
	}

	[Fact]
	public void Extended_selection_honours_control_and_shift()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c", "d", "e");
			list.SelectionMode = ListViewSelectionMode.Extended;
			list.HandleContainerTap(Row(list, 1), false, false);
			Assert.Equal(new object[] { "b" }, list.SelectedItems.ToArray());
			list.HandleContainerTap(Row(list, 3), false, true);
			Assert.Equal(new object[] { "b", "c", "d" }, list.SelectedItems.ToArray());
			list.HandleContainerTap(Row(list, 4), true, false);
			Assert.Equal(new object[] { "b", "c", "d", "e" }, list.SelectedItems.ToArray());
			list.HandleContainerTap(Row(list, 0), false, false);
			Assert.Equal(new object[] { "a" }, list.SelectedItems.ToArray());
		});
	}

	[Fact]
	public void Single_selection_keeps_the_item_selected_on_a_second_tap_and_ItemClick_reports_the_item()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			var clicked = new List<object>();
			list.ItemClick += (s, e) => clicked.Add(e.ClickedItem);
			list.HandleContainerTap(Row(list, 0), false, false);
			Assert.Empty(clicked);
			list.IsItemClickEnabled = true;
			list.HandleContainerTap(Row(list, 1), false, false);
			list.HandleContainerTap(Row(list, 1), false, false);
			Assert.Equal(new object[] { "b", "b" }, clicked.ToArray());
			Assert.Equal("b", list.SelectedItem);
		});
	}

	[Fact]
	public void Removing_or_inserting_items_keeps_the_selection_on_the_same_item()
	{
		Run(() =>
		{
			var source = new ObservableCollection<string> { "a", "b", "c" };
			var list = new ListView { ItemsSource = source };
			list.SelectedItem = "c";
			source.Insert(0, "z");
			Assert.Equal(3, list.SelectedIndex);
			Assert.Equal("c", list.SelectedItem);
			Assert.True(Row(list, 3).IsSelected);

			var events = new List<SelectionChangedEventArgs>();
			list.SelectionChanged += (s, e) => events.Add(e);
			source.RemoveAt(0);
			Assert.Equal(2, list.SelectedIndex);
			Assert.Empty(events);

			source.RemoveAt(2);
			Assert.Equal(-1, list.SelectedIndex);
			Assert.Null(list.SelectedItem);
			Assert.Single(events);
			Assert.Equal(new object[] { "c" }, events[0].RemovedItems.ToArray());
		});
	}

	[Fact]
	public void Clearing_the_source_reports_the_removed_selection()
	{
		Run(() =>
		{
			var source = new ObservableCollection<string> { "a", "b" };
			var list = new ListView { ItemsSource = source, SelectedIndex = 1 };
			var events = new List<SelectionChangedEventArgs>();
			list.SelectionChanged += (s, e) => events.Add(e);
			source.Clear();
			Assert.Equal(-1, list.SelectedIndex);
			Assert.Single(events);
			Assert.Equal(new object[] { "b" }, events[0].RemovedItems.ToArray());
		});
	}

	[Fact]
	public void SelectedValuePath_picks_a_property_of_the_selected_item()
	{
		Run(() =>
		{
			var list = new ListView { SelectedValuePath = "Id" };
			list.Items.Add(new Person { Name = "Ann", Id = 7 });
			list.Items.Add(new Person { Name = "Bob", Id = 9 });
			list.SelectedIndex = 1;
			Assert.Equal(9, list.SelectedValue);
			list.SelectedValue = 7;
			Assert.Equal(0, list.SelectedIndex);
		});
	}

	[Fact]
	public void ListViewItems_declared_as_items_are_their_own_containers_and_IsSelected_selects()
	{
		Run(() =>
		{
			var list = new ListView();
			var first = new ListViewItem { Content = "one" };
			var second = new ListViewItem { Content = "two", IsSelected = true };
			list.Items.Add(first);
			list.Items.Add(second);
			Assert.Same(first, list.ContainerFromIndex(0));
			Assert.Equal(1, list.SelectedIndex);
			Assert.Same(second, list.SelectedItem);
			first.IsSelected = true;
			Assert.Equal(0, list.SelectedIndex);
			Assert.False(second.IsSelected);
		});
	}

	[Fact]
	public void A_selected_item_shows_the_Fluent_selected_background_unless_it_has_its_own()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			list.SelectedIndex = 0;
			var root = (Border)FrameworkElement.FindNameIn(Row(list, 0).TemplateRoot!, "Root")!;
			var other = (Border)FrameworkElement.FindNameIn(Row(list, 1).TemplateRoot!, "Root")!;
			Assert.True(FluentResources.TryGet("SubtleFillColorSecondaryBrush", ElementTheme.Light, out var selected));
			Assert.True(FluentResources.TryGet("SubtleFillColorTransparentBrush", ElementTheme.Light, out var normal));
			Assert.Equal(((Microsoft.UI.Xaml.Media.SolidColorBrush)selected).Color, ((Microsoft.UI.Xaml.Media.SolidColorBrush)root.Background).Color);
			Assert.Equal(((Microsoft.UI.Xaml.Media.SolidColorBrush)normal).Color, ((Microsoft.UI.Xaml.Media.SolidColorBrush)other.Background).Color);
			list.SelectedIndex = 1;
			Assert.Equal(((Microsoft.UI.Xaml.Media.SolidColorBrush)normal).Color, ((Microsoft.UI.Xaml.Media.SolidColorBrush)root.Background).Color);
			Assert.Equal(((Microsoft.UI.Xaml.Media.SolidColorBrush)selected).Color, ((Microsoft.UI.Xaml.Media.SolidColorBrush)other.Background).Color);

			// A Background of the item's own shows while it is not selected (the selected state draws the selection).
			var own = new ListViewItem { Content = "own", Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Red) };
			var ownRoot = (Border)FrameworkElement.FindNameIn(own.TemplateRoot!, "Root")!;
			Assert.Equal(Microsoft.UI.Colors.Red, ((Microsoft.UI.Xaml.Media.SolidColorBrush)ownRoot.Background).Color);
		});
	}

	[Fact]
	public void Header_and_Footer_are_shown_around_the_items()
	{
		Run(() =>
		{
			var list = Make("a");
			list.Header = new TextBlock { Text = "head" };
			list.Footer = "foot";
			var presenter = list.Presenter;
			Assert.Equal(3, presenter.LogicalChildren.Count());
			list.Header = null!;
			Assert.Equal(2, presenter.LogicalChildren.Count());
		});
	}

	[Fact]
	public void A_ListView_scrolls_its_items_and_ScrollIntoView_reveals_one()
	{
		Run(() =>
		{
			var list = new ListView { ItemsSource = Enumerable.Range(0, 60).Select(i => "item " + i).ToList() };
			using var harness = new LayoutHarness(list, 200, 200);
			var scroll = (System.Windows.Controls.ScrollViewer)list.Peer;
			Assert.True(LayoutHarness.Pump(() => scroll.ScrollableHeight > 0));
			Assert.Equal(0, scroll.VerticalOffset);
			list.ScrollIntoView("item 55");
			Assert.True(LayoutHarness.Pump(() => scroll.VerticalOffset > 0));
		});
	}

	[Fact]
	public void A_GridView_wraps_its_tiles_into_rows()
	{
		Run(() =>
		{
			var grid = new GridView { ItemsSource = Enumerable.Range(0, 8).Select(i => "t" + i).ToList() };
			var panel = Assert.IsType<ItemsWrapGrid>(grid.ItemsPanelRoot);
			Assert.Equal(Orientation.Horizontal, panel.Orientation);
			panel.ItemWidth = 80;
			panel.ItemHeight = 50;
			using var harness = new LayoutHarness(grid, 270, 300);
			List<Windows.Foundation.Rect> tiles = null!;
			Assert.True(LayoutHarness.Pump(() =>
			{
				tiles = panel.Children.Select(c => harness.Allocation(c)).ToList();
				return tiles[3].Y > tiles[0].Y;
			}), "The fourth tile wraps to the next row: " + string.Join(" ", tiles.Select(t => $"({t.X},{t.Y},{t.Width}x{t.Height})")) + " panel " + panel.Peer.ActualWidth + " " + ((System.Windows.Controls.WrapPanel)panel.Peer).Orientation);
			Assert.True(tiles[0].Y == tiles[2].Y);
			Assert.True(tiles[2].X > tiles[0].X);
			Assert.True(tiles[3].Y > tiles[0].Y, "The fourth tile wraps to the next row.");
			Assert.True(tiles[3].X <= tiles[0].X + 1);
		});
	}

	[Fact]
	public void ContentControl_ContentTemplate_realises_a_tree_with_the_content_as_DataContext()
	{
		Run(() =>
		{
			var template = new DataTemplate
			{
				TreeFactory = _ =>
				{
					var text = new TextBlock();
					text.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding { Path = new PropertyPath("Name") });
					return text;
				},
			};
			var control = new ContentControl { ContentTemplate = template, Content = new Person { Name = "Zed" } };
			Assert.Equal("Zed", ((TextBlock)control.ContentTemplateRoot).Text);
			control.Content = new Person { Name = "Yan" };
			Assert.Equal("Yan", ((TextBlock)control.ContentTemplateRoot).Text);
			control.ContentTemplate = null!;
			Assert.Null(control.ContentTemplateRoot);
		});
	}
}
