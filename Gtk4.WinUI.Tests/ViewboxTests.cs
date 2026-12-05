using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Viewbox: the scale of the child by Stretch and StretchDirection, measured on the real widgets.</summary>
public class ViewboxTests : GtkTestBase
{
	static (Viewbox Box, Rectangle Child, LayoutHarness Host) Make(double childW, double childH, double boxW = 100,
		double boxH = 100, Stretch stretch = Stretch.Uniform, StretchDirection direction = StretchDirection.Both)
	{
		var child = new Rectangle { Width = childW, Height = childH };
		var box = new Viewbox { Child = child, Stretch = stretch, StretchDirection = direction };
		var host = new LayoutHarness(box, boxW, boxH);
		Assert.True(LayoutHarness.Pump(() => child.Peer.Widget.ComputeBounds(host.Window.Peer.Widget, out var b)
			&& b.Width > 0), "the child was not laid out");
		return (box, child, host);
	}

	[Fact]
	public void Uniform_scales_a_wide_child_down_to_the_width_and_centres_it()
	{
		Run(() =>
		{
			var (_, child, host) = Make(200, 100);
			using var h = host;
			var rect = host.Allocation(child);
			Assert.Equal(100, rect.Width, 1);
			Assert.Equal(50, rect.Height, 1);
			Assert.Equal(0, rect.X, 1);
			Assert.Equal(25, rect.Y, 1);
			// The layout size of the child is its own.
			Assert.Equal(200, child.Width);
		});
	}

	[Fact]
	public void Fill_scales_each_axis_independently()
	{
		Run(() =>
		{
			var (_, child, host) = Make(200, 50, stretch: Stretch.Fill);
			using var h = host;
			var rect = host.Allocation(child);
			Assert.Equal(100, rect.Width, 1);
			Assert.Equal(100, rect.Height, 1);
		});
	}

	[Fact]
	public void None_keeps_the_natural_size()
	{
		Run(() =>
		{
			var (_, child, host) = Make(40, 30, stretch: Stretch.None);
			using var h = host;
			var rect = host.Allocation(child);
			Assert.Equal(40, rect.Width, 1);
			Assert.Equal(30, rect.Height, 1);
		});
	}

	[Fact]
	public void UniformToFill_uses_the_larger_scale()
	{
		Run(() =>
		{
			var (_, child, host) = Make(200, 100, stretch: Stretch.UniformToFill);
			using var h = host;
			var rect = host.Allocation(child);
			// Scale 1 (height 100 over 100): the child is not reduced, it overflows the width.
			Assert.Equal(200, rect.Width, 1);
			Assert.Equal(100, rect.Height, 1);
		});
	}

	[Fact]
	public void Uniform_scales_a_small_child_up()
	{
		Run(() =>
		{
			var (_, child, host) = Make(25, 50);
			using var h = host;
			var rect = host.Allocation(child);
			Assert.Equal(50, rect.Width, 1);
			Assert.Equal(100, rect.Height, 1);
			Assert.Equal(25, rect.X, 1);
		});
	}

	[Fact]
	public void UpOnly_does_not_scale_a_large_child_down()
	{
		Run(() =>
		{
			var (_, child, host) = Make(200, 100, direction: StretchDirection.UpOnly);
			using var h = host;
			Assert.Equal(200, host.Allocation(child).Width, 1);
		});
	}

	[Fact]
	public void DownOnly_does_not_scale_a_small_child_up()
	{
		Run(() =>
		{
			var (_, child, host) = Make(25, 50, direction: StretchDirection.DownOnly);
			using var h = host;
			Assert.Equal(25, host.Allocation(child).Width, 1);
			Assert.Equal(50, host.Allocation(child).Height, 1);
		});
	}

	[Fact]
	public void Changing_the_stretch_relays_the_child_out()
	{
		Run(() =>
		{
			var (box, child, host) = Make(200, 100);
			using var h = host;
			box.Stretch = Stretch.Fill;
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(host.Allocation(child).Height - 100) < 1),
				"the stretch change was not laid out");
		});
	}

	[Fact]
	public void DownOnly_in_an_unbounded_axis_takes_the_natural_size_of_its_child()
	{
		Run(() =>
		{
			var child = new Rectangle { Width = 80, Height = 40 };
			var box = new Viewbox { Child = child, StretchDirection = StretchDirection.DownOnly };
			var panel = new StackPanel { Orientation = Orientation.Horizontal };
			panel.Children.Add(box);
			var host = new LayoutHarness(panel, 300, 300);
			using var h = host;
			Assert.True(LayoutHarness.Pump(() => box.Peer.ActualWidth > 0), "no layout");
			Assert.Equal(80, host.Allocation(child).Width, 1);
			Assert.Equal(40, host.Allocation(child).Height, 1);
		});
	}

	[Fact]
	public void The_child_is_a_logical_child_and_can_be_replaced_or_removed()
	{
		Run(() =>
		{
			var first = new Rectangle { Width = 10, Height = 10 };
			var second = new Rectangle { Width = 20, Height = 20 };
			var box = new Viewbox { Child = first };
			Assert.Same(first, box.Child);
			Assert.Same(box, first.Parent);
			box.Child = second;
			Assert.Null(first.Parent);
			Assert.Same(box, second.Parent);
			box.Child = null!;
			Assert.Null(box.Child);
			Assert.Null(second.Parent);
		});
	}

	[Fact]
	public void The_defaults_are_Uniform_and_Both()
	{
		Run(() =>
		{
			var box = new Viewbox();
			Assert.Equal(Stretch.Uniform, box.Stretch);
			Assert.Equal(StretchDirection.Both, box.StretchDirection);
		});
	}
}
