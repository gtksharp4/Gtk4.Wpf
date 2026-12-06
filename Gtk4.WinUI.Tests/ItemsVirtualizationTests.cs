using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>Virtualizing panels realize only the containers in view and reuse them; the generator maps items to containers.</summary>
public class ItemsVirtualizationTests : GtkTestBase
{
	static ItemsPanelTemplate Template(Func<Panel> make) => new ItemsPanelTemplate { TreeFactory = _ => make() };

	static List<string> Strings(int count) => Enumerable.Range(0, count).Select(i => "item " + i).ToList();

	static ListView VirtualList(int count, VirtualizationMode? mode = null)
	{
		var list = new ListView { ItemsPanel = Template(() => new VirtualizingStackPanel()) };
		if (mode.HasValue)
			VirtualizingStackPanel.SetVirtualizationMode(list, mode.Value);
		list.ItemsSource = Strings(count);
		return list;
	}

	static List<int> Realized(ItemsControl control) =>
		Enumerable.Range(0, control.Items.Count).Where(i => control.ContainerFromIndex(i) != null).ToList();

	static WpfC.ScrollViewer Scroller(ListViewBase list) => (WpfC.ScrollViewer)list.Peer;

	static string TextOf(ItemsControl control, int index) =>
		(string)((ListViewItem)control.ContainerFromIndex(index)).Content;

	[Fact]
	public void A_ListView_with_a_VirtualizingStackPanel_realizes_only_the_containers_in_view()
	{
		Run(() =>
		{
			var list = VirtualList(1000);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count is > 3 and < 40
				&& Scroller(list).ExtentHeight > 10000), "Realized: " + string.Join(",", Realized(list)));
			var realized = Realized(list);
			Assert.Equal(0, realized[0]);
			Assert.Equal(realized.Count, list.ItemsPanelRoot.Children.Count);
			Assert.Null(list.ContainerFromIndex(500));
			Assert.Equal("item 0", TextOf(list, 0));
			Assert.True(VirtualizingStackPanel.GetIsVirtualizing(list));
			// The scroll extent counts every item, not just the realized ones.
			Assert.True(Scroller(list).ExtentHeight > 1000 * 20);
		});
	}

	[Fact]
	public void Scrolling_realizes_the_items_that_come_into_view_and_releases_the_others()
	{
		Run(() =>
		{
			var list = VirtualList(1000);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count > 3 && Scroller(list).ExtentHeight > 10000));
			var scroll = Scroller(list);
			scroll.ScrollToVerticalOffset(scroll.ExtentHeight / 2);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromIndex(0) == null && Realized(list).Count is > 3 and < 40),
				"Realized: " + string.Join(",", Realized(list)));
			var realized = Realized(list);
			Assert.True(realized[0] > 100, "The realized range follows the offset: " + realized[0]);
			Assert.Equal(realized.Count, list.ItemsPanelRoot.Children.Count);
			foreach (int index in realized)
				Assert.Equal("item " + index, TextOf(list, index));
			// Back to the top: the first containers are realized again.
			scroll.ScrollToVerticalOffset(0);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromIndex(0) != null && list.ContainerFromIndex(realized[0]) == null));
		});
	}

	[Fact]
	public void Recycling_reuses_the_containers_that_left_the_view_for_the_ones_that_enter()
	{
		Run(() =>
		{
			var list = VirtualList(1000, VirtualizationMode.Recycling);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count > 3 && Scroller(list).ExtentHeight > 10000));
			var before = Realized(list).Select(list.ContainerFromIndex).ToHashSet();
			var scroll = Scroller(list);
			scroll.ScrollToVerticalOffset(scroll.ExtentHeight / 2);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromIndex(0) == null && Realized(list).Count > 3));
			var after = Realized(list).Select(list.ContainerFromIndex).ToHashSet();
			Assert.NotEmpty(before.Intersect(after));
		});
	}

	[Fact]
	public void Standard_virtualization_creates_new_containers_instead_of_reusing_them()
	{
		Run(() =>
		{
			var list = VirtualList(1000, VirtualizationMode.Standard);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count > 3 && Scroller(list).ExtentHeight > 10000));
			var before = Realized(list).Select(list.ContainerFromIndex).ToHashSet();
			var scroll = Scroller(list);
			scroll.ScrollToVerticalOffset(scroll.ExtentHeight / 2);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromIndex(0) == null && Realized(list).Count > 3));
			var after = Realized(list).Select(list.ContainerFromIndex).ToHashSet();
			Assert.Empty(before.Intersect(after));
		});
	}

	[Fact]
	public void The_selection_is_shown_again_when_a_selected_item_is_realized_again()
	{
		Run(() =>
		{
			var list = VirtualList(1000);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count > 3 && Scroller(list).ExtentHeight > 10000));
			list.SelectedIndex = 2;
			Assert.True(((ListViewItem)list.ContainerFromIndex(2)).IsSelected);
			var scroll = Scroller(list);
			scroll.ScrollToVerticalOffset(scroll.ExtentHeight / 2);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromIndex(2) == null && Realized(list).Count > 3));
			Assert.Equal(2, list.SelectedIndex);
			Assert.All(Realized(list).Select(i => (ListViewItem)list.ContainerFromIndex(i)), c => Assert.False(c.IsSelected));
			scroll.ScrollToVerticalOffset(0);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromIndex(2) != null));
			Assert.True(((ListViewItem)list.ContainerFromIndex(2)).IsSelected);
			Assert.False(((ListViewItem)list.ContainerFromIndex(3)).IsSelected);
		});
	}

	[Fact]
	public void A_recycled_container_does_not_select_the_item_it_is_reused_for()
	{
		Run(() =>
		{
			var list = VirtualList(1000);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count > 3 && Scroller(list).ExtentHeight > 10000));
			int last = Realized(list).Last();
			list.SelectedIndex = last;
			int changes = 0;
			list.SelectionChanged += (s, e) => changes++;
			var scroll = Scroller(list);
			scroll.ScrollToVerticalOffset(scroll.ExtentHeight / 2);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromIndex(last) == null && Realized(list).Count > 3));
			Assert.True(LayoutHarness.Pump(() => Realized(list).All(i => i > last + 50)));
			Assert.Equal(last, list.SelectedIndex);
			Assert.Equal(0, changes);
			Assert.All(Realized(list).Select(i => (ListViewItem)list.ContainerFromIndex(i)), c => Assert.False(c.IsSelected));
		});
	}

	[Fact]
	public void ListViewPersistenceHelper_saves_and_restores_a_position_in_a_virtualized_list()
	{
		Run(() =>
		{
			var list = VirtualList(1000);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count > 3 && Scroller(list).ExtentHeight > 10000));
			var scroll = Scroller(list);
			scroll.ScrollToVerticalOffset(scroll.ExtentHeight / 2);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromIndex(0) == null && Realized(list).Count > 3));
			string position = null!;
			Assert.True(LayoutHarness.Pump(() =>
				(position = ListViewPersistenceHelper.GetRelativeScrollPosition(list, item => (string)item)) != null));
			string key = position.Substring(position.LastIndexOf(';') + 1);
			scroll.ScrollToVerticalOffset(0);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromItem(key) == null && list.ContainerFromIndex(0) != null));
			var action = ListViewPersistenceHelper.SetRelativeScrollPositionAsync(
				list, position, k => Task.FromResult<object>(k).AsAsyncOperation());
			var task = action.AsTask();
			Assert.True(LayoutHarness.Pump(() => task.IsCompleted));
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromItem(key) != null));
			Assert.True(scroll.VerticalOffset > 1000, $"offset {scroll.VerticalOffset} extent {scroll.ExtentHeight} key {key} pos {position}");
		});
	}

	[Fact]
	public void ItemsUpdatingScrollMode_defaults_to_KeepItemsInView()
	{
		Assert.Equal(ItemsUpdatingScrollMode.KeepItemsInView, new ItemsStackPanel().ItemsUpdatingScrollMode);
	}

	[Fact]
	public void ScrollIntoView_realizes_and_reveals_an_item_that_is_not_realized()
	{
		Run(() =>
		{
			var list = VirtualList(1000);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count > 3 && Scroller(list).ExtentHeight > 10000));
			list.ScrollIntoView("item 700");
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromItem("item 700") != null), "Not realized: item 700");
			Assert.Equal("item 700", TextOf(list, 700));
			Assert.True(Scroller(list).VerticalOffset > 1000);
		});
	}

	[Fact]
	public void CleanUpVirtualizedItemEvent_reports_the_container_and_can_keep_it()
	{
		Run(() =>
		{
			var list = VirtualList(1000);
			var cleaned = new List<object>();
			var panel = (VirtualizingStackPanel)list.ItemsPanelRoot;
			panel.CleanUpVirtualizedItemEvent += (s, e) =>
			{
				Assert.Same(panel, s);
				Assert.IsType<ListViewItem>(e.UIElement);
				cleaned.Add(e.Value);
				if ((string)e.Value == "item 1")
					e.Cancel = true;
			};
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count > 3 && Scroller(list).ExtentHeight > 10000));
			var scroll = Scroller(list);
			scroll.ScrollToVerticalOffset(scroll.ExtentHeight / 2);
			Assert.True(LayoutHarness.Pump(() => cleaned.Contains("item 0")));
			Assert.NotNull(list.ContainerFromIndex(1));
			Assert.Equal("item 1", TextOf(list, 1));
		});
	}

	[Fact]
	public void A_WrapGrid_in_a_GridView_realizes_the_cells_in_view()
	{
		Run(() =>
		{
			var grid = new GridView
			{
				ItemsPanel = Template(() => new WrapGrid { Orientation = Orientation.Horizontal, ItemWidth = 80, ItemHeight = 60 }),
				ItemsSource = Strings(2000),
			};
			using var harness = new LayoutHarness(grid, 340, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(grid).Count is > 8 and < 120 && Scroller(grid).ExtentHeight > 10000),
				"Realized: " + Realized(grid).Count);
			var panel = (WrapGrid)grid.ItemsPanelRoot;
			var cells = Realized(grid).Select(i => harness.Allocation((UIElement)grid.ContainerFromIndex(i))).ToList();
			// 340 px hold 4 cells of 80: the fifth item starts the second row.
			Assert.True(cells[4].Y > cells[0].Y);
			Assert.True(Math.Abs(cells[4].X - cells[0].X) < 2);
			Assert.True(cells[1].X > cells[0].X);
			var scroll = Scroller(grid);
			scroll.ScrollToVerticalOffset(scroll.ExtentHeight / 2);
			Assert.True(LayoutHarness.Pump(() => grid.ContainerFromIndex(0) == null && Realized(grid).Count is > 8 and < 120));
			Assert.True(Realized(grid)[0] > 100);
			Assert.Equal(Realized(grid).Count, panel.Children.Count);
		});
	}

	[Fact]
	public void A_virtualizing_panel_in_an_ItemsControl_without_a_scroll_viewer_realizes_every_container()
	{
		Run(() =>
		{
			var control = new ItemsControl { ItemsPanel = Template(() => new VirtualizingStackPanel()) };
			control.ItemsSource = Strings(30);
			Assert.Equal(30, Realized(control).Count);
			Assert.Equal(30, control.ItemsPanelRoot.Children.Count);
			Assert.True(VirtualizingStackPanel.GetIsVirtualizing(control));
			control.ItemsPanel = Template(() => new StackPanel());
			Assert.False(VirtualizingStackPanel.GetIsVirtualizing(control));
			Assert.Equal(30, Realized(control).Count);
		});
	}

	[Fact]
	public void The_generator_maps_items_to_the_realized_containers_and_positions()
	{
		Run(() =>
		{
			var list = VirtualList(1000);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => Realized(list).Count > 3 && Scroller(list).ExtentHeight > 10000));
			var generator = list.ItemContainerGenerator;
			int last = Realized(list).Last();
			var container = list.ContainerFromIndex(2);
			Assert.Same(container, generator.ContainerFromIndex(2));
			Assert.Same(container, generator.ContainerFromItem("item 2"));
			Assert.Equal(2, generator.IndexFromContainer(container));
			Assert.Equal("item 2", generator.ItemFromContainer(container));
			Assert.Equal(-1, generator.IndexFromContainer(null!));
			Assert.Same(generator, generator.GetItemContainerGeneratorForPanel(list.ItemsPanelRoot));
			Assert.Null(generator.GetItemContainerGeneratorForPanel(new StackPanel()));
			Assert.Equal(new GeneratorPosition(2, 0), generator.GeneratorPositionFromIndex(2));
			Assert.Equal(new GeneratorPosition(last, 3), generator.GeneratorPositionFromIndex(last + 3));
			Assert.Equal(last + 3, generator.IndexFromGeneratorPosition(new GeneratorPosition(last, 3)));
			Assert.Equal(4, generator.IndexFromGeneratorPosition(new GeneratorPosition(-1, 5)));
		});
	}

	[Fact]
	public void The_generator_realizes_prepares_and_releases_containers_on_request()
	{
		Run(() =>
		{
			var list = VirtualList(100);
			var panel = list.ItemsPanelRoot;
			var generator = list.ItemContainerGenerator;
			int count = panel.Children.Count;
			Assert.True(count > 5);
			generator.Remove(new GeneratorPosition(0, 0), 2);
			Assert.Null(list.ContainerFromIndex(0));
			Assert.Null(list.ContainerFromIndex(1));
			Assert.NotNull(list.ContainerFromIndex(2));
			Assert.Equal(count - 2, panel.Children.Count);
			Assert.Equal(new GeneratorPosition(-1, 1), generator.GeneratorPositionFromIndex(0));
			generator.StartAt(generator.GeneratorPositionFromIndex(0), GeneratorDirection.Forward, true);
			var first = generator.GenerateNext(out bool firstIsNew);
			var second = generator.GenerateNext(out bool secondIsNew);
			var third = generator.GenerateNext(out bool thirdIsNew);
			generator.Stop();
			Assert.True(firstIsNew && secondIsNew);
			Assert.False(thirdIsNew);
			Assert.Same(list.ContainerFromIndex(2), third);
			generator.PrepareItemContainer(second);
			Assert.Equal(count - 1, panel.Children.Count);
			generator.PrepareItemContainer(first);
			Assert.Equal("item 0", ((ListViewItem)first).Content);
			Assert.Equal("item 1", ((ListViewItem)second).Content);
			Assert.Equal(count, panel.Children.Count);
			Assert.Equal(new[] { first, second }, panel.Children.Take(2));
			Assert.Throws<InvalidOperationException>(() => generator.GenerateNext(out _));
			generator.Recycle(new GeneratorPosition(0, 0), 1);
			Assert.Null(list.ContainerFromIndex(0));
			generator.RemoveAll();
			Assert.Empty(Realized(list));
			Assert.Empty(panel.Children);
		});
	}

	[Fact]
	public void The_generator_reports_changes_of_the_items()
	{
		Run(() =>
		{
			var list = VirtualList(50);
			var seen = new List<ItemsChangedEventArgs>();
			list.ItemContainerGenerator.ItemsChanged += (s, e) => seen.Add(e);
			var source = new System.Collections.ObjectModel.ObservableCollection<string>(Strings(10));
			list.ItemsSource = source;
			Assert.Equal((int)System.Collections.Specialized.NotifyCollectionChangedAction.Reset, seen.Last().Action);
			Assert.Equal(10, seen.Last().ItemCount);
			seen.Clear();
			source.Insert(2, "new");
			Assert.Single(seen);
			Assert.Equal((int)System.Collections.Specialized.NotifyCollectionChangedAction.Add, seen[0].Action);
			Assert.Equal(1, seen[0].ItemCount);
			Assert.Equal("new", list.ItemFromContainer(list.ContainerFromIndex(2)));
			Assert.Equal("item 2", list.ItemFromContainer(list.ContainerFromIndex(3)));
			seen.Clear();
			source.RemoveAt(2);
			Assert.Equal((int)System.Collections.Specialized.NotifyCollectionChangedAction.Remove, seen.Single().Action);
			Assert.Equal(10, list.ItemsPanelRoot.Children.Count);
		});
	}

	[Fact]
	public void ItemsUpdatingScrollMode_KeepLastItemInView_follows_the_end_of_the_list()
	{
		Run(() =>
		{
			var source = new System.Collections.ObjectModel.ObservableCollection<string>(Strings(60));
			var list = new ListView
			{
				ItemsPanel = Template(() => new ItemsStackPanel { ItemsUpdatingScrollMode = ItemsUpdatingScrollMode.KeepLastItemInView }),
				ItemsSource = source,
			};
			using var harness = new LayoutHarness(list, 300, 300);
			var scroll = Scroller(list);
			Assert.True(LayoutHarness.Pump(() => scroll.ScrollableHeight > 0));
			scroll.ScrollToBottom();
			Assert.True(LayoutHarness.Pump(() => scroll.ScrollableHeight - scroll.VerticalOffset < 1));
			double extent = scroll.ExtentHeight;
			source.Add("last one");
			Assert.True(LayoutHarness.Pump(() => scroll.ExtentHeight > extent && scroll.ScrollableHeight - scroll.VerticalOffset < 1),
				$"extent {scroll.ExtentHeight} offset {scroll.VerticalOffset}");
		});
	}
}
