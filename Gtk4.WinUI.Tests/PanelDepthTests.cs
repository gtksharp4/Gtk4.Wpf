using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Grid and StackPanel: track sizing, spans, alignment and visibility, by measure/arrange and in a window.</summary>
public class PanelDepthTests : GtkTestBase
{
	static Rectangle Box(double w, double h) => new Rectangle { Width = w, Height = h };

	static void Layout(FrameworkElement e, double w, double h)
	{
		e.Measure(new Size(w, h));
		e.Arrange(new Rect(0, 0, w, h));
	}

	static Grid Columns(params GridLength[] widths)
	{
		var grid = new Grid();
		foreach (var width in widths)
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
		return grid;
	}

	static GridLength Star(double v = 1) => new GridLength(v, GridUnitType.Star);

	[Fact]
	public void An_Auto_column_is_as_wide_as_its_widest_child_plus_margins()
	{
		Run(() =>
		{
			var grid = Columns(GridLength.Auto, Star());
			var a = Box(30, 10);
			var b = new Rectangle { Width = 50, Height = 10, Margin = new Thickness(5, 0, 7, 0) };
			grid.Children.Add(a);
			grid.Children.Add(b);
			Layout(grid, 300, 100);
			Assert.Equal(62, grid.ColumnDefinitions[0].ActualWidth);
			Assert.Equal(238, grid.ColumnDefinitions[1].ActualWidth);
		});
	}

	[Fact]
	public void Star_columns_share_the_rest_in_proportion()
	{
		Run(() =>
		{
			var grid = Columns(new GridLength(60), Star(1), Star(2));
			Layout(grid, 360, 50);
			Assert.Equal(60, grid.ColumnDefinitions[0].ActualWidth);
			Assert.Equal(100, grid.ColumnDefinitions[1].ActualWidth);
			Assert.Equal(200, grid.ColumnDefinitions[2].ActualWidth);
		});
	}

	[Fact]
	public void A_child_spanning_two_star_columns_gets_both_widths()
	{
		Run(() =>
		{
			var grid = Columns(Star(), Star());
			var wide = new Rectangle();
			Grid.SetColumnSpan(wide, 2);
			grid.Children.Add(wide);
			Layout(grid, 200, 40);
			Assert.Equal(200, wide.ActualWidth);
			Assert.Equal(2, Grid.GetColumnSpan(wide));
		});
	}

	[Fact]
	public void A_child_spanning_rows_gets_their_combined_height()
	{
		Run(() =>
		{
			var grid = new Grid();
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(45) });
			var tall = new Rectangle();
			Grid.SetRowSpan(tall, 2);
			grid.Children.Add(tall);
			Layout(grid, 100, 200);
			Assert.Equal(75, tall.ActualHeight);
		});
	}

	[Fact]
	public void MinWidth_and_MaxWidth_of_a_star_column_bound_its_share()
	{
		Run(() =>
		{
			var grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = Star(), MinWidth = 120 });
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = Star(), MaxWidth = 50 });
			Layout(grid, 200, 20);
			Assert.True(grid.ColumnDefinitions[0].ActualWidth >= 120);
			Assert.True(grid.ColumnDefinitions[1].ActualWidth <= 50);
		});
	}

	[Fact]
	public void A_collapsed_child_does_not_size_an_Auto_row()
	{
		Run(() =>
		{
			var grid = new Grid();
			grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			var hidden = Box(10, 80);
			hidden.Visibility = Visibility.Collapsed;
			grid.Children.Add(hidden);
			grid.Children.Add(Box(10, 20));
			Layout(grid, 100, 200);
			Assert.Equal(20, grid.RowDefinitions[0].ActualHeight);
			hidden.Visibility = Visibility.Visible;
			Layout(grid, 100, 200);
			Assert.Equal(80, grid.RowDefinitions[0].ActualHeight);
		});
	}

	[Fact]
	public void A_Grid_without_definitions_overlaps_its_children_and_sizes_to_the_largest()
	{
		Run(() =>
		{
			var grid = new Grid();
			grid.Children.Add(Box(40, 10));
			grid.Children.Add(Box(20, 70));
			grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(40, grid.DesiredSize.Width);
			Assert.Equal(70, grid.DesiredSize.Height);
		});
	}

	[Fact]
	public void Star_tracks_take_their_content_size_when_the_space_is_unbounded()
	{
		Run(() =>
		{
			var grid = Columns(Star(), Star());
			grid.Children.Add(Box(30, 10));
			var second = Box(50, 10);
			Grid.SetColumn(second, 1);
			grid.Children.Add(second);
			grid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(80, grid.DesiredSize.Width);
		});
	}

	[Fact]
	public void A_row_or_column_past_the_last_definition_lands_in_the_last_track()
	{
		Run(() =>
		{
			var grid = Columns(new GridLength(40), new GridLength(60));
			var far = new Rectangle();
			Grid.SetColumn(far, 5);
			grid.Children.Add(far);
			Layout(grid, 100, 20);
			Assert.Equal(60, far.ActualWidth);
		});
	}

	[Fact]
	public void Definitions_added_later_change_the_layout()
	{
		Run(() =>
		{
			var grid = new Grid();
			var box = new Rectangle();
			grid.Children.Add(box);
			Layout(grid, 200, 20);
			Assert.Equal(200, box.ActualWidth);
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(80) });
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			Layout(grid, 200, 20);
			Assert.Equal(80, box.ActualWidth);
		});
	}

	[Fact]
	public void The_attached_defaults_are_row_and_column_zero_with_span_one()
	{
		Run(() =>
		{
			var box = new Rectangle();
			Assert.Equal((0, 0, 1, 1), (Grid.GetRow(box), Grid.GetColumn(box), Grid.GetRowSpan(box), Grid.GetColumnSpan(box)));
		});
	}

	[Fact]
	public void Child_alignment_places_it_inside_its_cell_in_a_real_window()
	{
		Run(() =>
		{
			var grid = new Grid();
			var box = new Rectangle
			{
				Width = 40, Height = 20, HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Bottom,
			};
			grid.Children.Add(box);
			using var h = new LayoutHarness(grid, 200, 100);
			Assert.True(LayoutHarness.Pump(() => box.Peer.ActualWidth > 0));
			var area = h.Allocation(box);
			Assert.Equal(160, area.X, 1);
			Assert.Equal(80, area.Y, 1);
		});
	}

	[Fact]
	public void A_StackPanel_stacks_vertically_and_is_as_wide_as_its_widest_child()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			panel.Children.Add(Box(30, 10));
			panel.Children.Add(Box(70, 25));
			panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(70, panel.DesiredSize.Width);
			Assert.Equal(35, panel.DesiredSize.Height);
		});
	}

	[Fact]
	public void A_horizontal_StackPanel_adds_widths_and_Spacing_between_children_only()
	{
		Run(() =>
		{
			var panel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
			panel.Children.Add(Box(30, 10));
			panel.Children.Add(Box(20, 25));
			panel.Children.Add(Box(10, 5));
			panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(72, panel.DesiredSize.Width);
			Assert.Equal(25, panel.DesiredSize.Height);
		});
	}

	[Fact]
	public void Padding_surrounds_the_children_of_a_StackPanel()
	{
		Run(() =>
		{
			var panel = new StackPanel { Padding = new Thickness(4, 6, 8, 10) };
			panel.Children.Add(Box(30, 10));
			panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(42, panel.DesiredSize.Width);
			Assert.Equal(26, panel.DesiredSize.Height);
		});
	}

	[Fact]
	public void Collapsed_children_and_their_spacing_vanish_and_return_with_Visible()
	{
		Run(() =>
		{
			var panel = new StackPanel { Spacing = 10 };
			var middle = Box(10, 20);
			panel.Children.Add(Box(10, 20));
			panel.Children.Add(middle);
			panel.Children.Add(Box(10, 20));
			panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(80, panel.DesiredSize.Height);
			middle.Visibility = Visibility.Collapsed;
			panel.InvalidateMeasure();
			panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(50, panel.DesiredSize.Height);
			middle.Visibility = Visibility.Visible;
			panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(80, panel.DesiredSize.Height);
		});
	}

	[Fact]
	public void Changing_the_Orientation_relays_out_the_children()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			panel.Children.Add(Box(30, 10));
			panel.Children.Add(Box(30, 10));
			panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal((30, 20), (panel.DesiredSize.Width, panel.DesiredSize.Height));
			panel.Orientation = Orientation.Horizontal;
			panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal((60, 10), (panel.DesiredSize.Width, panel.DesiredSize.Height));
		});
	}

	[Fact]
	public void A_stretched_child_fills_the_width_of_a_vertical_StackPanel_in_a_window()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var wide = new Border { Height = 20 };
			var fixedWidth = new Border { Height = 20, Width = 50, HorizontalAlignment = HorizontalAlignment.Left };
			panel.Children.Add(wide);
			panel.Children.Add(fixedWidth);
			using var h = new LayoutHarness(panel, 240, 100);
			Assert.True(LayoutHarness.Pump(() => wide.Peer.ActualWidth > 0));
			Assert.Equal(240, h.Allocation(wide).Width, 1);
			Assert.Equal(50, h.Allocation(fixedWidth).Width, 1);
			Assert.Equal(20, h.Allocation(fixedWidth).Y, 1);
		});
	}

	[Fact]
	public void MaxWidth_limits_a_child_of_a_vertical_StackPanel()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var child = new Border { Height = 10, MaxWidth = 60, HorizontalAlignment = HorizontalAlignment.Left };
			panel.Children.Add(child);
			using var h = new LayoutHarness(panel, 240, 100);
			Assert.True(LayoutHarness.Pump(() => child.Peer.ActualWidth >= 0 && child.Peer.IsLoaded));
			Assert.True(h.Allocation(child).Width <= 60.5);
		});
	}

	[Fact]
	public void A_Grid_inside_a_StackPanel_takes_the_remaining_width_through_Stretch()
	{
		Run(() =>
		{
			var inner = Columns(Star(), Star());
			var left = new Border { Height = 10 };
			var right = new Border { Height = 10 };
			Grid.SetColumn(right, 1);
			inner.Children.Add(left);
			inner.Children.Add(right);
			var panel = new StackPanel();
			panel.Children.Add(inner);
			using var h = new LayoutHarness(panel, 200, 50);
			Assert.True(LayoutHarness.Pump(() => right.Peer.ActualWidth > 0));
			Assert.Equal(100, h.Allocation(left).Width, 1);
			Assert.Equal(100, h.Allocation(right).X, 1);
		});
	}

	[Fact]
	public void A_child_inserted_in_the_middle_of_a_shown_StackPanel_is_drawn_in_its_place()
	{
		Run(() =>
		{
			var panel = new StackPanel { Orientation = Orientation.Horizontal };
			var a = Box(20, 10);
			var b = Box(20, 10);
			var c = Box(20, 10);
			panel.Children.Add(a);
			panel.Children.Add(c);
			using var h = new LayoutHarness(panel, 200, 50);
			Assert.True(LayoutHarness.Pump(() => c.Peer.ActualWidth > 0));
			panel.Children.Insert(1, b);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(c).X > 30));
			Assert.Equal(20, h.Allocation(b).X, 1);
			Assert.Equal(40, h.Allocation(c).X, 1);
			panel.Children.Insert(0, Box(20, 10));
			Assert.True(LayoutHarness.Pump(() => h.Allocation(a).X > 10));
			Assert.Equal(20, h.Allocation(a).X, 1);
		});
	}
}
