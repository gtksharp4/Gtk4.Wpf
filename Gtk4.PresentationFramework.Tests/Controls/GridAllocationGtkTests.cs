using System;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>Real GTK: the Grid widget allocates pixel, Auto and star tracks the way WPF does.</summary>
public class GridAllocationGtkTests : WpfGtkTestBase
{
	const string LongText = "A considerably longer text that is far wider than two hundred pixels in any default font";

	static Border Cell(string text = "x", UIElement? content = null) =>
		new Border { Child = content ?? new TextBlock { Text = text } };

	static Grid MakeGrid(double width, double height, params GridLength[] columns)
	{
		var grid = new Grid
		{
			Width = width, Height = height,
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		};
		foreach (var c in columns) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = c });
		return grid;
	}

	static Border AddCell(Grid grid, int column, int row = 0, string text = "x")
	{
		var cell = Cell(text);
		Grid.SetColumn(cell, column);
		Grid.SetRow(cell, row);
		grid.Children.Add(cell);
		return cell;
	}

	static WpfWindow Show(Grid grid, SizeToContent sizeToContent = SizeToContent.Manual)
	{
		var window = new WpfWindow { Width = 600, Height = 450, Content = grid, SizeToContent = sizeToContent };
		window.Show();
		GtkState.Require(() => grid.RenderSize.Width > 0 && grid.RenderSize.Height > 0, "grid layout", grid);
		GtkPump.For(150);
		return window;
	}

	static Graphene.Rect Bounds(UIElement element, UIElement relativeTo)
	{
		Assert.True(element.Widget.ComputeBounds(relativeTo.Widget, out var bounds));
		return bounds;
	}

	static void Equal(double expected, double actual) => Assert.InRange(actual, expected - 1, expected + 1);

	static double Natural(UIElement element)
	{
		element.Widget.Measure(Gtk.Orientation.Horizontal, -1, out _, out int natural, out _, out _);
		return natural;
	}

	[Fact]
	public void Star_columns_share_the_width_by_weight() => Run(() =>
	{
		var grid = MakeGrid(300, 100, new GridLength(1, GridUnitType.Star), new GridLength(2, GridUnitType.Star));
		var a = AddCell(grid, 0);
		var b = AddCell(grid, 1);
		var window = Show(grid);
		try
		{
			Equal(100, Bounds(a, grid).Width);
			Equal(200, Bounds(b, grid).Width);
			Equal(100, Bounds(b, grid).X);
			Equal(100, grid.ColumnDefinitions[0].ActualWidth);
			Equal(200, grid.ColumnDefinitions[1].ActualWidth);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Wide_content_does_not_stretch_a_star_grid_and_is_clipped_to_its_cell() => Run(() =>
	{
		var grid = MakeGrid(300, 100, new GridLength(1, GridUnitType.Star), new GridLength(2, GridUnitType.Star));
		var a = AddCell(grid, 0, text: LongText);
		var b = AddCell(grid, 1, text: LongText);
		var window = Show(grid);
		try
		{
			Equal(300, Bounds(grid, grid).Width);
			Equal(300, grid.ActualWidth);
			Equal(100, grid.ColumnDefinitions[0].ActualWidth);
			Equal(200, grid.ColumnDefinitions[1].ActualWidth);
			Equal(100, Bounds(b, grid).X);
			Assert.Equal(2, grid.ClippedChildCount);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void A_pixel_column_keeps_its_width_with_short_and_wide_content() => Run(() =>
	{
		foreach (var text in new[] { "x", LongText })
		{
			var grid = MakeGrid(300, 100, new GridLength(50), new GridLength(1, GridUnitType.Star));
			var a = AddCell(grid, 0, text: text);
			var b = AddCell(grid, 1);
			var window = Show(grid);
			try
			{
				Equal(50, grid.ColumnDefinitions[0].ActualWidth);
				Equal(250, grid.ColumnDefinitions[1].ActualWidth);
				Assert.True(Bounds(a, grid).Width >= 50 - 1);
				Equal(50, Bounds(b, grid).X);
				Equal(250, Bounds(b, grid).Width);
			}
			finally { window.Close(); }
		}
	});

	[Fact]
	public void Auto_takes_the_child_width_and_the_stars_split_the_rest() => Run(() =>
	{
		var grid = MakeGrid(300, 100, GridLength.Auto, new GridLength(1, GridUnitType.Star),
			new GridLength(3, GridUnitType.Star));
		var a = AddCell(grid, 0, text: "Auto column");
		AddCell(grid, 1);
		AddCell(grid, 2);
		var window = Show(grid);
		try
		{
			double w = Natural(a);
			Assert.True(w > 10);
			Equal(w, grid.ColumnDefinitions[0].ActualWidth);
			Equal((300 - w) / 4, grid.ColumnDefinitions[1].ActualWidth);
			Equal(3 * (300 - w) / 4, grid.ColumnDefinitions[2].ActualWidth);
			Equal(w, Bounds(a, grid).Width);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Pixel_columns_wider_than_the_grid_are_clipped_by_it() => Run(() =>
	{
		var grid = MakeGrid(300, 100, new GridLength(200), new GridLength(200));
		var a = AddCell(grid, 0);
		var b = AddCell(grid, 1);
		var window = Show(grid);
		try
		{
			Equal(200, Bounds(a, grid).Width);
			Equal(200, Bounds(b, grid).X);
			Equal(200, grid.ColumnDefinitions[1].ActualWidth);
			Equal(300, Bounds(grid, grid).Width);
			Assert.Equal(1, grid.ClippedChildCount);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Star_columns_honour_MaxWidth_and_MinWidth() => Run(() =>
	{
		var grid = MakeGrid(300, 100, new GridLength(1, GridUnitType.Star), new GridLength(1, GridUnitType.Star));
		grid.ColumnDefinitions[0].MaxWidth = 80;
		AddCell(grid, 0);
		AddCell(grid, 1);
		var other = MakeGrid(300, 100, new GridLength(1, GridUnitType.Star), new GridLength(1, GridUnitType.Star));
		other.ColumnDefinitions[0].MinWidth = 200;
		var a = AddCell(other, 0);
		var b = AddCell(other, 1);
		var window = Show(grid);
		var window2 = Show(other);
		try
		{
			Equal(80, grid.ColumnDefinitions[0].ActualWidth);
			Equal(220, grid.ColumnDefinitions[1].ActualWidth);
			Equal(200, Bounds(a, other).Width);
			Equal(100, Bounds(b, other).Width);
			Equal(200, Bounds(b, other).X);
		}
		finally { window.Close(); window2.Close(); }
	});

	[Fact]
	public void Rows_follow_the_same_rules_as_columns() => Run(() =>
	{
		var weights = MakeGrid(100, 300, new GridLength(1, GridUnitType.Star));
		weights.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		weights.RowDefinitions.Add(new RowDefinition { Height = new GridLength(2, GridUnitType.Star) });
		AddCell(weights, 0, 0);
		var b = AddCell(weights, 0, 1);
		var pixels = MakeGrid(100, 300, new GridLength(1, GridUnitType.Star));
		pixels.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });
		pixels.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
		AddCell(pixels, 0, 0, LongText);
		var d = AddCell(pixels, 0, 1);
		var window = Show(weights);
		var window2 = Show(pixels);
		try
		{
			Equal(100, weights.RowDefinitions[0].ActualHeight);
			Equal(200, weights.RowDefinitions[1].ActualHeight);
			Equal(100, Bounds(b, weights).Y);
			Equal(200, Bounds(b, weights).Height);
			Equal(40, pixels.RowDefinitions[0].ActualHeight);
			Equal(260, pixels.RowDefinitions[1].ActualHeight);
			Equal(40, Bounds(d, pixels).Y);
		}
		finally { window.Close(); window2.Close(); }
	});

	[Fact]
	public void A_spanning_child_covers_its_columns_and_widens_Auto_tracks_equally() => Run(() =>
	{
		var star = MakeGrid(300, 100, new GridLength(1, GridUnitType.Star), new GridLength(2, GridUnitType.Star));
		var spanning = AddCell(star, 0);
		Grid.SetColumnSpan(spanning, 2);
		var auto = MakeGrid(300, 100, GridLength.Auto, GridLength.Auto);
		foreach (var column in new[] { 0, 1 })
		{
			var cell = Cell(content: new Border { Width = 30, Height = 20 });
			Grid.SetColumn(cell, column);
			auto.Children.Add(cell);
		}
		var span = Cell(content: new Border { Width = 100, Height = 20 });
		Grid.SetRow(span, 1);
		Grid.SetColumnSpan(span, 2);
		auto.Children.Add(span);
		var window = Show(star);
		var window2 = Show(auto);
		try
		{
			Equal(300, Bounds(spanning, star).Width);
			Equal(0, Bounds(spanning, star).X);
			Equal(50, auto.ColumnDefinitions[0].ActualWidth);
			Equal(50, auto.ColumnDefinitions[1].ActualWidth);
			Equal(50, Bounds(auto.Children[1], auto).X);
		}
		finally { window.Close(); window2.Close(); }
	});

	[Fact]
	public void SizeToContent_sizes_star_columns_as_Auto_and_does_not_loop() => Run(() =>
	{
		var grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
		foreach (var column in new[] { 0, 1 })
		{
			var cell = Cell(content: new Border { Width = 250, Height = 20 });
			Grid.SetColumn(cell, column);
			grid.Children.Add(cell);
		}
		var window = Show(grid, SizeToContent.Width);
		try
		{
			// Under an unconstrained measure the stars size as Auto, so the grid wants the sum of the content.
			grid.Widget.Measure(Gtk.Orientation.Horizontal, -1, out _, out int natural, out _, out _);
			Equal(Natural(grid.Children[0]) + Natural(grid.Children[1]), natural);
			Assert.True(natural >= 500);
			Assert.True(window.ActualWidth >= natural - 1);
			Equal(grid.ActualWidth, grid.ColumnDefinitions[0].ActualWidth + grid.ColumnDefinitions[1].ActualWidth);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void A_centred_child_is_centred_in_its_pixel_cell_inside_its_margin() => Run(() =>
	{
		var grid = MakeGrid(300, 100, new GridLength(100), new GridLength(1, GridUnitType.Star));
		var button = new Button { Content = "OK", HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(5) };
		grid.Children.Add(button);
		var window = Show(grid);
		try
		{
			var bounds = Bounds(button, grid);
			Equal(50, bounds.X + bounds.Width / 2);
			Assert.True(bounds.X >= 5 - 1);
			Assert.True(bounds.Width < 90);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void A_collapsed_child_takes_no_space_and_a_visible_one_relays_out() => Run(() =>
	{
		var grid = MakeGrid(300, 100, GridLength.Auto, new GridLength(1, GridUnitType.Star));
		var a = AddCell(grid, 0, text: "Auto column");
		AddCell(grid, 1);
		a.Visibility = Visibility.Collapsed;
		var window = Show(grid);
		try
		{
			Equal(0, grid.ColumnDefinitions[0].ActualWidth);
			Equal(300, grid.ColumnDefinitions[1].ActualWidth);
			a.Visibility = Visibility.Visible;
			GtkState.Require(() => grid.ColumnDefinitions[0].ActualWidth > 0, "relayout", grid);
			Equal(Natural(a), grid.ColumnDefinitions[0].ActualWidth);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void A_column_width_change_after_show_reallocates() => Run(() =>
	{
		var grid = MakeGrid(400, 100, new GridLength(1, GridUnitType.Star), new GridLength(1, GridUnitType.Star));
		var a = AddCell(grid, 0);
		AddCell(grid, 1);
		var window = Show(grid);
		try
		{
			Equal(200, grid.ColumnDefinitions[0].ActualWidth);
			grid.ColumnDefinitions[1].Width = new GridLength(3, GridUnitType.Star);
			GtkState.Require(() => Math.Abs(grid.ColumnDefinitions[0].ActualWidth - 100) < 2, "re-allocation", grid);
			Equal(300, grid.ColumnDefinitions[1].ActualWidth);
			Equal(100, Bounds(a, grid).Width);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void A_child_margin_is_taken_off_its_cell_and_counts_in_an_Auto_track() => Run(() =>
	{
		var grid = MakeGrid(300, 100, new GridLength(100), GridLength.Auto, new GridLength(1, GridUnitType.Star));
		var pixel = AddCell(grid, 0);
		pixel.Margin = new Thickness(10, 4, 30, 0);
		var auto = AddCell(grid, 1);
		auto.Margin = new Thickness(8, 0, 12, 0);
		AddCell(grid, 2);
		var window = Show(grid);
		try
		{
			Equal(10, Bounds(pixel, grid).X);
			Equal(60, Bounds(pixel, grid).Width);
			Equal(4, Bounds(pixel, grid).Y);
			Equal(100, grid.ColumnDefinitions[0].ActualWidth);
			Equal(Natural(auto) + 20, grid.ColumnDefinitions[1].ActualWidth);
			Equal(108, Bounds(auto, grid).X);
			pixel.Margin = new Thickness(0, 0, 50, 0);
			GtkState.Require(() => Math.Abs(Bounds(pixel, grid).Width - 50) < 2, "margin change re-allocates", grid);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void RightToLeft_mirrors_the_columns() => Run(() =>
	{
		var grid = MakeGrid(300, 100, new GridLength(100), new GridLength(200));
		grid.FlowDirection = FlowDirection.RightToLeft;
		var a = AddCell(grid, 0);
		var b = AddCell(grid, 1);
		var window = Show(grid);
		try
		{
			Equal(200, Bounds(a, grid).X);
			Equal(100, Bounds(a, grid).Width);
			Equal(0, Bounds(b, grid).X);
		}
		finally { window.Close(); }
	});
}
