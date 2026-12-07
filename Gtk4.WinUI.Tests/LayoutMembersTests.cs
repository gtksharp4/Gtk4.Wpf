using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Members of the panels, ItemsControl, ItemsPresenter, Border and DatePickerFlyoutItem.</summary>
public class LayoutMembersTests : GtkTestBase
{
	static StackPanel Stack(Orientation orientation, int count, double size, bool regular = false)
	{
		var panel = new StackPanel { Orientation = orientation, AreScrollSnapPointsRegular = regular };
		for (int i = 0; i < count; i++)
			panel.Children.Add(orientation == Orientation.Vertical
				? new Border { Height = size, Width = 50 } : new Border { Width = size, Height = 50 });
		return panel;
	}

	[Fact]
	public void IsItemsHost_is_true_for_the_items_panel_only()
	{
		Run(() =>
		{
			var list = new ListView();
			Assert.True(list.ItemsPanelRoot.IsItemsHost);
			Assert.Equal(true, list.ItemsPanelRoot.GetValue(Panel.IsItemsHostProperty));
			Assert.False(new StackPanel().IsItemsHost);
			var old = list.ItemsPanelRoot;
			list.ItemsPanel = new ItemsPanelTemplate { TreeFactory = _ => new StackPanel() };
			Assert.True(list.ItemsPanelRoot.IsItemsHost);
			Assert.False(old.IsItemsHost);
		});
	}

	[Fact]
	public void The_transition_collections_are_dependency_properties()
	{
		Run(() =>
		{
			var list = new TransitionCollection { new EntranceThemeTransition() };
			var panel = new StackPanel { ChildrenTransitions = list };
			Assert.Same(list, panel.GetValue(Panel.ChildrenTransitionsProperty));
			var items = new ListView { ItemContainerTransitions = list };
			Assert.Same(list, items.GetValue(ItemsControl.ItemContainerTransitionsProperty));
			var border = new Border { ChildTransitions = list };
			Assert.Same(list, border.GetValue(Border.ChildTransitionsProperty));
			var presenter = new ItemsPresenter { HeaderTransitions = list, FooterTransitions = list };
			Assert.Same(list, presenter.GetValue(ItemsPresenter.HeaderTransitionsProperty));
			Assert.Same(list, presenter.GetValue(ItemsPresenter.FooterTransitionsProperty));
		});
	}

	[Fact]
	public void ItemContainerStyleSelector_styles_each_container_until_ItemContainerStyle_is_set()
	{
		Run(() =>
		{
			var low = new Style(typeof(ListViewItem));
			low.Setters.Add(new Setter(UIElement.OpacityProperty, 0.25));
			var high = new Style(typeof(ListViewItem));
			high.Setters.Add(new Setter(UIElement.OpacityProperty, 0.75));
			var list = new ListView { ItemsSource = new List<int> { 1, 2, 3, 4 } };
			list.ItemContainerStyleSelector = new OddEven(low, high);
			Assert.Equal(new[] { 0.25, 0.75, 0.25, 0.75 },
				Enumerable.Range(0, 4).Select(i => ((ListViewItem)list.ContainerFromIndex(i)).Opacity));
			var fixedStyle = new Style(typeof(ListViewItem));
			fixedStyle.Setters.Add(new Setter(UIElement.OpacityProperty, 0.5));
			list.ItemContainerStyle = fixedStyle;
			Assert.All(Enumerable.Range(0, 4), i => Assert.Equal(0.5, ((ListViewItem)list.ContainerFromIndex(i)).Opacity));
			list.ItemContainerStyle = null!;
			Assert.Equal(0.25, ((ListViewItem)list.ContainerFromIndex(0)).Opacity);
			list.ItemContainerStyleSelector = null!;
			Assert.Equal(1.0, ((ListViewItem)list.ContainerFromIndex(0)).Opacity);
			// Items added later are styled too.
			list.ItemContainerStyleSelector = new OddEven(low, high);
			((List<int>)list.ItemsSource!).Add(5);
			list.ItemsSource = new List<int> { 7, 8, 9 };
			Assert.Equal(0.25, ((ListViewItem)list.ContainerFromIndex(0)).Opacity);
		});
	}

	sealed class OddEven : StyleSelector
	{
		readonly Style _odd, _even;

		public OddEven(Style odd, Style even)
		{
			_odd = odd;
			_even = even;
		}

		protected override Style SelectStyleCore(object item, DependencyObject container) =>
			(int)item % 2 == 1 ? _odd : _even;
	}

	[Fact]
	public void IsGroupingProperty_follows_a_grouped_source()
	{
		Run(() =>
		{
			var list = new ListView();
			Assert.Equal(false, list.GetValue(ItemsControl.IsGroupingProperty));
			var source = new CollectionViewSource
			{
				Source = new List<ItemsGroupingTests.Grp> { new ItemsGroupingTests.Grp("A", "apple") }, IsSourceGrouped = true,
			};
			list.ItemsSource = source;
			Assert.True(list.IsGrouping);
			Assert.Equal(true, list.GetValue(ItemsControl.IsGroupingProperty));
			list.ItemsSource = new List<string> { "x" };
			Assert.Equal(false, list.GetValue(ItemsControl.IsGroupingProperty));
		});
	}

	[Fact]
	public void The_StackPanel_reports_irregular_snap_points_at_the_children_and_a_ScrollViewer_settles_on_them()
	{
		Run(() =>
		{
			var panel = Stack(Orientation.Vertical, 6, 100);
			var viewer = new ScrollViewer { Content = panel, VerticalSnapPointsType = SnapPointsType.Mandatory };
			using var host = new LayoutHarness(viewer, 150, 150);
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight >= 600), "no extent");
			Assert.False(panel.AreVerticalSnapPointsRegular);
			Assert.Equal(new float[] { 0, 100, 200, 300, 400, 500 },
				panel.GetIrregularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near));
			Assert.Equal(new float[] { 50, 150, 250, 350, 450, 550 },
				panel.GetIrregularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Center));
			Assert.Empty(panel.GetIrregularSnapPoints(Orientation.Horizontal, SnapPointsAlignment.Near));
			viewer.ScrollToVerticalOffset(130);
			viewer.SnapNow();
			Assert.Equal(100, viewer.VerticalOffset, 1);
			viewer.ScrollToVerticalOffset(260);
			viewer.SnapNow();
			Assert.Equal(300, viewer.VerticalOffset, 1);
		});
	}

	[Fact]
	public void AreScrollSnapPointsRegular_gives_one_interval_and_raises_the_changed_event()
	{
		Run(() =>
		{
			var panel = Stack(Orientation.Horizontal, 4, 80);
			var viewer = new ScrollViewer
			{
				Content = panel, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
				HorizontalSnapPointsType = SnapPointsType.Mandatory,
			};
			using var host = new LayoutHarness(viewer, 150, 100);
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentWidth >= 320), "no extent");
			int changed = 0;
			panel.HorizontalSnapPointsChanged += (s, e) => changed++;
			Assert.False(panel.AreHorizontalSnapPointsRegular);
			Assert.Equal(0f, panel.GetRegularSnapPoints(Orientation.Horizontal, SnapPointsAlignment.Near, out _));
			panel.AreScrollSnapPointsRegular = true;
			Assert.Equal(1, changed);
			Assert.True(panel.AreHorizontalSnapPointsRegular);
			Assert.False(panel.AreVerticalSnapPointsRegular);
			Assert.Equal(80f, panel.GetRegularSnapPoints(Orientation.Horizontal, SnapPointsAlignment.Near, out float offset));
			Assert.Equal(0f, offset);
			Assert.Equal(80f, panel.GetRegularSnapPoints(Orientation.Horizontal, SnapPointsAlignment.Far, out offset));
			Assert.Equal(80f, offset);
			Assert.Equal(0f, panel.GetRegularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near, out _));
			panel.Children.Add(new Border { Width = 80, Height = 50 });
			Assert.Equal(2, changed);
			viewer.ScrollToHorizontalOffset(100);
			viewer.SnapNow();
			Assert.Equal(80, viewer.HorizontalOffset, 1);
		});
	}

	[Fact]
	public void The_StackPanel_tells_where_an_insertion_would_land()
	{
		Run(() =>
		{
			var panel = Stack(Orientation.Vertical, 3, 40);
			using var host = new LayoutHarness(panel, 100, 120);
			Assert.True(LayoutHarness.Pump(() => panel.Children[2].Peer.ActualHeight > 0), "no layout");
			panel.GetInsertionIndexes(new Point(10, 5), out int first, out int second);
			Assert.Equal((-1, 0), (first, second));
			panel.GetInsertionIndexes(new Point(10, 50), out first, out second);
			Assert.Equal((0, 1), (first, second));
			panel.GetInsertionIndexes(new Point(10, 110), out first, out second);
			Assert.Equal((2, -1), (first, second));
		});
	}

	[Fact]
	public void The_ItemsPresenter_passes_on_the_snap_points_of_its_panel_below_the_header()
	{
		Run(() =>
		{
			var panel = Stack(Orientation.Vertical, 3, 50, regular: true);
			var presenter = new ItemsPresenter { Header = new Border { Height = 30, Width = 50 } };
			presenter.SetPanel(panel);
			using var host = new LayoutHarness(presenter, 100, 300);
			Assert.True(LayoutHarness.Pump(() => panel.Children[2].Peer.ActualHeight > 0
				&& presenter.Peer.ActualHeight > 0), "no layout");
			int changed = 0;
			presenter.VerticalSnapPointsChanged += (s, e) => changed++;
			Assert.True(presenter.AreVerticalSnapPointsRegular);
			Assert.False(presenter.AreHorizontalSnapPointsRegular);
			Assert.Equal(50f, presenter.GetRegularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near, out float offset));
			Assert.Equal(30f, offset);
			panel.Children.Add(new Border { Height = 50, Width = 50 });
			Assert.Equal(1, changed);
			panel.AreScrollSnapPointsRegular = false;
			Assert.Equal(new float[] { 30, 80, 130, 180 },
				presenter.GetIrregularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near));
			var other = new ItemsPresenter();
			other.SetPanel(new Grid());
			Assert.False(other.AreVerticalSnapPointsRegular);
			Assert.Empty(other.GetIrregularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near));
		});
	}

	static ListView TallList(int count, double itemHeight)
	{
		var list = new ListView { ItemsSource = Enumerable.Range(0, count).ToList() };
		list.ItemTemplate = new DataTemplate { TreeFactory = _ => new Border { Height = itemHeight, Width = 100 } };
		return list;
	}

	[Fact]
	public void ItemsStackPanel_reports_the_visible_range_and_the_scrolling_direction()
	{
		Run(() =>
		{
			var list = TallList(30, 40);
			using var host = new LayoutHarness(list, 140, 200);
			var panel = (ItemsStackPanel)list.ItemsPanelRoot;
			var scroller = (System.Windows.Controls.ScrollViewer)FindScroller(list);
			Assert.True(LayoutHarness.Pump(() => scroller.ExtentHeight >= 1000 && panel.LastVisibleIndex >= 0), "no layout");
			Assert.Equal(0, panel.FirstVisibleIndex);
			Assert.InRange(panel.LastVisibleIndex, 3, 5);
			Assert.Equal(0, panel.FirstCacheIndex);
			Assert.Equal(29, panel.LastCacheIndex);
			Assert.Equal(PanelScrollingDirection.None, panel.ScrollingDirection);
			scroller.ScrollToVerticalOffset(400);
			Assert.True(LayoutHarness.Pump(() => panel.FirstVisibleIndex >= 9), "the range did not follow the scroll");
			Assert.InRange(panel.FirstVisibleIndex, 9, 10);
			Assert.InRange(panel.LastVisibleIndex, 13, 15);
			Assert.Equal(PanelScrollingDirection.Forward, panel.ScrollingDirection);
			scroller.ScrollToVerticalOffset(200);
			Assert.Equal(PanelScrollingDirection.Backward, panel.ScrollingDirection);
			Assert.Equal(4.0, panel.CacheLength);
			Assert.Equal(-1, new ItemsStackPanel().FirstVisibleIndex);
			Assert.Equal(-1, new ItemsStackPanel().FirstCacheIndex);
		});
	}

	static System.Windows.DependencyObject FindScroller(UIElement element)
	{
		var queue = new Queue<System.Windows.DependencyObject>();
		queue.Enqueue(element.Peer);
		while (queue.Count > 0)
		{
			var node = queue.Dequeue();
			if (node is System.Windows.Controls.ScrollViewer)
				return node;
			foreach (var child in System.Windows.LogicalTreeHelper.GetChildren(node).OfType<System.Windows.DependencyObject>())
				queue.Enqueue(child);
			int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(node);
			for (int i = 0; i < n; i++)
				queue.Enqueue(System.Windows.Media.VisualTreeHelper.GetChild(node, i));
		}
		throw new InvalidOperationException("no scroll viewer");
	}

	[Fact]
	public void ItemsWrapGrid_reports_the_visible_range_across_its_orientation()
	{
		Run(() =>
		{
			var grid = new GridView
			{
				ItemsSource = Enumerable.Range(0, 60).ToList(),
				ItemTemplate = new DataTemplate { TreeFactory = _ => new Border { Height = 50, Width = 50 } },
			};
			using var host = new LayoutHarness(grid, 200, 120);
			var panel = (ItemsWrapGrid)grid.ItemsPanelRoot;
			Assert.True(LayoutHarness.Pump(() => panel.LastVisibleIndex >= 0), "no layout");
			Assert.Equal(0, panel.FirstVisibleIndex);
			Assert.True(panel.LastVisibleIndex < 59, "all items are visible");
			Assert.Equal(0, panel.FirstCacheIndex);
			Assert.Equal(59, panel.LastCacheIndex);
			Assert.Equal(4.0, panel.CacheLength);
			Assert.True(panel.AreStickyGroupHeadersEnabled);
		});
	}

	[Fact]
	public void GroupHeaderPlacement_and_GroupPadding_shape_the_groups()
	{
		Run(() =>
		{
			var list = new ListView { ItemsSource = new CollectionViewSource
			{
				Source = new List<ItemsGroupingTests.Grp>
				{
					new ItemsGroupingTests.Grp("A", "apple", "avocado"), new ItemsGroupingTests.Grp("B", "banana"),
				},
				IsSourceGrouped = true,
			} };
			list.GroupStyle.Add(new GroupStyle());
			var root = (ItemsStackPanel)list.ItemsPanelRoot;
			var hosts = list.ItemsPanelRoot.Children.Cast<GroupItem>()
				.Select(g => (StackPanel)Assert.Single(g.LogicalChildren)).ToList();
			Assert.All(hosts, h => Assert.Equal(Orientation.Vertical, h.Orientation));
			root.GroupHeaderPlacement = GroupHeaderPlacement.Left;
			root.GroupPadding = new Thickness(3, 4, 5, 6);
			Assert.All(hosts, h => Assert.Equal(Orientation.Horizontal, h.Orientation));
			Assert.All(hosts, h => Assert.Equal(new Thickness(3, 4, 5, 6), h.Padding));
			root.GroupHeaderPlacement = GroupHeaderPlacement.Top;
			Assert.All(hosts, h => Assert.Equal(Orientation.Vertical, h.Orientation));
			// A rebuild keeps the settings.
			root.GroupHeaderPlacement = GroupHeaderPlacement.Left;
			list.ItemsSource = new CollectionViewSource
			{
				Source = new List<ItemsGroupingTests.Grp> { new ItemsGroupingTests.Grp("Z", "zebra") }, IsSourceGrouped = true,
			};
			var rebuilt = (StackPanel)Assert.Single(((GroupItem)list.ItemsPanelRoot.Children[0]).LogicalChildren);
			Assert.Equal(Orientation.Horizontal, rebuilt.Orientation);
			Assert.Equal(new Thickness(3, 4, 5, 6), rebuilt.Padding);
		});
	}

	[Fact]
	public void Border_ChildTransitions_animate_a_child_set_on_a_loaded_border()
	{
		Run(() =>
		{
			AnimationClock.Manual = true;
			try
			{
				var border = new Border
				{
					Width = 100, Height = 60, HorizontalAlignment = HorizontalAlignment.Left,
					VerticalAlignment = VerticalAlignment.Top,
					ChildTransitions = new TransitionCollection { new EntranceThemeTransition { FromVerticalOffset = 40 } },
				};
				using var host = new LayoutHarness(border, 100, 60);
				var child = new Border { Width = 20, Height = 20 };
				border.Child = child;
				Assert.True(LayoutHarness.Pump(() => ThemeMotion.IsActive(child)), "the child did not enter");
				Assert.Equal(0.0, child.Opacity, 3);
				AnimationClock.Advance(TimeSpan.FromMilliseconds(2000));
				Assert.Equal(1.0, child.Opacity, 3);
				var plain = new Border { Width = 100, Height = 60 };
				using var h2 = new LayoutHarness(plain, 100, 60);
				var other = new Border { Width = 20, Height = 20 };
				plain.Child = other;
				LayoutHarness.Pump(() => false, 300);
				Assert.False(ThemeMotion.IsActive(other));
			}
			finally
			{
				AnimationClock.Manual = false;
			}
		});
	}

	[Fact]
	public void DatePickerFlyoutItem_describes_its_properties_to_bindings()
	{
		Run(() =>
		{
			var item = new DatePickerFlyoutItem { PrimaryText = "12", SecondaryText = "Mon" };
			var provider = (ICustomPropertyProvider)item;
			Assert.Same(typeof(DatePickerFlyoutItem), provider.Type);
			Assert.Equal("12", provider.GetStringRepresentation());
			var primary = provider.GetCustomProperty("PrimaryText");
			Assert.Equal("PrimaryText", primary.Name);
			Assert.Equal(typeof(string), primary.Type);
			Assert.Equal("12", primary.GetValue(item));
			primary.SetValue(item, "13");
			Assert.Equal("13", item.PrimaryText);
			Assert.Equal("Mon", provider.GetCustomProperty("SecondaryText").GetValue(item));
			Assert.Null(provider.GetCustomProperty("Nope"));
			Assert.Null(provider.GetIndexedProperty("Item", typeof(int)));
			var text = new TextBlock { DataContext = item };
			text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("SecondaryText") });
			Assert.Equal("Mon", text.Text);
		});
	}

	[Fact]
	public void BackgroundSizing_is_a_stored_property_of_the_Grid_and_StackPanel()
	{
		Run(() =>
		{
			var grid = new Grid();
			Assert.Equal(BackgroundSizing.InnerBorderEdge, grid.BackgroundSizing);
			grid.BackgroundSizing = BackgroundSizing.OuterBorderEdge;
			Assert.Equal(BackgroundSizing.OuterBorderEdge, grid.GetValue(Grid.BackgroundSizingProperty));
			var stack = new StackPanel { BackgroundSizing = BackgroundSizing.OuterBorderEdge };
			Assert.Equal(BackgroundSizing.OuterBorderEdge, stack.GetValue(StackPanel.BackgroundSizingProperty));
			Assert.NotNull(new Border { BackgroundTransition = new BrushTransition() }.BackgroundTransition);
		});
	}
}
