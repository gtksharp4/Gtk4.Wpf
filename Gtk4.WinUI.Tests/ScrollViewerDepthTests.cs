using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>ScrollViewer: offsets, clamping, scroll bar visibility, ViewChanged and the Scroll pattern.</summary>
public class ScrollViewerDepthTests : GtkTestBase
{
	static (ScrollViewer Viewer, LayoutHarness Host) Tall(double content = 300, double size = 100)
	{
		var viewer = new ScrollViewer { Content = new Rectangle { Height = content } };
		var host = new LayoutHarness(viewer, size, size);
		Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight >= content), "no extent");
		return (viewer, host);
	}

	[Fact]
	public void ChangeView_with_null_offsets_keeps_the_other_axis()
	{
		Run(() =>
		{
			var (viewer, host) = Tall();
			using var h = host;
			viewer.ChangeView(null, 60, null, true);
			viewer.ChangeView(null, null, null, true);
			Assert.Equal(60, viewer.VerticalOffset);
			Assert.Equal(0, viewer.HorizontalOffset);
		});
	}

	[Fact]
	public void The_offset_is_clamped_to_the_scrollable_range_both_ways()
	{
		Run(() =>
		{
			var (viewer, host) = Tall();
			using var h = host;
			viewer.ScrollToVerticalOffset(9999);
			Assert.Equal(viewer.ScrollableHeight, viewer.VerticalOffset);
			viewer.ScrollToVerticalOffset(-50);
			Assert.Equal(0, viewer.VerticalOffset);
		});
	}

	[Fact]
	public void Content_that_fits_shows_no_scroll_bar_and_has_no_scrollable_range()
	{
		Run(() =>
		{
			var (viewer, host) = Tall(content: 50);
			viewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
			using var h = host;
			Assert.Equal(0, viewer.ScrollableHeight);
			Assert.Equal(Visibility.Collapsed, viewer.ComputedVerticalScrollBarVisibility);
			viewer.ScrollToVerticalOffset(20);
			Assert.Equal(0, viewer.VerticalOffset);
		});
	}

	[Fact]
	public void Growing_the_content_extends_the_scrollable_range()
	{
		Run(() =>
		{
			var (viewer, host) = Tall();
			using var h = host;
			((Rectangle)viewer.Content).Height = 500;
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight == 500), "extent did not grow");
			Assert.Equal(400, viewer.ScrollableHeight);
		});
	}

	[Fact]
	public void The_offset_is_reclamped_when_the_content_shrinks_below_it()
	{
		Run(() =>
		{
			var (viewer, host) = Tall();
			using var h = host;
			viewer.ScrollToVerticalOffset(200);
			((Rectangle)viewer.Content).Height = 150;
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight == 150), "extent did not shrink");
			Assert.True(LayoutHarness.Pump(() => viewer.VerticalOffset <= 50));
		});
	}

	[Fact]
	public void A_disabled_vertical_mode_keeps_the_offset_at_zero()
	{
		Run(() =>
		{
			var (viewer, host) = Tall();
			using var h = host;
			viewer.VerticalScrollMode = ScrollMode.Disabled;
			viewer.ScrollToVerticalOffset(50);
			Assert.Equal(0, viewer.VerticalOffset);
			Assert.Equal(0, viewer.ScrollableHeight);
		});
	}

	[Fact]
	public void A_hidden_scroll_bar_still_scrolls_programmatically()
	{
		Run(() =>
		{
			var (viewer, host) = Tall();
			using var h = host;
			viewer.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
			viewer.ScrollToVerticalOffset(40);
			Assert.Equal(40, viewer.VerticalOffset);
		});
	}

	[Fact]
	public void ChangeView_raises_ViewChanged_once_for_a_changed_offset_and_not_for_a_same_one()
	{
		Run(() =>
		{
			var (viewer, host) = Tall();
			using var h = host;
			var count = 0;
			viewer.ViewChanged += (s, e) => count++;
			viewer.ChangeView(null, 30, null, true);
			Assert.True(LayoutHarness.Pump(() => count >= 1));
			LayoutHarness.Pump(() => false, 300);
			var seen = count;
			viewer.ChangeView(null, 30, null, true);
			LayoutHarness.Pump(() => false, 200);
			Assert.Equal(seen, count);
		});
	}

	[Fact]
	public void ChangeView_returns_true_when_the_offsets_are_reachable()
	{
		Run(() =>
		{
			var (viewer, host) = Tall();
			using var h = host;
			Assert.True(viewer.ChangeView(null, 10, null));
			Assert.True(viewer.ChangeView(0, null, null, true));
		});
	}

	[Fact]
	public void Horizontal_content_wider_than_the_viewport_scrolls_when_horizontal_scrolling_is_Auto()
	{
		Run(() =>
		{
			var viewer = new ScrollViewer
			{
				HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
				Content = new Rectangle { Width = 400, Height = 20 },
			};
			using var h = new LayoutHarness(viewer, 100, 100);
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentWidth == 400), "no extent");
			Assert.Equal(300, viewer.ScrollableWidth);
			viewer.ScrollToHorizontalOffset(120);
			Assert.Equal(120, viewer.HorizontalOffset);
			Assert.Equal(Visibility.Visible, viewer.ComputedHorizontalScrollBarVisibility);
		});
	}

	[Fact]
	public void The_Scroll_pattern_reports_the_percent_and_scrolls()
	{
		Run(() =>
		{
			var (viewer, host) = Tall();
			using var h = host;
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(viewer);
			var scroll = (IScrollProvider)peer.GetPattern(PatternInterface.Scroll)!;
			Assert.True(scroll.VerticallyScrollable);
			Assert.Equal(0, scroll.VerticalScrollPercent, 1);
			scroll.SetScrollPercent(-1, 50);
			Assert.Equal(100, viewer.VerticalOffset, 1);
			Assert.Equal(50, scroll.VerticalScrollPercent, 1);
			Assert.InRange(scroll.VerticalViewSize, 33, 34);
		});
	}

}
