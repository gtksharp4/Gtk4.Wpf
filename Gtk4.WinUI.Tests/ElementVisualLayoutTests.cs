using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The visual of an element reports the element's layout position (Offset) and size, as in WinUI.</summary>
public class ElementVisualLayoutTests : GtkTestBase
{
	static (Grid Host, Border Element) Make()
	{
		var host = new Grid();
		var element = new Border
		{
			Background = new SolidColorBrush(Color.FromArgb(255, 0, 90, 200)), Width = 40, Height = 50,
			Margin = new Thickness(20, 30, 0, 0),
			HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		};
		host.Children.Add(element);
		return (host, element);
	}

	[Fact]
	public void Offset_and_Size_of_the_element_visual_are_the_layout_position_and_size()
	{
		Run(() =>
		{
			var (host, element) = Make();
			using var harness = new LayoutHarness(host, 300, 200);
			var visual = ElementCompositionPreview.GetElementVisual(element);
			Assert.True(LayoutHarness.Pump(() => visual.Offset.X > 0), "the offset did not follow the layout");
			Assert.Equal(20, visual.Offset.X, 1);
			Assert.Equal(30, visual.Offset.Y, 1);
			Assert.Equal(40, visual.Size.X, 1);
			Assert.Equal(50, visual.Size.Y, 1);
		});
	}

	[Fact]
	public void Offset_follows_a_layout_change()
	{
		Run(() =>
		{
			var (host, element) = Make();
			using var harness = new LayoutHarness(host, 300, 200);
			var visual = ElementCompositionPreview.GetElementVisual(element);
			Assert.True(LayoutHarness.Pump(() => visual.Offset.X > 0));
			element.Margin = new Thickness(70, 10, 0, 0);
			Assert.True(LayoutHarness.Pump(() => visual.Offset.X > 60), "the offset did not follow the margin");
			Assert.Equal(70, visual.Offset.X, 1);
			Assert.Equal(10, visual.Offset.Y, 1);
			element.Width = 90;
			Assert.True(LayoutHarness.Pump(() => visual.Size.X > 80));
			Assert.Equal(90, visual.Size.X, 1);
		});
	}

	[Fact]
	public void Moving_the_visual_offset_moves_the_element_from_its_layout_position()
	{
		Run(() =>
		{
			var (host, element) = Make();
			using var harness = new LayoutHarness(host, 300, 200);
			var visual = ElementCompositionPreview.GetElementVisual(element);
			Assert.True(LayoutHarness.Pump(() => visual.Offset.X > 0));
			visual.Offset = new Vector3(visual.Offset.X + 15, visual.Offset.Y + 5, 0);
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(harness.Allocation(element).X - 35) < 0.5),
				"the element did not move with the offset");
			Assert.Equal(35, harness.Allocation(element).X, 1);
			Assert.Equal(35, harness.Allocation(element).Y, 1);
			// A pass of layout does not undo the move or double it.
			LayoutHarness.Pump(() => false, 400);
			Assert.Equal(35, visual.Offset.X, 1);
			Assert.Equal(35, visual.Offset.Y, 1);
			Assert.Equal(35, harness.Allocation(element).X, 1);
		});
	}
}
