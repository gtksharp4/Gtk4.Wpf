using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Grouped items: a GroupItem per group with its header container and its items' containers, in order.</summary>
public class ItemsGroupingTests : GtkTestBase
{
	public sealed class Grp : List<string>
	{
		public Grp(string key, params string[] items) : base(items)
		{
			Key = key;
		}

		public string Key { get; }
	}

	static DataTemplate KeyTemplate(string tag = "")
	{
		var template = new DataTemplate();
		template.TreeFactory = _ =>
		{
			var text = new TextBlock { Tag = tag };
			text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Key") });
			return text;
		};
		return template;
	}

	static CollectionViewSource Source(params Grp[] groups) =>
		new CollectionViewSource { Source = groups.ToList(), IsSourceGrouped = true };

	static Grp[] Letters() => new[] { new Grp("A", "apple", "avocado"), new Grp("B", "banana"), new Grp("C", "cherry", "citrus") };

	static string HeaderText(ListViewBaseHeaderItem header) => ((TextBlock)header.ContentTemplateRoot).Text;

	static IReadOnlyList<GroupItem> Groups(ItemsControl control) => control.ItemsPanelRoot.Children.Cast<GroupItem>().ToList();

	[Fact]
	public void A_grouped_ListView_shows_a_GroupItem_with_a_header_and_the_containers_of_each_group()
	{
		Run(() =>
		{
			var list = new ListView { ItemsSource = Source(Letters()) };
			list.GroupStyle.Add(new GroupStyle { HeaderTemplate = KeyTemplate() });
			Assert.True(list.IsGrouping);
			var groups = Groups(list);
			Assert.Equal(3, groups.Count);
			Assert.Equal(new[] { "A", "B", "C" }, groups.Select(g => HeaderText(g.Header!)));
			Assert.All(groups, g => Assert.IsType<ListViewHeaderItem>(g.Header));
			Assert.Equal(new[] { 2, 1, 2 }, groups.Select(g => g.ItemsHost!.Children.Count));
			Assert.IsType<ItemsStackPanel>(groups[0].ItemsHost);
			// The containers keep the order of the flattened items.
			Assert.Equal(new[] { "apple", "avocado", "banana", "cherry", "citrus" },
				Enumerable.Range(0, 5).Select(i => (string)((ListViewItem)list.ContainerFromIndex(i)).Content));
			Assert.Same(groups[1].ItemsHost!.Children[0], list.ContainerFromIndex(2));
			// The header comes before the items inside the group.
			var host = (StackPanel)Assert.Single(groups[0].LogicalChildren);
			Assert.Same(groups[0].Header, host.Children[0]);
			Assert.Same(groups[0].ItemsHost, host.Children[1]);
		});
	}

	[Fact]
	public void GroupHeaderContainerFromItemContainer_finds_the_header_of_the_items_group()
	{
		Run(() =>
		{
			var list = new ListView { ItemsSource = Source(Letters()) };
			list.GroupStyle.Add(new GroupStyle { HeaderTemplate = KeyTemplate() });
			var groups = Groups(list);
			Assert.Same(groups[0].Header, list.GroupHeaderContainerFromItemContainer(list.ContainerFromIndex(1)));
			Assert.Same(groups[2].Header, list.GroupHeaderContainerFromItemContainer(list.ContainerFromIndex(3)));
			Assert.Null(list.GroupHeaderContainerFromItemContainer(new ListViewItem()));
		});
	}

	[Fact]
	public void Without_a_GroupStyle_the_grouped_items_are_shown_flat()
	{
		Run(() =>
		{
			var list = new ListView { ItemsSource = Source(Letters()) };
			Assert.True(list.IsGrouping);
			Assert.Equal(5, list.ItemsPanelRoot.Children.Count);
			Assert.All(list.ItemsPanelRoot.Children, c => Assert.IsType<ListViewItem>(c));
			list.GroupStyle.Add(new GroupStyle { HeaderTemplate = KeyTemplate() });
			Assert.Equal(3, list.ItemsPanelRoot.Children.Count);
			list.GroupStyle.Clear();
			Assert.Equal(5, list.ItemsPanelRoot.Children.Count);
			Assert.False(new ListView { ItemsSource = new[] { "a" } }.IsGrouping);
		});
	}

	[Fact]
	public void HidesIfEmpty_leaves_out_a_group_without_items()
	{
		Run(() =>
		{
			var groups = new[] { new Grp("A", "apple"), new Grp("B"), new Grp("C", "cherry") };
			var list = new ListView { ItemsSource = Source(groups) };
			var style = new GroupStyle { HeaderTemplate = KeyTemplate() };
			list.GroupStyle.Add(style);
			Assert.Equal(new[] { "A", "B", "C" }, Groups(list).Select(g => HeaderText(g.Header!)));
			style.HidesIfEmpty = true;
			Assert.Equal(new[] { "A", "C" }, Groups(list).Select(g => HeaderText(g.Header!)));
			Assert.Equal(2, list.Items.Count);
		});
	}

	[Fact]
	public void The_GroupStyle_chooses_the_header_container_style_the_group_panel_and_the_group_container_style()
	{
		Run(() =>
		{
			var headerStyle = new Style(typeof(ListViewHeaderItem));
			headerStyle.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(7)));
			var containerStyle = new Style(typeof(GroupItem));
			containerStyle.Setters.Add(new Setter(FrameworkElement.MarginProperty, new Thickness(3)));
			var panel = new ItemsPanelTemplate { TreeFactory = _ => new StackPanel { Orientation = Orientation.Horizontal } };
			var list = new ListView { ItemsSource = Source(Letters()) };
			list.GroupStyle.Add(new GroupStyle
			{
				HeaderTemplate = KeyTemplate(), HeaderContainerStyle = headerStyle, ContainerStyle = containerStyle, Panel = panel,
			});
			var group = Groups(list)[0];
			Assert.Equal(7, group.Header!.Margin.Left);
			Assert.Equal(3, group.Margin.Left);
			Assert.Equal(Orientation.Horizontal, ((StackPanel)group.ItemsHost!).Orientation);
		});
	}

	[Fact]
	public void A_GroupStyleSelector_chooses_the_style_per_group()
	{
		Run(() =>
		{
			var list = new ListView { ItemsSource = Source(Letters()) };
			var a = new GroupStyle { HeaderTemplate = KeyTemplate("a") };
			var b = new GroupStyle { HeaderTemplate = KeyTemplate("b") };
			list.GroupStyleSelector = new KeySelector(a, b);
			var groups = Groups(list);
			Assert.Equal(new[] { "a", "b", "a" }, groups.Select(g => (string)((TextBlock)g.Header!.ContentTemplateRoot).Tag));
		});
	}

	sealed class KeySelector : GroupStyleSelector
	{
		readonly GroupStyle _a;
		readonly GroupStyle _b;

		public KeySelector(GroupStyle a, GroupStyle b)
		{
			_a = a;
			_b = b;
		}

		protected override GroupStyle SelectGroupStyleCore(object group, uint level) => ((Grp)group).Key == "B" ? _b : _a;
	}

	[Fact]
	public void A_grouped_GridView_uses_GridViewHeaderItems_and_a_wrapping_panel_per_group()
	{
		Run(() =>
		{
			var grid = new GridView { ItemsSource = Source(Letters()) };
			grid.GroupStyle.Add(new GroupStyle { HeaderTemplate = KeyTemplate() });
			var groups = Groups(grid);
			Assert.All(groups, g => Assert.IsType<GridViewHeaderItem>(g.Header));
			Assert.All(groups, g => Assert.IsType<ItemsWrapGrid>(g.ItemsHost));
			Assert.Equal(5, Enumerable.Range(0, 5).Count(i => grid.ContainerFromIndex(i) is GridViewItem));
		});
	}

	[Fact]
	public void Selecting_in_a_grouped_list_selects_the_flattened_item()
	{
		Run(() =>
		{
			var list = new ListView { ItemsSource = Source(Letters()) };
			list.GroupStyle.Add(new GroupStyle { HeaderTemplate = KeyTemplate() });
			list.SelectedItem = "cherry";
			Assert.Equal(3, list.SelectedIndex);
			Assert.True(((ListViewItem)list.ContainerFromIndex(3)).IsSelected);
		});
	}

	[Fact]
	public void The_groups_follow_a_new_source_and_changes_of_the_source()
	{
		Run(() =>
		{
			var source = new ObservableCollection<Grp>(Letters());
			var list = new ListView { ItemsSource = new CollectionViewSource { Source = source, IsSourceGrouped = true } };
			list.GroupStyle.Add(new GroupStyle { HeaderTemplate = KeyTemplate() });
			Assert.Equal(3, Groups(list).Count);
			source.Add(new Grp("D", "date"));
			Assert.Equal(new[] { "A", "B", "C", "D" }, Groups(list).Select(g => HeaderText(g.Header!)));
			Assert.Equal("date", ((ListViewItem)list.ContainerFromIndex(5)).Content);
			source.RemoveAt(0);
			Assert.Equal(new[] { "B", "C", "D" }, Groups(list).Select(g => HeaderText(g.Header!)));
			list.ItemsSource = new[] { "plain" };
			Assert.False(list.IsGrouping);
			Assert.IsType<ListViewItem>(Assert.Single(list.ItemsPanelRoot.Children));
		});
	}

	[Fact]
	public void ChoosingGroupHeaderContainer_supplies_the_header_container_of_a_group()
	{
		Run(() =>
		{
			var list = new ListView();
			var custom = new ListViewHeaderItem { Tag = "mine" };
			var seen = new List<(object Group, int Index)>();
			list.ChoosingGroupHeaderContainer += (s, e) =>
			{
				Assert.Same(list, s);
				seen.Add((e.Group, e.GroupIndex));
				if (e.GroupIndex == 1)
					e.GroupHeaderContainer = custom;
			};
			list.GroupStyle.Add(new GroupStyle { HeaderTemplate = KeyTemplate() });
			list.ItemsSource = Source(Letters());
			Assert.Equal(new[] { 0, 1, 2 }, seen.Select(x => x.Index));
			Assert.Equal("A", ((Grp)seen[0].Group).Key);
			var groups = Groups(list);
			Assert.Same(custom, groups[1].Header);
			Assert.Equal("B", HeaderText(custom));
			Assert.NotSame(custom, groups[0].Header);
		});
	}

	[Fact]
	public void ChoosingItemContainer_supplies_the_container_of_an_item()
	{
		Run(() =>
		{
			var list = new ListView();
			var custom = new ListViewItem { Tag = "mine" };
			var seen = new List<(object Item, int Index)>();
			list.ChoosingItemContainer += (s, e) =>
			{
				seen.Add((e.Item, e.ItemIndex));
				if ((string)e.Item == "b")
					e.ItemContainer = custom;
			};
			list.ItemsSource = new[] { "a", "b", "c" };
			Assert.Equal(new[] { ("a", 0), ("b", 1), ("c", 2) }, seen.Select(x => ((string)x.Item, x.Index)));
			Assert.Same(custom, list.ContainerFromIndex(1));
			Assert.Equal("b", custom.Content);
			Assert.NotSame(custom, list.ContainerFromIndex(0));
		});
	}

	[Fact]
	public void A_prepared_container_from_ChoosingItemContainer_is_not_prepared_again()
	{
		Run(() =>
		{
			var list = new ListView();
			var custom = new ListViewItem { Content = "mine" };
			list.ChoosingItemContainer += (s, e) =>
			{
				e.ItemContainer = custom;
				e.IsContainerPrepared = true;
			};
			list.ItemsSource = new[] { "a" };
			Assert.Same(custom, list.ContainerFromIndex(0));
			Assert.Equal("mine", custom.Content);
		});
	}

	[Fact]
	public void Header_and_item_containers_are_laid_out_in_order_in_a_real_window()
	{
		Run(() =>
		{
			var list = new ListView { ItemsSource = Source(Letters()) };
			list.GroupStyle.Add(new GroupStyle { HeaderTemplate = KeyTemplate() });
			using var harness = new LayoutHarness(list, 300, 500);
			var groups = Groups(list);
			Assert.True(LayoutHarness.Pump(() => harness.Allocation(groups[2].ItemsHost!).Height > 0));
			double header0 = harness.Allocation(groups[0].Header!).Y;
			double first = harness.Allocation((UIElement)list.ContainerFromIndex(0)).Y;
			double second = harness.Allocation((UIElement)list.ContainerFromIndex(1)).Y;
			double header1 = harness.Allocation(groups[1].Header!).Y;
			double third = harness.Allocation((UIElement)list.ContainerFromIndex(2)).Y;
			double header2 = harness.Allocation(groups[2].Header!).Y;
			Assert.True(header0 < first && first < second && second < header1 && header1 < third && third < header2,
				$"{header0} {first} {second} {header1} {third} {header2}");
		});
	}
}
