using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The attached options, metric identifiers, direct-manipulation events and headers of ScrollViewer.</summary>
public class ScrollViewerMembersTests : GtkTestBase
{
	static (ScrollViewer Viewer, LayoutHarness Host) Show(UIElement content, double width = 200, double height = 100,
		Action<ScrollViewer>? setup = null)
	{
		var viewer = new ScrollViewer
		{
			Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
		};
		setup?.Invoke(viewer);
		var host = new LayoutHarness(viewer, width, height);
		return (viewer, host);
	}

	static Rectangle Block(double width, double height) => new Rectangle { Width = width, Height = height };

	[Fact]
	public void The_attached_options_have_the_WinUI_defaults_and_round_trip()
	{
		Run(() =>
		{
			var v = new ScrollViewer();
			Assert.True(v.BringIntoViewOnFocusChange);
			Assert.False(v.CanContentRenderOutsideBounds);
			Assert.False(v.IsDeferredScrollingEnabled);
			Assert.True(v.IsHorizontalRailEnabled);
			Assert.True(v.IsVerticalRailEnabled);
			Assert.True(v.IsHorizontalScrollChainingEnabled);
			Assert.True(v.IsVerticalScrollChainingEnabled);
			Assert.True(v.IsScrollInertiaEnabled);
			Assert.False(v.ReduceViewportForCoreInputViewOcclusions);
			ScrollViewer.SetIsVerticalRailEnabled(v, false);
			ScrollViewer.SetCanContentRenderOutsideBounds(v, true);
			ScrollViewer.SetIsDeferredScrollingEnabled(v, true);
			ScrollViewer.SetBringIntoViewOnFocusChange(v, false);
			Assert.False(ScrollViewer.GetIsVerticalRailEnabled(v));
			Assert.True(v.CanContentRenderOutsideBounds);
			Assert.True(ScrollViewer.GetIsDeferredScrollingEnabled(v));
			Assert.False(v.BringIntoViewOnFocusChange);
			// Attached: another element can carry them.
			var other = new Border();
			ScrollViewer.SetIsHorizontalScrollChainingEnabled(other, false);
			Assert.False(ScrollViewer.GetIsHorizontalScrollChainingEnabled(other));
			Assert.Throws<ArgumentNullException>(() => ScrollViewer.GetIsScrollInertiaEnabled(null!));
		});
	}

	[Fact]
	public void The_metric_identifiers_follow_the_scroll_state()
	{
		Run(() =>
		{
			var (viewer, host) = Show(Block(500, 400));
			using var h = host;
			Assert.True(LayoutHarness.Pump(() => (double)viewer.GetValue(ScrollViewer.ExtentHeightProperty) >= 400),
				"no extent");
			Assert.Equal(viewer.ExtentWidth, viewer.GetValue(ScrollViewer.ExtentWidthProperty));
			Assert.Equal(viewer.ViewportHeight, viewer.GetValue(ScrollViewer.ViewportHeightProperty));
			Assert.Equal(viewer.ScrollableWidth, viewer.GetValue(ScrollViewer.ScrollableWidthProperty));
			Assert.Equal(viewer.ScrollableHeight, viewer.GetValue(ScrollViewer.ScrollableHeightProperty));
			viewer.ScrollToVerticalOffset(50);
			viewer.ScrollToHorizontalOffset(30);
			Assert.Equal(50.0, viewer.GetValue(ScrollViewer.VerticalOffsetProperty));
			Assert.Equal(30.0, viewer.GetValue(ScrollViewer.HorizontalOffsetProperty));
			Assert.Equal(Visibility.Visible, viewer.GetValue(ScrollViewer.ComputedVerticalScrollBarVisibilityProperty));
			Assert.Equal(Visibility.Visible, viewer.GetValue(ScrollViewer.ComputedHorizontalScrollBarVisibilityProperty));
		});
	}

	[Fact]
	public void A_binding_to_a_metric_identifier_sees_the_offset()
	{
		Run(() =>
		{
			var (viewer, host) = Show(Block(200, 600));
			using var h = host;
			var target = new Border();
			target.SetBinding(FrameworkElement.TagProperty, new Microsoft.UI.Xaml.Data.Binding
			{
				Source = viewer, Path = new PropertyPath("VerticalOffset"),
			});
			viewer.ScrollToVerticalOffset(70);
			Assert.Equal(70.0, Convert.ToDouble(target.Tag));
		});
	}

	[Fact]
	public void DirectManipulation_events_surround_a_programmatic_scroll()
	{
		Run(() =>
		{
			var (viewer, host) = Show(Block(200, 600));
			using var h = host;
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight >= 600), "no extent");
			var log = new List<string>();
			viewer.DirectManipulationStarted += (s, e) => log.Add("started");
			viewer.DirectManipulationCompleted += (s, e) => log.Add("completed");
			viewer.ScrollToVerticalOffset(40);
			viewer.ScrollToVerticalOffset(80);
			Assert.Equal(new[] { "started" }, log);
			Assert.True(LayoutHarness.Pump(() => log.Count == 2), "never completed");
			Assert.Equal(new[] { "started", "completed" }, log);
			viewer.ScrollToVerticalOffset(10);
			Assert.Equal(3, log.Count);
		});
	}

	[Fact]
	public void A_focus_change_scrolls_the_focused_element_into_view_unless_turned_off()
	{
		Run(() =>
		{
			var stack = new StackPanel();
			var buttons = new List<Button>();
			for (int i = 0; i < 12; i++)
			{
				var b = new Button { Content = "B" + i, Height = 40 };
				buttons.Add(b);
				stack.Children.Add(b);
			}
			var (viewer, host) = Show(stack, 200, 100);
			using var h = host;
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight >= 400), "no extent");
			viewer.BringIntoViewOnFocusChange = false;
			buttons[9].Focus(FocusState.Programmatic);
			LayoutHarness.Pump(() => viewer.VerticalOffset > 0, 600);
			Assert.Equal(0, viewer.VerticalOffset);
			viewer.BringIntoViewOnFocusChange = true;
			buttons[10].Focus(FocusState.Programmatic);
			Assert.True(LayoutHarness.Pump(() => viewer.VerticalOffset > 0), "not scrolled to the focused button");
			// The allocation does not include the scroll offset.
			var shown = h.Allocation(buttons[10]);
			double top = shown.Top - viewer.VerticalOffset;
			Assert.True(top >= -1 && top + shown.Height <= 101, $"the button is at {top}");
		});
	}

	[Fact]
	public void BringIntoView_measures_below_a_top_header_not_from_the_wrapper()
	{
		Run(() =>
		{
			var (viewer, buttons, h) = ShowButtons(top: 20);
			using var _ = h;
			// Content y 80..120, viewport 80 (100 minus the header): the minimal scroll is 40.
			buttons[2].Focus(FocusState.Programmatic);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(viewer.VerticalOffset - 40) < 1),
				$"offset {viewer.VerticalOffset}");
		});
	}

	[Fact]
	public void BringIntoView_scrolls_back_for_a_target_under_the_top_header()
	{
		Run(() =>
		{
			var (viewer, buttons, h) = ShowButtons(top: 20);
			using var _ = h;
			viewer.ScrollToVerticalOffset(100);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(viewer.VerticalOffset - 100) < 1), "not scrolled");
			// Content y 80..120 is above the visible range that starts at 100.
			buttons[2].Focus(FocusState.Programmatic);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(viewer.VerticalOffset - 80) < 1),
				$"offset {viewer.VerticalOffset}");
		});
	}

	static (ScrollViewer Viewer, List<Button> Buttons, LayoutHarness Host) ShowButtons(double top)
	{
		var stack = new StackPanel();
		var buttons = new List<Button>();
		for (int i = 0; i < 12; i++)
		{
			var b = new Button { Content = "B" + i, Height = 40 };
			buttons.Add(b);
			stack.Children.Add(b);
		}
		var (viewer, host) = Show(stack, 200, 100, v => v.TopHeader = new Border { Height = top });
		Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight >= 400 && viewer.ViewportHeight < 90), "no extent");
		return (viewer, buttons, host);
	}
	[Fact]
	public void IsScrollInertiaEnabled_drives_the_kinetic_scrolling_of_the_window()
	{
		Run(() =>
		{
			var v = new ScrollViewer();
			var window = (Gtk.ScrolledWindow)v.Peer.Widget;
			Assert.True(window.KineticScrolling);
			v.IsScrollInertiaEnabled = false;
			Assert.False(window.KineticScrolling);
			v.IsScrollInertiaEnabled = true;
			Assert.True(window.KineticScrolling);
		});
	}

	[Fact]
	public void A_scroll_the_viewer_cannot_use_is_swallowed_only_when_chaining_is_off_on_a_scrollable_axis()
	{
		Run(() =>
		{
			var v = new ScrollViewer
			{
				HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			};
			Assert.False(v.SwallowsChainedScroll(0, 1));
			v.IsVerticalScrollChainingEnabled = false;
			Assert.True(v.SwallowsChainedScroll(0, 1));
			Assert.False(v.SwallowsChainedScroll(1, 0));
			v.IsHorizontalScrollChainingEnabled = false;
			Assert.True(v.SwallowsChainedScroll(1, 0));
			v.VerticalScrollMode = ScrollMode.Disabled;
			Assert.False(v.SwallowsChainedScroll(0, 1));
		});
	}

	static Microsoft.UI.Xaml.Media.SolidColorBrush Fill(byte r, byte g, byte b) =>
		new Microsoft.UI.Xaml.Media.SolidColorBrush(global::Windows.UI.Color.FromArgb(255, r, g, b));

	// A strip of a white lead and a coloured rest, along the axis.
	static StackPanel Strip(Orientation orientation, double lead, double length, byte r, byte g, byte b, double thickness)
	{
		var strip = new StackPanel { Orientation = orientation };
		var white = new Rectangle { Fill = Fill(255, 255, 255) };
		var rest = new Rectangle { Fill = Fill(r, g, b) };
		if (orientation == Orientation.Horizontal)
		{
			white.Width = lead; rest.Width = length - lead; white.Height = rest.Height = thickness;
		}
		else
		{
			white.Height = lead; rest.Height = length - lead; white.Width = rest.Width = thickness;
		}
		strip.Children.Add(white);
		strip.Children.Add(rest);
		return strip;
	}

	// The colour the window shows at (x, y) of the viewer, once it is rendered.
	static (byte R, byte G, byte B) At(LayoutHarness host, ScrollViewer viewer, int x, int y)
	{
		LayoutHarness.Pump(() => false, 50);
		var pixels = WidgetPixels.Capture(host.Window.Peer.Widget);
		Assert.True(viewer.Peer.Widget.ComputeBounds(host.Window.Peer.Widget, out var origin), "no bounds");
		var p = pixels.At((int)Math.Round(origin.X) + x, (int)Math.Round(origin.Y) + y);
		return (p.R, p.G, p.B);
	}

	static bool Is((byte R, byte G, byte B) c, byte r, byte g, byte b) =>
		Math.Abs(c.R - r) < 20 && Math.Abs(c.G - g) < 20 && Math.Abs(c.B - b) < 20;

	[Fact]
	public void The_headers_stay_in_place_while_the_content_scrolls()
	{
		Run(() =>
		{
			// Red top header with a white lead of 40, green left header with a white lead of 40, blue content with
			// a white 40x40 square in its corner, a yellow corner.
			var top = Strip(Orientation.Horizontal, 40, 600, 220, 0, 0, 20);
			var left = Strip(Orientation.Vertical, 40, 600, 0, 180, 0, 30);
			var corner = new Border { Width = 30, Height = 20, Background = Fill(230, 230, 0) };
			var content = new Grid { Width = 600, Height = 600, Background = Fill(0, 0, 220) };
			content.Children.Add(new Rectangle
			{
				Width = 40, Height = 40, Fill = Fill(255, 255, 255),
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			});
			var (viewer, host) = Show(content, 200, 150, v =>
			{
				v.TopHeader = top;
				v.LeftHeader = left;
				v.TopLeftHeader = corner;
				v.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
				v.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
			});
			using var h = host;
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight >= 600 && viewer.ViewportHeight < 140),
				"no extent");
			// The headers take their room from the viewport, not from the extent.
			Assert.Equal(600, viewer.ExtentHeight, 1);
			Assert.Equal(600, viewer.ExtentWidth, 1);
			Assert.Equal(130, viewer.ViewportHeight, 1);
			Assert.Equal(170, viewer.ViewportWidth, 1);
			Assert.True(LayoutHarness.Pump(() => Is(At(h, viewer, 10, 10), 230, 230, 0)), "corner");
			Assert.True(LayoutHarness.Pump(() => Is(At(h, viewer, 50, 10), 255, 255, 255)), "top header lead");
			Assert.True(LayoutHarness.Pump(() => Is(At(h, viewer, 10, 50), 255, 255, 255)), "left header lead");
			Assert.True(LayoutHarness.Pump(() => Is(At(h, viewer, 50, 50), 255, 255, 255)), "content square");
			Assert.True(LayoutHarness.Pump(() => Is(At(h, viewer, 100, 100), 0, 0, 220)), "content");
			viewer.ScrollToVerticalOffset(300);
			viewer.ScrollToHorizontalOffset(200);
			Assert.True(LayoutHarness.Pump(() => viewer.VerticalOffset == 300 && viewer.HorizontalOffset == 200));
			Assert.True(LayoutHarness.Pump(() => Is(At(h, viewer, 10, 10), 230, 230, 0)), "the corner stays");
			// Top header: only the horizontal scroll moves it (past the white lead), its row stays on screen.
			Assert.True(LayoutHarness.Pump(() => Is(At(h, viewer, 50, 10), 220, 0, 0)),
				"top header scrolled horizontally, kept vertically");
			// Left header: only the vertical scroll moves it, its column stays.
			Assert.True(LayoutHarness.Pump(() => Is(At(h, viewer, 10, 50), 0, 180, 0)),
				"left header scrolled vertically, kept horizontally");
			Assert.True(LayoutHarness.Pump(() => Is(At(h, viewer, 50, 50), 0, 0, 220)), "content scrolled both ways");
			Assert.Same(viewer, top.Parent);
			Assert.Same(viewer, corner.Parent);
		});
	}

	[Fact]
	public void Removing_a_header_gives_the_content_back_to_the_viewer()
	{
		Run(() =>
		{
			var top = new Border { Height = 20 };
			var content = Block(300, 300);
			var (viewer, host) = Show(content, 200, 100, v => v.TopHeader = top);
			using var h = host;
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight >= 300), $"no extent {viewer.ExtentHeight} {viewer.ViewportHeight}");
			Assert.Same(viewer, content.Parent);
			viewer.TopHeader = null!;
			Assert.Null(top.Parent);
			Assert.Same(viewer, content.Parent);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(h.Allocation(content).Y) < 1), "the content did not move up");
			Assert.Equal(100, viewer.ViewportHeight, 1);
			var next = Block(300, 50);
			viewer.Content = next;
			Assert.Same(viewer, next.Parent);
			Assert.Null(content.Parent);
		});
	}

	[Fact]
	public void InvalidateScrollInfo_refreshes_the_metrics()
	{
		Run(() =>
		{
			var block = Block(200, 300);
			var (viewer, host) = Show(block);
			using var h = host;
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight >= 300), "no extent");
			viewer.InvalidateScrollInfo();
			Assert.Equal(viewer.ExtentHeight, viewer.GetValue(ScrollViewer.ExtentHeightProperty));
		});
	}
}
