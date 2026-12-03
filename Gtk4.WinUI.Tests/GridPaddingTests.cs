using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;
using Windows.UI;

namespace Gtk4.WinUI.Tests;

/// <summary>Grid.Padding insets the children inside the grid; the grid itself keeps its size and background.</summary>
public class GridPaddingTests : GtkTestBase
{
	static Border Box(double? width = null, double? height = null) => new Border
	{
		Background = new SolidColorBrush(Color.FromArgb(255, 200, 0, 0)),
		Width = width ?? double.NaN, Height = height ?? double.NaN,
	};

	[Fact]
	public void A_child_of_a_grid_with_no_definitions_fills_the_area_inside_the_padding()
	{
		Run(() =>
		{
			var child = Box();
			var grid = new Grid { Padding = new Thickness(10, 20, 30, 40) };
			grid.Children.Add(child);
			using var harness = new LayoutHarness(grid, 300, 200);
			var r = harness.Allocation(child);
			Assert.Equal(10, r.X, 1);
			Assert.Equal(20, r.Y, 1);
			Assert.Equal(300 - 10 - 30, r.Width, 1);
			Assert.Equal(200 - 20 - 40, r.Height, 1);
			Assert.Equal(300, grid.ActualWidth, 1);
			Assert.Equal(200, grid.ActualHeight, 1);
		});
	}

	[Fact]
	public void Definitions_rows_and_columns_are_placed_inside_the_padding()
	{
		Run(() =>
		{
			var first = Box();
			var second = Box();
			var grid = new Grid { Padding = new Thickness(16), RowSpacing = 4 };
			grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
			first.Height = 30;
			grid.Children.Add(first);
			grid.Children.Add(second);
			Grid.SetRow(second, 1);
			using var harness = new LayoutHarness(grid, 300, 200);
			var a = harness.Allocation(first);
			var b = harness.Allocation(second);
			Assert.Equal(16, a.X, 1);
			Assert.Equal(16, a.Y, 1);
			Assert.Equal(30, a.Height, 1);
			Assert.Equal(16 + 30 + 4, b.Y, 1);
			Assert.Equal(200 - 16 - (16 + 30 + 4), b.Height, 1);
			Assert.Equal(300 - 32, b.Width, 1);
		});
	}

	[Fact]
	public void Changing_the_padding_moves_the_children_and_zero_padding_restores_them()
	{
		Run(() =>
		{
			var child = Box();
			var grid = new Grid();
			grid.Children.Add(child);
			using var harness = new LayoutHarness(grid, 200, 100);
			Assert.Equal(0, harness.Allocation(child).X, 1);
			grid.Padding = new Thickness(8, 0, 0, 0);
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(harness.Allocation(child).X - 8) < 1), "padding not applied");
			Assert.Equal(192, harness.Allocation(child).Width, 1);
			grid.Padding = default;
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(harness.Allocation(child).X) < 1), "padding not removed");
		});
	}

	[Fact]
	public void Rows_and_spans_past_the_definitions_stay_inside_the_padding()
	{
		Run(() =>
		{
			var far = Box();
			var spanning = Box();
			var grid = new Grid { Padding = new Thickness(10, 20, 30, 40) };
			grid.RowDefinitions.Add(new RowDefinition());
			grid.RowDefinitions.Add(new RowDefinition());
			grid.Children.Add(far);
			grid.Children.Add(spanning);
			Grid.SetRow(far, 5);
			Grid.SetRowSpan(spanning, 3);
			using var harness = new LayoutHarness(grid, 300, 200);
			var a = harness.Allocation(far);
			var b = harness.Allocation(spanning);
			Assert.Equal(20 + (200 - 60) / 2.0, a.Y, 1);
			Assert.Equal((200 - 60) / 2.0, a.Height, 1);
			Assert.Equal(20, b.Y, 1);
			Assert.Equal(200 - 60, b.Height, 1);
		});
	}
}
