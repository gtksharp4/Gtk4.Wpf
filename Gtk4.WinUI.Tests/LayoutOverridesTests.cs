using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Xunit;
using Windows.UI;

namespace Gtk4.WinUI.Tests;

/// <summary>A Panel subclass that overrides MeasureOverride and ArrangeOverride drives its children's layout.</summary>
public class LayoutOverridesTests : GtkTestBase
{
	/// <summary>Lays the children out in a row, each one on a fixed-pitch slot and with a fixed row height.</summary>
	sealed class PitchPanel : Panel
	{
		public double Pitch { get; set; } = 50;

		public Size LastAvailable;

		public Size LastFinal;

		protected override Size MeasureOverride(Size availableSize)
		{
			LastAvailable = availableSize;
			double height = 0;
			foreach (UIElement child in Children)
			{
				child.Measure(new Size(Pitch, availableSize.Height));
				height = System.Math.Max(height, child.DesiredSize.Height);
			}
			return new Size(Pitch * Children.Count, height);
		}

		protected override Size ArrangeOverride(Size finalSize)
		{
			LastFinal = finalSize;
			double x = 0;
			foreach (UIElement child in Children)
			{
				child.Arrange(new Rect(x, 0, Pitch, finalSize.Height));
				x += Pitch;
			}
			return finalSize;
		}
	}

	static Border Box(double width, double height) => new Border
	{
		Background = new SolidColorBrush(Color.FromArgb(255, 200, 0, 0)),
		Width = width, Height = height,
		HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
	};

	[Fact]
	public void A_custom_panel_places_and_sizes_its_children_through_the_overrides()
	{
		Run(() =>
		{
			var a = Box(20, 30);
			var b = Box(20, 10);
			var panel = new PitchPanel { HorizontalAlignment = HorizontalAlignment.Left };
			panel.Children.Add(a);
			panel.Children.Add(b);
			using var harness = new LayoutHarness(panel, 300, 200);
			var ra = harness.Allocation(a);
			var rb = harness.Allocation(b);
			Assert.Equal(0, ra.X, 1);
			Assert.Equal(50, rb.X, 1);
			Assert.Equal(20, ra.Width, 1);
			Assert.Equal(30, ra.Height, 1);
			Assert.True(panel.LastAvailable.Width > 0);
			Assert.True(panel.LastFinal.Width > 0);
		});
	}

	[Fact]
	public void A_custom_panel_reports_the_desired_size_of_its_measure()
	{
		Run(() =>
		{
			var panel = new PitchPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
			panel.Children.Add(Box(20, 30));
			panel.Children.Add(Box(20, 10));
			panel.Children.Add(Box(20, 10));
			var holder = new Grid();
			holder.Children.Add(panel);
			using var harness = new LayoutHarness(holder, 400, 200);
			Assert.Equal(150, panel.ActualWidth, 1);
			Assert.Equal(30, panel.ActualHeight, 1);
		});
	}

	[Fact]
	public void Changing_a_property_and_calling_InvalidateMeasure_lays_the_children_out_again()
	{
		Run(() =>
		{
			var a = Box(20, 20);
			var b = Box(20, 20);
			var panel = new PitchPanel { HorizontalAlignment = HorizontalAlignment.Left };
			panel.Children.Add(a);
			panel.Children.Add(b);
			using var harness = new LayoutHarness(panel, 300, 200);
			Assert.Equal(50, harness.Allocation(b).X, 1);
			panel.Pitch = 80;
			panel.InvalidateMeasure();
			LayoutHarness.Pump(() => false, 200);
			Assert.Equal(80, harness.Allocation(b).X, 1);
		});
	}

	[Fact]
	public void A_child_added_later_is_laid_out()
	{
		Run(() =>
		{
			var panel = new PitchPanel { HorizontalAlignment = HorizontalAlignment.Left };
			panel.Children.Add(Box(20, 20));
			using var harness = new LayoutHarness(panel, 300, 200);
			var late = Box(20, 20);
			panel.Children.Add(late);
			LayoutHarness.Pump(() => false, 200);
			Assert.Equal(50, harness.Allocation(late).X, 1);
		});
	}

	[Fact]
	public void The_base_overrides_return_an_empty_size_and_the_final_size()
	{
		Run(() =>
		{
			var panel = new Panel2();
			Assert.Equal(default, panel.CallMeasure(new Size(10, 10)));
			Assert.Equal(new Size(7, 9), panel.CallArrange(new Size(7, 9)));
		});
	}

	sealed class Panel2 : Panel
	{
		public Size CallMeasure(Size s) => MeasureOverride(s);

		public Size CallArrange(Size s) => ArrangeOverride(s);
	}

	sealed class OverridingGrid : Grid
	{
		public int Calls;

		protected override Size MeasureOverride(Size availableSize)
		{
			Calls++;
			return base.MeasureOverride(availableSize);
		}

		protected override Size ArrangeOverride(Size finalSize)
		{
			Calls++;
			return base.ArrangeOverride(finalSize);
		}
	}

	[Fact]
	public void The_overrides_of_a_Grid_subclass_are_not_called_and_the_Grid_lays_its_children_out()
	{
		Run(() =>
		{
			var grid = new OverridingGrid { HorizontalAlignment = HorizontalAlignment.Left };
			var child = Box(20, 20);
			grid.Children.Add(child);
			using var harness = new LayoutHarness(grid, 300, 200);
			Assert.Equal(0, grid.Calls);
			Assert.Equal(20, harness.Allocation(child).Width, 1);
		});
	}
}
