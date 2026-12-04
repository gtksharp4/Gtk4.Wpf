using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Xunit;
using Windows.UI;

namespace Gtk4.WinUI.Tests;

/// <summary>RelativePanel places children by the attached properties; positions are the real GTK allocations.</summary>
public class RelativePanelTests : GtkTestBase
{
	static Border Box(double width, double height, string name = "") => new Border
	{
		Background = new SolidColorBrush(Color.FromArgb(255, 200, 0, 0)),
		Width = width, Height = height, Name = name,
		HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
	};

	static void AssertRect(Rect r, double x, double y, double w, double h)
	{
		Assert.Equal(x, r.X, 1);
		Assert.Equal(y, r.Y, 1);
		Assert.Equal(w, r.Width, 1);
		Assert.Equal(h, r.Height, 1);
	}

	[Fact]
	public void Attached_properties_default_to_nothing_and_round_trip()
	{
		Run(() =>
		{
			var box = Box(10, 10);
			Assert.Null(RelativePanel.GetRightOf(box));
			Assert.False(RelativePanel.GetAlignRightWithPanel(box));
			var other = Box(5, 5);
			RelativePanel.SetRightOf(box, other);
			RelativePanel.SetBelow(box, "other");
			RelativePanel.SetAlignBottomWithPanel(box, true);
			Assert.Same(other, RelativePanel.GetRightOf(box));
			Assert.Equal("other", RelativePanel.GetBelow(box));
			Assert.True(RelativePanel.GetAlignBottomWithPanel(box));
		});
	}

	[Fact]
	public void An_unconstrained_child_sits_at_the_top_left()
	{
		Run(() =>
		{
			var a = Box(40, 20);
			var panel = new RelativePanel();
			panel.Children.Add(a);
			using var harness = new LayoutHarness(panel, 300, 200);
			AssertRect(harness.Allocation(a), 0, 0, 40, 20);
		});
	}

	[Fact]
	public void RightOf_and_Below_follow_the_named_sibling_and_the_sibling_object()
	{
		Run(() =>
		{
			var a = Box(40, 20, "a");
			var b = Box(30, 10);
			var c = Box(10, 10);
			RelativePanel.SetRightOf(b, "a");
			RelativePanel.SetBelow(c, b);
			RelativePanel.SetAlignLeftWith(c, a);
			var panel = new RelativePanel();
			panel.Children.Add(c);
			panel.Children.Add(b);
			panel.Children.Add(a);
			using var harness = new LayoutHarness(panel, 300, 200);
			AssertRect(harness.Allocation(a), 0, 0, 40, 20);
			AssertRect(harness.Allocation(b), 40, 0, 30, 10);
			AssertRect(harness.Allocation(c), 0, 10, 10, 10);
		});
	}

	[Fact]
	public void LeftOf_and_Above_end_at_the_edge_of_the_sibling()
	{
		Run(() =>
		{
			var a = Box(40, 20, "a");
			var b = Box(30, 10);
			var c = Box(10, 5);
			RelativePanel.SetAlignRightWithPanel(a, true);
			RelativePanel.SetAlignBottomWithPanel(a, true);
			RelativePanel.SetLeftOf(b, "a");
			RelativePanel.SetAlignTopWith(b, a);
			RelativePanel.SetAbove(c, "a");
			RelativePanel.SetAlignRightWith(c, a);
			var panel = new RelativePanel();
			panel.Children.Add(a);
			panel.Children.Add(b);
			panel.Children.Add(c);
			using var harness = new LayoutHarness(panel, 300, 200);
			AssertRect(harness.Allocation(a), 260, 180, 40, 20);
			AssertRect(harness.Allocation(b), 230, 180, 30, 10);
			AssertRect(harness.Allocation(c), 290, 175, 10, 5);
		});
	}

	[Fact]
	public void Panel_alignment_pins_children_to_the_panel_edges_and_centre()
	{
		Run(() =>
		{
			var right = Box(50, 20);
			var bottom = Box(50, 20);
			var centre = Box(60, 40);
			RelativePanel.SetAlignRightWithPanel(right, true);
			RelativePanel.SetAlignBottomWithPanel(bottom, true);
			RelativePanel.SetAlignHorizontalCenterWithPanel(centre, true);
			RelativePanel.SetAlignVerticalCenterWithPanel(centre, true);
			var panel = new RelativePanel();
			panel.Children.Add(right);
			panel.Children.Add(bottom);
			panel.Children.Add(centre);
			using var harness = new LayoutHarness(panel, 300, 200);
			AssertRect(harness.Allocation(right), 250, 0, 50, 20);
			AssertRect(harness.Allocation(bottom), 0, 180, 50, 20);
			AssertRect(harness.Allocation(centre), 120, 80, 60, 40);
		});
	}

	[Fact]
	public void A_child_with_two_edges_is_stretched_between_them()
	{
		Run(() =>
		{
			var a = Box(50, 20, "a");
			var stretched = new Border
			{
				Background = new SolidColorBrush(Color.FromArgb(255, 0, 0, 200)), Height = 10,
				VerticalAlignment = VerticalAlignment.Top,
			};
			RelativePanel.SetRightOf(stretched, "a");
			RelativePanel.SetAlignRightWithPanel(stretched, true);
			RelativePanel.SetBelow(stretched, a);
			var panel = new RelativePanel();
			panel.Children.Add(a);
			panel.Children.Add(stretched);
			using var harness = new LayoutHarness(panel, 300, 200);
			AssertRect(harness.Allocation(stretched), 50, 20, 250, 10);
		});
	}

	[Fact]
	public void Centre_with_a_sibling_centres_on_it()
	{
		Run(() =>
		{
			var a = Box(100, 20, "a");
			var b = Box(40, 10);
			RelativePanel.SetBelow(b, a);
			RelativePanel.SetAlignHorizontalCenterWith(b, "a");
			var panel = new RelativePanel();
			panel.Children.Add(a);
			panel.Children.Add(b);
			using var harness = new LayoutHarness(panel, 300, 200);
			AssertRect(harness.Allocation(b), 30, 20, 40, 10);
		});
	}

	[Fact]
	public void Padding_and_child_margins_inset_the_layout()
	{
		Run(() =>
		{
			var a = Box(40, 20, "a");
			a.Margin = new Thickness(3, 4, 5, 6);
			var b = Box(10, 10);
			RelativePanel.SetRightOf(b, a);
			var panel = new RelativePanel { Padding = new Thickness(10, 20, 0, 0) };
			panel.Children.Add(a);
			panel.Children.Add(b);
			using var harness = new LayoutHarness(panel, 300, 200);
			AssertRect(harness.Allocation(a), 13, 24, 40, 20);
			// RightOf the margin box of a: 10 + 3 + 40 + 5.
			AssertRect(harness.Allocation(b), 58, 20, 10, 10);
		});
	}

	[Fact]
	public void The_desired_size_is_the_extent_of_the_children_plus_padding()
	{
		Run(() =>
		{
			var a = Box(40, 20, "a");
			var b = Box(30, 50);
			RelativePanel.SetRightOf(b, a);
			var panel = new RelativePanel { Padding = new Thickness(2, 3, 4, 5) };
			panel.Children.Add(a);
			panel.Children.Add(b);
			panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			Assert.Equal(2 + 40 + 30 + 4, panel.DesiredSize.Width, 1);
			Assert.Equal(3 + 50 + 5, panel.DesiredSize.Height, 1);
		});
	}

	[Fact]
	public void A_circular_dependency_throws_from_layout()
	{
		Run(() =>
		{
			var a = Box(10, 10, "a");
			var b = Box(10, 10, "b");
			RelativePanel.SetRightOf(a, "b");
			RelativePanel.SetRightOf(b, "a");
			var panel = new RelativePanel();
			panel.Children.Add(a);
			panel.Children.Add(b);
			Assert.Throws<InvalidOperationException>(
				() => panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)));
		});
	}

	[Fact]
	public void Changing_an_attached_property_moves_the_child()
	{
		Run(() =>
		{
			var a = Box(40, 20, "a");
			var b = Box(10, 10);
			var panel = new RelativePanel();
			panel.Children.Add(a);
			panel.Children.Add(b);
			using var harness = new LayoutHarness(panel, 300, 200);
			AssertRect(harness.Allocation(b), 0, 0, 10, 10);
			RelativePanel.SetBelow(b, a);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(harness.Allocation(b).Y - 20) < 0.5));
			RelativePanel.SetBelow(b, null!);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(harness.Allocation(b).Y) < 0.5));
		});
	}

	[Fact]
	public void Text_children_take_their_natural_size_from_GTK()
	{
		Run(() =>
		{
			var text = new TextBlock { Text = "Hello relative world", HorizontalAlignment = HorizontalAlignment.Left };
			var below = Box(10, 10);
			RelativePanel.SetBelow(below, text);
			var panel = new RelativePanel();
			panel.Children.Add(text);
			panel.Children.Add(below);
			using var harness = new LayoutHarness(panel, 300, 200);
			var t = harness.Allocation(text);
			Assert.True(t.Width > 40 && t.Height > 8, $"text allocated {t}");
			Assert.Equal(t.Height, harness.Allocation(below).Y, 1);
		});
	}
}
