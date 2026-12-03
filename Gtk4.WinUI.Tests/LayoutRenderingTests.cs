using System;
using System.Collections.Generic;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>Real-window tests: GTK allocations against what WinUI produces for the same tree.</summary>
public class LayoutRenderingTests : GtkTestBase
{
	static Rectangle Box(double width = double.NaN, double height = double.NaN) =>
		new Rectangle { Width = width, Height = height, HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top };

	static void AssertRect(double x, double y, double width, double height, Rect actual)
	{
		Assert.Equal(x, actual.X);
		Assert.Equal(y, actual.Y);
		Assert.Equal(width, actual.Width);
		Assert.Equal(height, actual.Height);
	}

	[Fact]
	public void StackPanel_Padding_insets_the_children_in_the_real_window()
	{
		Run(() =>
		{
			var stack = new StackPanel { Padding = new Thickness(5, 3, 2, 1) };
			var child = new Rectangle { Height = 20 };
			stack.Children.Add(child);
			using var h = new LayoutHarness(stack, 100, 100);
			AssertRect(5, 3, 93, 20, h.Allocation(child));
		});
	}

	[Fact]
	public void StackPanel_Spacing_separates_visible_children_and_a_collapsed_child_takes_no_spacing()
	{
		Run(() =>
		{
			var stack = new StackPanel { Spacing = 7, Padding = new Thickness(5, 3, 2, 1) };
			var a = new Rectangle { Height = 20 };
			var b = new Rectangle { Height = 20, Visibility = Visibility.Collapsed };
			var c = new Rectangle { Height = 20 };
			stack.Children.Add(a);
			stack.Children.Add(b);
			stack.Children.Add(c);
			using var h = new LayoutHarness(stack, 100, 100);
			AssertRect(5, 3, 93, 20, h.Allocation(a));
			AssertRect(5, 30, 93, 20, h.Allocation(c));

			b.Visibility = Visibility.Visible;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(c).Y == 57), "the spacing did not follow Visibility");
			AssertRect(5, 30, 93, 20, h.Allocation(b));
		});
	}

	[Fact]
	public void A_horizontal_StackPanel_spaces_and_skips_collapsed_children_and_follows_Spacing_changes()
	{
		Run(() =>
		{
			var stack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
			var a = Box(20, 10);
			var hidden = Box(20, 10);
			hidden.Visibility = Visibility.Collapsed;
			var c = Box(20, 10);
			stack.Children.Add(a);
			stack.Children.Add(hidden);
			stack.Children.Add(c);
			using var h = new LayoutHarness(stack, 100, 40);
			AssertRect(0, 0, 20, 10, h.Allocation(a));
			AssertRect(25, 0, 20, 10, h.Allocation(c));

			stack.Spacing = 12;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(c).X == 32), "Spacing was not re-applied");
		});
	}

	[Fact]
	public void StackPanel_desired_size_includes_padding_and_spacing_of_visible_children_only()
	{
		Run(() =>
		{
			var stack = new StackPanel { Spacing = 10, Padding = new Thickness(4, 6, 8, 2) };
			stack.Children.Add(new Rectangle { Width = 20, Height = 30 });
			stack.Children.Add(new Rectangle { Width = 50, Height = 30, Visibility = Visibility.Collapsed });
			stack.Children.Add(new Rectangle { Width = 20, Height = 30 });
			stack.Measure(new Size(500, 500));
			Assert.Equal(20 + 4 + 8, stack.DesiredSize.Width);
			Assert.Equal(30 + 10 + 30 + 6 + 2, stack.DesiredSize.Height);
		});
	}

	[Fact]
	public void Grid_RowSpacing_and_ColumnSpacing_space_the_cells_and_cover_spans()
	{
		Run(() =>
		{
			var grid = new Grid { ColumnSpacing = 10, RowSpacing = 4 };
			for (int i = 0; i < 3; i++)
				grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.RowDefinitions.Add(new RowDefinition());
			grid.RowDefinitions.Add(new RowDefinition());
			var first = new Rectangle();
			var last = new Rectangle();
			Grid.SetColumn(last, 2);
			Grid.SetRow(last, 1);
			var wide = new Rectangle();
			Grid.SetColumnSpan(wide, 2);
			Grid.SetRow(wide, 1);
			grid.Children.Add(first);
			grid.Children.Add(last);
			grid.Children.Add(wide);
			using var h = new LayoutHarness(grid, 100, 50);
			// (100 - 2 * 10) / 3 columns and (50 - 4) / 2 rows, edges rounded to whole pixels.
			AssertRect(0, 0, 27, 23, h.Allocation(first));
			AssertRect(73, 27, 27, 23, h.Allocation(last));
			AssertRect(0, 27, 63, 23, h.Allocation(wide));
			Assert.Equal(27.0, grid.ColumnDefinitions[0].ActualWidth);
			Assert.Equal(23.0, grid.RowDefinitions[1].ActualHeight);
		});
	}

	[Fact]
	public void Grid_spacing_works_with_pixel_auto_and_star_tracks()
	{
		Run(() =>
		{
			var grid = new Grid { ColumnSpacing = 10 };
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
			var pixel = new Rectangle();
			var auto = new Rectangle { Width = 20 };
			var star = new Rectangle();
			Grid.SetColumn(auto, 1);
			Grid.SetColumn(star, 2);
			grid.Children.Add(pixel);
			grid.Children.Add(auto);
			grid.Children.Add(star);
			using var h = new LayoutHarness(grid, 100, 50);
			Assert.Equal(0, h.Allocation(pixel).X);
			Assert.Equal(30, h.Allocation(pixel).Width);
			Assert.Equal(40, h.Allocation(auto).X);
			Assert.Equal(20, h.Allocation(auto).Width);
			Assert.Equal(70, h.Allocation(star).X);
			Assert.Equal(30, h.Allocation(star).Width);
		});
	}

	[Fact]
	public void Grid_spacing_can_be_changed_and_removed_after_the_children_were_placed()
	{
		Run(() =>
		{
			var grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			var left = new Rectangle();
			var right = new Rectangle();
			Grid.SetColumn(right, 1);
			grid.Children.Add(left);
			grid.Children.Add(right);
			using var h = new LayoutHarness(grid, 100, 50);
			AssertRect(50, 0, 50, 50, h.Allocation(right));

			grid.ColumnSpacing = 20;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(right).X == 60), "spacing was not applied");
			Assert.Equal(1, Grid.GetColumn(right));
			AssertRect(0, 0, 40, 50, h.Allocation(left));

			grid.ColumnSpacing = 0;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(right).X == 50), "spacing was not removed");
			Assert.Equal(1, WpfC.Grid.GetColumn(right.Peer));
		});
	}

	[Fact]
	public void Border_insets_its_child_by_BorderThickness_and_Padding_and_follows_changes()
	{
		Run(() =>
		{
			var border = new Border
			{
				BorderThickness = new Thickness(2),
				BorderBrush = new SolidColorBrush(Colors.Red),
				Padding = new Thickness(3),
			};
			var child = new Rectangle();
			border.Child = child;
			Assert.Same(border, child.Parent);
			using var h = new LayoutHarness(border, 100, 60);
			AssertRect(5, 5, 90, 50, h.Allocation(child));

			border.Padding = new Thickness(10, 0, 0, 4);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(child).X == 12), "Padding was not re-applied");
			Assert.Equal(2.0, h.Allocation(child).Y);
		});
	}

	[Fact]
	public void Border_peer_receives_the_appearance_and_the_child_is_detached_when_replaced()
	{
		Run(() =>
		{
			var border = new Border
			{
				Background = new SolidColorBrush(Colors.Blue),
				CornerRadius = new CornerRadius(4, 5, 6, 7),
				BackgroundSizing = BackgroundSizing.OuterBorderEdge,
			};
			var peer = (WpfC.Border)border.Peer;
			Assert.Equal(new System.Windows.CornerRadius(4, 5, 6, 7), peer.CornerRadius);
			Assert.NotNull(peer.Background);
			Assert.Equal(BackgroundSizing.OuterBorderEdge, border.BackgroundSizing);
			var first = new Rectangle();
			var second = new Rectangle();
			border.Child = first;
			border.Child = second;
			Assert.Null(first.Parent);
			Assert.Same(border, second.Parent);
			Assert.Same(second.Peer, peer.Child);
			border.Child = null!;
			Assert.Null(peer.Child);
		});
	}

	[Fact]
	public void Canvas_places_children_at_Left_and_Top_and_moves_them()
	{
		Run(() =>
		{
			var canvas = new Canvas();
			var moved = new Rectangle { Width = 10, Height = 10 };
			var origin = new Rectangle { Width = 10, Height = 10 };
			Canvas.SetLeft(moved, 15);
			Canvas.SetTop(moved, 25);
			canvas.Children.Add(moved);
			canvas.Children.Add(origin);
			using var h = new LayoutHarness(canvas, 100, 60);
			AssertRect(15, 25, 10, 10, h.Allocation(moved));
			AssertRect(0, 0, 10, 10, h.Allocation(origin));

			Canvas.SetLeft(moved, 40);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(moved).X == 40), "Canvas.Left change was not applied");
			Assert.Equal(40.0, Canvas.GetLeft(moved));
		});
	}

	[Fact]
	public void Canvas_ZIndex_is_stored_and_reaches_the_peer()
	{
		Run(() =>
		{
			var canvas = new Canvas();
			var top = new Rectangle();
			Assert.Equal(0, Canvas.GetZIndex(top));
			Canvas.SetZIndex(top, 3);
			canvas.Children.Add(top);
			Assert.Equal(3, Canvas.GetZIndex(top));
			Assert.Equal(3, WpfC.Panel.GetZIndex(top.Peer));
		});
	}

	[Fact]
	public void ScrollViewer_reports_extent_viewport_and_scrolls_with_ChangeView()
	{
		Run(() =>
		{
			var viewer = new ScrollViewer();
			var tall = new Rectangle { Height = 300 };
			viewer.Content = tall;
			var raised = new List<bool>();
			viewer.ViewChanged += (s, e) => raised.Add(e.IsIntermediate);
			using var h = new LayoutHarness(viewer, 100, 100);
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight == 300), "no extent");
			Assert.Equal(100.0, viewer.ViewportHeight);
			Assert.Equal(200.0, viewer.ScrollableHeight);
			Assert.Equal(0.0, viewer.VerticalOffset);
			Assert.Equal(Visibility.Visible, viewer.ComputedVerticalScrollBarVisibility);

			Assert.True(viewer.ChangeView(null, 50, null));
			Assert.Equal(50.0, viewer.VerticalOffset);
			Assert.True(LayoutHarness.Pump(() => raised.Count > 0), "ViewChanged was not raised");
			Assert.False(raised[0]);

			viewer.ChangeView(null, 1000, null, true);
			Assert.Equal(200.0, viewer.VerticalOffset);
			viewer.ScrollToVerticalOffset(-5);
			Assert.Equal(0.0, viewer.VerticalOffset);
		});
	}

	[Fact]
	public void ScrollViewer_ViewChanged_is_not_raised_by_a_nested_ScrollViewer()
	{
		Run(() =>
		{
			var inner = new ScrollViewer { Height = 50, Content = new Rectangle { Height = 300 } };
			var outer = new ScrollViewer { Content = inner };
			int outerRaised = 0, innerRaised = 0;
			outer.ViewChanged += (s, e) => outerRaised++;
			inner.ViewChanged += (s, e) => innerRaised++;
			using var h = new LayoutHarness(outer, 100, 100);
			Assert.True(LayoutHarness.Pump(() => inner.ExtentHeight == 300), "no extent");
			outerRaised = 0;
			innerRaised = 0;
			inner.ScrollToVerticalOffset(40);
			Assert.True(LayoutHarness.Pump(() => innerRaised > 0), "inner ViewChanged was not raised");
			LayoutHarness.Pump(() => false, 200);
			Assert.Equal(0, outerRaised);
		});
	}

	[Fact]
	public void ScrollViewer_defaults_constrain_the_width_and_horizontal_Auto_scrolls_wide_content()
	{
		Run(() =>
		{
			var viewer = new ScrollViewer();
			Assert.Equal(ScrollBarVisibility.Disabled, viewer.HorizontalScrollBarVisibility);
			Assert.Equal(ScrollBarVisibility.Visible, viewer.VerticalScrollBarVisibility);
			Assert.Equal(ScrollMode.Enabled, viewer.HorizontalScrollMode);
			var wide = new Rectangle { Width = 500, Height = 20, HorizontalAlignment = HorizontalAlignment.Left };
			viewer.Content = wide;
			using var h = new LayoutHarness(viewer, 100, 100);
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentWidth > 0), "no extent");
			Assert.Equal(0.0, viewer.ScrollableWidth);

			viewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
			Assert.True(LayoutHarness.Pump(() => viewer.ScrollableWidth == 400), "the wide content did not scroll");
			Assert.True(viewer.ChangeView(120, null, null));
			Assert.Equal(120.0, viewer.HorizontalOffset);
		});
	}

	[Fact]
	public void ScrollViewer_modes_and_attached_visibility_map_to_the_peer()
	{
		Run(() =>
		{
			var viewer = new ScrollViewer();
			var peer = (WpfC.ScrollViewer)viewer.Peer;
			Assert.Equal(WpfC.ScrollBarVisibility.Disabled, peer.HorizontalScrollBarVisibility);
			Assert.Equal(WpfC.ScrollBarVisibility.Visible, peer.VerticalScrollBarVisibility);
			viewer.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
			Assert.Equal(WpfC.ScrollBarVisibility.Hidden, peer.VerticalScrollBarVisibility);
			viewer.VerticalScrollMode = ScrollMode.Disabled;
			Assert.Equal(WpfC.ScrollBarVisibility.Disabled, peer.VerticalScrollBarVisibility);
			viewer.VerticalScrollMode = ScrollMode.Auto;
			Assert.Equal(WpfC.ScrollBarVisibility.Hidden, peer.VerticalScrollBarVisibility);
			ScrollViewer.SetHorizontalScrollBarVisibility(viewer, ScrollBarVisibility.Visible);
			Assert.Equal(ScrollBarVisibility.Visible, viewer.HorizontalScrollBarVisibility);
			Assert.Equal(WpfC.ScrollBarVisibility.Visible, peer.HorizontalScrollBarVisibility);
			Assert.Equal(ScrollMode.Disabled, ScrollViewer.GetVerticalScrollMode(new ScrollViewer { VerticalScrollMode = ScrollMode.Disabled }));
		});
	}

	[Fact]
	public void ContentPresenter_hosts_an_element_with_padding_and_shows_text_content()
	{
		Run(() =>
		{
			var presenter = new ContentPresenter { Padding = new Thickness(4, 6, 8, 2) };
			var child = new Rectangle { Width = 20, Height = 10, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top };
			presenter.Content = child;
			Assert.Same(presenter, child.Parent);
			using var h = new LayoutHarness(presenter, 100, 60);
			AssertRect(4, 6, 20, 10, h.Allocation(child));

			presenter.Content = "text";
			Assert.Null(child.Parent);
			Assert.Equal("text", ((WpfC.ContentControl)presenter.Peer).Content);
		});
	}

	[Fact]
	public void Margin_and_alignment_place_an_element_in_its_slot()
	{
		Run(() =>
		{
			var grid = new Grid();
			var margined = new Rectangle { Height = 10, Margin = new Thickness(4, 5, 6, 7), VerticalAlignment = VerticalAlignment.Top };
			var corner = new Rectangle { Width = 30, Height = 10, HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Bottom };
			grid.Children.Add(margined);
			grid.Children.Add(corner);
			using var h = new LayoutHarness(grid, 100, 60);
			AssertRect(4, 5, 90, 10, h.Allocation(margined));
			AssertRect(70, 50, 30, 10, h.Allocation(corner));
		});
	}

	[Fact]
	public void MinWidth_and_MinHeight_grow_an_unsized_element()
	{
		Run(() =>
		{
			var stack = new StackPanel { Orientation = Orientation.Horizontal };
			var small = new Rectangle { MinWidth = 40, MinHeight = 25, VerticalAlignment = VerticalAlignment.Top };
			stack.Children.Add(small);
			using var h = new LayoutHarness(stack, 100, 60);
			Assert.Equal(40.0, h.Allocation(small).Width);
			Assert.Equal(25.0, h.Allocation(small).Height);
		});
	}

	[Fact]
	public void ActualWidth_and_ActualHeight_equal_the_real_allocation()
	{
		Run(() =>
		{
			var grid = new Grid();
			for (int i = 0; i < 3; i++)
				grid.ColumnDefinitions.Add(new ColumnDefinition());
			var cell = new Rectangle();
			Grid.SetColumn(cell, 1);
			grid.Children.Add(cell);
			using var h = new LayoutHarness(grid, 100, 50);
			var allocation = h.Allocation(cell);
			Assert.Equal(allocation.Width, cell.ActualWidth);
			Assert.Equal(allocation.Height, cell.ActualHeight);
			Assert.Equal(new Size(cell.ActualWidth, cell.ActualHeight), cell.RenderSize);
			Assert.Equal(0.0, Math.IEEERemainder(cell.ActualWidth, 1));
		});
	}

	[Fact]
	public void Visibility_Collapsed_hides_the_element_and_Opacity_reaches_the_peer()
	{
		Run(() =>
		{
			var stack = new StackPanel();
			var shown = new Rectangle { Height = 10, Opacity = 0.25 };
			var hidden = new Rectangle { Height = 10, Visibility = Visibility.Collapsed };
			stack.Children.Add(hidden);
			stack.Children.Add(shown);
			using var h = new LayoutHarness(stack, 100, 60);
			Assert.False(hidden.Peer.Widget.IsVisible);
			Assert.Equal(0.0, h.Allocation(shown).Y);
			Assert.Equal(0.25, shown.Peer.Opacity);
			Assert.Equal(0.0, hidden.ActualHeight);
		});
	}

	[Fact]
	public void UseLayoutRounding_is_on_by_default_and_reaches_the_peer()
	{
		Run(() =>
		{
			var rectangle = new Rectangle();
			Assert.True(rectangle.UseLayoutRounding);
			Assert.True(rectangle.Peer.UseLayoutRounding);
			rectangle.UseLayoutRounding = false;
			Assert.False(rectangle.Peer.UseLayoutRounding);
			Assert.True(new StackPanel().Peer.UseLayoutRounding);
		});
	}

	[Fact]
	public void SizeChanged_reports_the_previous_and_new_size()
	{
		Run(() =>
		{
			var panel = new Grid();
			var changes = new List<SizeChangedEventArgs>();
			object? sender = null;
			panel.SizeChanged += (s, e) =>
			{
				sender = s;
				changes.Add(e);
			};
			using var h = new LayoutHarness(panel, 100, 60);
			Assert.True(LayoutHarness.Pump(() => changes.Count > 0), "SizeChanged was not raised on the first layout");
			Assert.Same(panel, sender);
			Assert.Equal(new Size(100, 60), changes[^1].NewSize);
			Assert.Same(panel, changes[^1].OriginalSource);

			changes.Clear();
			panel.Width = 120;
			Assert.True(LayoutHarness.Pump(() => changes.Count > 0 && changes[^1].NewSize.Width == 120),
				"SizeChanged was not raised after Width changed");
			Assert.Equal(100.0, changes[0].PreviousSize.Width);
		});
	}

	[Fact]
	public void LayoutUpdated_is_raised_by_a_layout_pass_and_Loaded_Unloaded_follow_the_window()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var child = new Rectangle { Height = 10 };
			panel.Children.Add(child);
			int updates = 0, loaded = 0, unloaded = 0;
			object? updatedSender = null;
			panel.LayoutUpdated += (s, e) =>
			{
				updatedSender = s;
				updates++;
			};
			panel.Loaded += (s, e) => loaded++;
			panel.Unloaded += (s, e) => unloaded++;
			Assert.False(panel.IsLoaded);
			var h = new LayoutHarness(panel, 100, 60);
			Assert.True(LayoutHarness.Pump(() => loaded == 1), "Loaded was not raised");
			Assert.True(panel.IsLoaded);

			// A managed layout pass raises it; the GTK frame clock does not on this tree (see the report).
			child.Height = 30;
			panel.UpdateLayout();
			Assert.True(updates > 0, "LayoutUpdated was not raised after a layout pass");
			Assert.Null(updatedSender);
			h.Dispose();
			Assert.True(LayoutHarness.Pump(() => unloaded == 1), "Unloaded was not raised");
			Assert.False(panel.IsLoaded);
		});
	}
}
