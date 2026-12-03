using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;
using Windows.UI;

namespace Gtk4.WinUI.Tests;

/// <summary>BorderBrush, BorderThickness and CornerRadius of Grid and StackPanel: the border is painted and insets the content.</summary>
public class PanelBorderTests : GtkTestBase
{
	static Border Box(double? width = null, double? height = null) => new Border
	{
		Background = new SolidColorBrush(Color.FromArgb(255, 200, 0, 0)),
		Width = width ?? double.NaN, Height = height ?? double.NaN,
	};

	static Brush Blue => new SolidColorBrush(Color.FromArgb(255, 0, 0, 255));

	[Fact]
	public void The_properties_default_to_nothing_and_round_trip()
	{
		Run(() =>
		{
			var grid = new Grid();
			var stack = new StackPanel();
			Assert.Null(grid.BorderBrush);
			Assert.Equal(new Thickness(0), grid.BorderThickness);
			Assert.Equal(new CornerRadius(0), stack.CornerRadius);
			grid.BorderBrush = Blue;
			grid.BorderThickness = new Thickness(1, 2, 3, 4);
			grid.CornerRadius = new CornerRadius(5);
			stack.BorderThickness = new Thickness(6);
			Assert.Equal(new Thickness(1, 2, 3, 4), grid.BorderThickness);
			Assert.Equal(new CornerRadius(5), grid.CornerRadius);
			Assert.Equal(new Thickness(6), stack.BorderThickness);
			Assert.NotNull(grid.BorderBrush);
		});
	}

	[Fact]
	public void A_grid_child_sits_inside_the_border_and_the_padding()
	{
		Run(() =>
		{
			var child = Box();
			var grid = new Grid
			{
				BorderBrush = Blue, BorderThickness = new Thickness(3), Padding = new Thickness(7),
				CornerRadius = new CornerRadius(4),
			};
			grid.Children.Add(child);
			using var harness = new LayoutHarness(grid, 300, 200);
			var r = harness.Allocation(child);
			Assert.Equal(10, r.X, 1);
			Assert.Equal(10, r.Y, 1);
			Assert.Equal(300 - 20, r.Width, 1);
			Assert.Equal(200 - 20, r.Height, 1);
			Assert.Equal(300, grid.ActualWidth, 1);
		});
	}

	[Fact]
	public void Changing_the_grid_border_thickness_moves_the_children()
	{
		Run(() =>
		{
			var child = Box();
			var grid = new Grid();
			grid.Children.Add(child);
			using var harness = new LayoutHarness(grid, 300, 200);
			Assert.Equal(0, harness.Allocation(child).X, 1);
			grid.BorderBrush = Blue;
			grid.BorderThickness = new Thickness(5, 0, 0, 0);
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(harness.Allocation(child).X - 5) < 1),
				"The child did not move in.");
			grid.BorderThickness = new Thickness(0);
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(harness.Allocation(child).X) < 1),
				"The child did not move back.");
		});
	}

	[Fact]
	public void A_grid_and_a_stack_panel_without_a_size_include_the_border_in_their_size()
	{
		Run(() =>
		{
			var grid = new Grid { BorderBrush = Blue, BorderThickness = new Thickness(5), Padding = new Thickness(2),
				VerticalAlignment = VerticalAlignment.Top };
			grid.Children.Add(Box(50, 30));
			var stack = new StackPanel { BorderBrush = Blue, BorderThickness = new Thickness(5), Padding = new Thickness(2),
				VerticalAlignment = VerticalAlignment.Top };
			stack.Children.Add(Box(50, 30));
			var host = new StackPanel { Orientation = Orientation.Horizontal };
			host.Children.Add(grid);
			host.Children.Add(stack);
			using var harness = new LayoutHarness(host, 300, 200);
			Assert.Equal(64, grid.ActualWidth, 1);
			Assert.Equal(44, grid.ActualHeight, 1);
			Assert.Equal(64, stack.ActualWidth, 1);
			Assert.Equal(44, stack.ActualHeight, 1);
		});
	}

	[Fact]
	public void A_stack_panel_child_sits_inside_the_border()
	{
		Run(() =>
		{
			var child = Box(height: 20);
			var stack = new StackPanel { BorderBrush = Blue, BorderThickness = new Thickness(4, 6, 4, 6) };
			stack.Children.Add(child);
			using var harness = new LayoutHarness(stack, 300, 200);
			var r = harness.Allocation(child);
			Assert.Equal(4, r.X, 1);
			Assert.Equal(6, r.Y, 1);
			Assert.Equal(300 - 8, r.Width, 1);
			Assert.Equal(20, r.Height, 1);
		});
	}

	[Fact]
	public void The_border_is_drawn_in_its_brush_colour_around_the_panel()
	{
		Run(() =>
		{
			var grid = new Grid
			{
				Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
				BorderBrush = new SolidColorBrush(Color.FromArgb(255, 0, 0, 255)),
				BorderThickness = new Thickness(6),
			};
			grid.Children.Add(Box());
			using var harness = new LayoutHarness(grid, 120, 80);
			var pixels = WidgetPixels.Capture(harness.Content.Peer.Widget);
			Assert.Equal((byte)255, pixels.At(3, 40).B);
			Assert.Equal((byte)0, pixels.At(3, 40).R);
			Assert.Equal((byte)200, pixels.At(60, 40).R);
		});
	}

	[Fact]
	public void A_single_sided_border_paints_only_that_side()
	{
		Run(() =>
		{
			var stack = new StackPanel
			{
				Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
				BorderBrush = new SolidColorBrush(Color.FromArgb(255, 0, 0, 255)),
				BorderThickness = new Thickness(0, 0, 0, 4),
			};
			stack.Children.Add(Box(10, 10));
			using var harness = new LayoutHarness(stack, 120, 80);
			var pixels = WidgetPixels.Capture(harness.Content.Peer.Widget);
			
			Assert.Equal((byte)255, pixels.At(60, pixels.Height - 2).B);
			Assert.Equal((byte)0, pixels.At(60, pixels.Height - 2).R);
			Assert.Equal((byte)255, pixels.At(60, 40).R);
			Assert.Equal((byte)255, pixels.At(2, 40).R);
		});
	}

	[Fact]
	public void A_corner_radius_rounds_the_panel_corners()
	{
		Run(() =>
		{
			var grid = new Grid
			{
				Background = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0)),
				CornerRadius = new CornerRadius(20),
			};
			using var harness = new LayoutHarness(grid, 120, 80);
			var pixels = WidgetPixels.Capture(harness.Content.Peer.Widget);
			Assert.Equal((byte)0, pixels.At(0, 0).A);
			Assert.Equal((byte)255, pixels.At(60, 40).A);
		});
	}
}