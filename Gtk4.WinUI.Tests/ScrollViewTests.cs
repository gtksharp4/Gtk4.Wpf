using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>ScrollView: orientation, offsets, programmatic scrolling, zoom, events and bring-into-view.</summary>
public class ScrollViewTests : GtkTestBase
{
	static (ScrollView View, Rectangle Content, LayoutHarness Host) Tall(double w = 50, double h = 300,
		double size = 100)
	{
		var content = new Rectangle { Width = w, Height = h };
		var view = new ScrollView { Content = content };
		var host = new LayoutHarness(view, size, size);
		Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= h), "no extent");
		return (view, content, host);
	}

	[Fact]
	public void The_defaults_are_those_of_the_real_control()
	{
		Run(() =>
		{
			var v = new ScrollView();
			Assert.Equal(ScrollingContentOrientation.Vertical, v.ContentOrientation);
			Assert.Equal(ScrollingScrollMode.Auto, v.HorizontalScrollMode);
			Assert.Equal(ScrollingScrollMode.Auto, v.VerticalScrollMode);
			Assert.Equal(ScrollingScrollBarVisibility.Auto, v.VerticalScrollBarVisibility);
			Assert.Equal(ScrollingZoomMode.Disabled, v.ZoomMode);
			Assert.Equal(1f, v.ZoomFactor);
			Assert.Equal(ScrollingInteractionState.Idle, v.State);
			Assert.Equal(ScrollingChainMode.Auto, v.VerticalScrollChainMode);
			Assert.Equal(ScrollingRailMode.Enabled, v.HorizontalScrollRailMode);
			Assert.Equal(ScrollingInputKinds.None, v.IgnoredInputKinds);
		});
	}

	[Fact]
	public void Extent_viewport_and_scrollable_range_follow_the_content()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			Assert.Equal(300, view.ExtentHeight);
			Assert.Equal(200, view.ScrollableHeight, 1);
			Assert.True(view.ViewportHeight <= 100 && view.ViewportHeight > 80);
			Assert.Equal(ScrollingScrollMode.Enabled, view.ComputedVerticalScrollMode);
			Assert.Equal(ScrollingScrollMode.Disabled, view.ComputedHorizontalScrollMode);
			Assert.Equal(Visibility.Visible, view.ComputedVerticalScrollBarVisibility);
		});
	}

	[Fact]
	public void ScrollTo_moves_the_view_clamps_it_and_returns_a_correlation_id()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			int id = view.ScrollTo(0, 60);
			Assert.True(id > 0);
			Assert.Equal(60, view.VerticalOffset);
			view.ScrollTo(0, 9999);
			Assert.Equal(view.ScrollableHeight, view.VerticalOffset);
			view.ScrollTo(0, -5, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
			Assert.Equal(0, view.VerticalOffset);
		});
	}

	[Fact]
	public void ScrollBy_adds_to_the_current_offset()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			view.ScrollBy(0, 30);
			view.ScrollBy(0, 20, new ScrollingScrollOptions(ScrollingAnimationMode.Enabled,
				ScrollingSnapPointsMode.Ignore));
			Assert.Equal(50, view.VerticalOffset);
		});
	}

	[Fact]
	public void ScrollCompleted_is_raised_after_the_call_with_the_correlation_id()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			var ids = new List<int>();
			view.ScrollCompleted += (s, e) => ids.Add(e.CorrelationId);
			int first = view.ScrollTo(0, 10);
			int second = view.ScrollBy(0, 10);
			Assert.NotEqual(first, second);
			Assert.Empty(ids);
			Assert.True(LayoutHarness.Pump(() => ids.Count == 2), "ScrollCompleted was not raised");
			Assert.Equal(new[] { first, second }, ids);
		});
	}

	[Fact]
	public void ViewChanged_is_raised_when_the_offset_changes()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			int raised = 0;
			view.ViewChanged += (s, e) => raised++;
			view.ScrollTo(0, 40);
			Assert.True(LayoutHarness.Pump(() => raised > 0), "ViewChanged was not raised");
		});
	}

	[Fact]
	public void ExtentChanged_is_raised_when_the_content_grows()
	{
		Run(() =>
		{
			var (view, content, host) = Tall();
			using var h = host;
			int raised = 0;
			view.ExtentChanged += (s, e) => raised++;
			content.Height = 500;
			Assert.True(LayoutHarness.Pump(() => raised > 0 && view.ExtentHeight == 500), "no ExtentChanged");
		});
	}

	[Fact]
	public void The_horizontal_axis_does_not_scroll_for_a_vertical_orientation()
	{
		Run(() =>
		{
			var (view, _, host) = Tall(w: 400);
			using var h = host;
			view.ScrollTo(50, 20);
			Assert.Equal(0, view.HorizontalOffset);
			Assert.Equal(20, view.VerticalOffset);
			Assert.Equal(0, view.ScrollableWidth);
		});
	}

	[Fact]
	public void Orientation_Both_scrolls_both_axes()
	{
		Run(() =>
		{
			var content = new Rectangle { Width = 400, Height = 400 };
			var view = new ScrollView { Content = content, ContentOrientation = ScrollingContentOrientation.Both };
			using var h = new LayoutHarness(view, 100, 100);
			Assert.True(LayoutHarness.Pump(() => view.ExtentWidth >= 400 && view.ExtentHeight >= 400));
			view.ScrollTo(70, 80);
			Assert.Equal(70, view.HorizontalOffset);
			Assert.Equal(80, view.VerticalOffset);
		});
	}

	[Fact]
	public void Orientation_Horizontal_scrolls_only_sideways()
	{
		Run(() =>
		{
			var content = new Rectangle { Width = 400, Height = 400 };
			var view = new ScrollView { Content = content, ContentOrientation = ScrollingContentOrientation.Horizontal };
			using var h = new LayoutHarness(view, 100, 100);
			Assert.True(LayoutHarness.Pump(() => view.ExtentWidth >= 400));
			view.ScrollTo(70, 80);
			Assert.Equal(70, view.HorizontalOffset);
			Assert.Equal(0, view.VerticalOffset);
		});
	}

	[Fact]
	public void Orientation_None_has_nothing_to_scroll()
	{
		Run(() =>
		{
			var view = new ScrollView { Content = new Rectangle { Width = 400, Height = 400 },
				ContentOrientation = ScrollingContentOrientation.None };
			using var h = new LayoutHarness(view, 100, 100);
			Assert.Equal(-1, view.ScrollTo(10, 10));
			Assert.Equal(ScrollingScrollMode.Disabled, view.ComputedHorizontalScrollMode);
			Assert.Equal(ScrollingScrollMode.Disabled, view.ComputedVerticalScrollMode);
		});
	}

	[Fact]
	public void A_disabled_scroll_mode_stops_that_axis()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			view.VerticalScrollMode = ScrollingScrollMode.Disabled;
			Assert.Equal(-1, view.ScrollTo(0, 30));
			Assert.Equal(0, view.VerticalOffset);
			Assert.Equal(ScrollingScrollMode.Disabled, view.ComputedVerticalScrollMode);
		});
	}

	[Fact]
	public void Auto_mode_is_disabled_while_the_content_fits()
	{
		Run(() =>
		{
			var (view, _, host) = Tall(h: 50);
			using var h = host;
			Assert.Equal(ScrollingScrollMode.Disabled, view.ComputedVerticalScrollMode);
			Assert.Equal(Visibility.Collapsed, view.ComputedVerticalScrollBarVisibility);
		});
	}

	[Fact]
	public void A_hidden_scroll_bar_still_scrolls()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			view.VerticalScrollBarVisibility = ScrollingScrollBarVisibility.Hidden;
			Assert.Equal(Visibility.Collapsed, view.ComputedVerticalScrollBarVisibility);
			view.ScrollTo(0, 25);
			Assert.Equal(25, view.VerticalOffset);
		});
	}

	[Fact]
	public void AddScrollVelocity_scrolls_by_the_distance_of_the_flick()
	{
		Run(() =>
		{
			var (view, _, host) = Tall(h: 2000);
			using var h = host;
			// 60 px/s * (1/60) / (1 - 0.5) = 2 px.
			int id = view.AddScrollVelocity(new Vector2(0, 60), new Vector2(0.5f, 0.5f));
			Assert.True(id > 0);
			Assert.Equal(2, view.VerticalOffset, 1);
		});
	}

	[Fact]
	public void ZoomTo_scales_the_extent_and_raises_ZoomCompleted()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			var done = new List<int>();
			view.ZoomCompleted += (s, e) => done.Add(e.CorrelationId);
			int id = view.ZoomTo(2f, null);
			Assert.True(id > 0);
			Assert.Equal(2f, view.ZoomFactor);
			Assert.True(LayoutHarness.Pump(() => done.Count == 1 && view.ExtentHeight >= 600),
				"the zoom did not complete");
			Assert.Equal(id, done[0]);
			Assert.Equal(600, view.ExtentHeight, 1);
		});
	}

	[Fact]
	public void ZoomTo_is_clamped_to_the_zoom_range_and_a_repeat_is_a_no_op()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			view.MaxZoomFactor = 3;
			Assert.True(view.ZoomTo(8f, null) > 0);
			Assert.Equal(3f, view.ZoomFactor);
			Assert.Equal(-1, view.ZoomTo(3f, null));
			view.MinZoomFactor = 0.5;
			view.ZoomTo(0.1f, null);
			Assert.Equal(0.5f, view.ZoomFactor);
		});
	}

	[Fact]
	public void Two_zooms_before_layout_compose_and_both_complete()
	{
		Run(() =>
		{
			var (view, _, host) = Tall(h: 1000);
			using var h = host;
			var done = new List<int>();
			view.ZoomCompleted += (s, e) => done.Add(e.CorrelationId);
			view.ScrollTo(0, 100);
			var centre = new Vector2(0, 50);
			int a = view.ZoomBy(1f, centre);
			int b = view.ZoomBy(1f, centre);
			Assert.True(LayoutHarness.Pump(() => done.Count == 2 && System.Math.Abs(view.VerticalOffset - 400) < 1),
				"offset " + view.VerticalOffset + ", completed " + done.Count);
			Assert.Equal(new[] { a, b }, done);
		});
	}

	[Fact]
	public void ScrollTo_after_a_pending_zoom_wins()
	{
		Run(() =>
		{
			var (view, _, host) = Tall(h: 1000);
			using var h = host;
			var done = new List<int>();
			view.ZoomCompleted += (s, e) => done.Add(e.CorrelationId);
			view.ZoomTo(2f, new Vector2(0, 50));
			view.ScrollTo(0, 30);
			Assert.True(LayoutHarness.Pump(() => done.Count == 1 && view.ExtentHeight >= 2000), "no zoom");
			Assert.Equal(30, view.VerticalOffset, 1);
		});
	}

	[Fact]
	public void One_zoom_raises_ViewChanged_and_ExtentChanged_once()
	{
		Run(() =>
		{
			var content = new Rectangle { Width = 300, Height = 300 };
			var view = new ScrollView { Content = content, ContentOrientation = ScrollingContentOrientation.Both };
			using var host = new LayoutHarness(view, 100, 100);
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 300 && view.ExtentWidth >= 300));
			int extents = 0, views = 0, done = 0;
			view.ZoomCompleted += (s, e) => done++;
			LayoutHarness.Pump(() => false, 300);
			view.ExtentChanged += (s, e) => extents++;
			view.ViewChanged += (s, e) => views++;
			view.ZoomTo(2f, new Vector2(50, 50));
			Assert.True(LayoutHarness.Pump(() => done == 1 && view.ExtentHeight >= 600));
			LayoutHarness.Pump(() => false, 300);
			Assert.Equal(1, extents);
			Assert.Equal(1, views);
		});
	}

	[Fact]
	public void Computed_properties_are_dependency_properties_that_follow_the_content()
	{
		Run(() =>
		{
			var content = new Rectangle { Width = 50, Height = 40 };
			var view = new ScrollView { Content = content };
			using var host = new LayoutHarness(view, 100, 100);
			Assert.True(LayoutHarness.Pump(() => view.ViewportHeight > 0));
			int changes = 0;
			view.RegisterPropertyChangedCallback(ScrollView.ComputedVerticalScrollModeProperty, (_, _) => changes++);
			Assert.Equal(ScrollingScrollMode.Disabled, view.GetValue(ScrollView.ComputedVerticalScrollModeProperty));
			content.Height = 500;
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 500), "no extent");
			Assert.Equal(ScrollingScrollMode.Enabled, view.GetValue(ScrollView.ComputedVerticalScrollModeProperty));
			Assert.Equal(Visibility.Visible,
				view.GetValue(ScrollView.ComputedVerticalScrollBarVisibilityProperty));
			Assert.True(changes > 0, "the change callback was not raised");
		});
	}

	[Fact]
	public void ZoomTo_keeps_the_centre_point_in_place()
	{
		Run(() =>
		{
			var (view, _, host) = Tall(h: 1000);
			using var h = host;
			view.ScrollTo(0, 100);
			var centre = new Vector2(0, 50);
			view.ZoomBy(1f, centre);
			Assert.Equal(2f, view.ZoomFactor);
			// The content point at viewport y 50 was (100 + 50) / 1; at zoom 2 it is at 300, so the offset is 250.
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(view.VerticalOffset - 250) < 1), "offset " +
				view.VerticalOffset);
		});
	}

	[Fact]
	public void Zoomed_content_keeps_its_layout_size_and_draws_scaled()
	{
		Run(() =>
		{
			var (view, content, host) = Tall(w: 40, h: 60);
			using var h = host;
			view.ZoomTo(2f, null);
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(host.Allocation(content).Height - 120) < 1),
				"the content was not drawn scaled");
			Assert.Equal(80, host.Allocation(content).Width, 1);
			Assert.Equal(60, content.Height);
		});
	}

	[Fact]
	public void Bring_into_view_scrolls_and_BringingIntoView_can_cancel()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			for (int i = 0; i < 10; i++)
				panel.Children.Add(new Rectangle { Width = 50, Height = 50 });
			var target = (UIElement)panel.Children[8];
			var view = new ScrollView { Content = panel };
			using var h = new LayoutHarness(view, 100, 100);
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 500));
			bool cancel = true;
			ScrollingBringingIntoViewEventArgs? seen = null;
			view.BringingIntoView += (s, e) =>
			{
				seen = e;
				e.Cancel = cancel;
			};
			target.StartBringIntoView();
			Assert.NotNull(seen);
			Assert.True(seen!.TargetVerticalOffset > 0);
			Assert.Equal(0, view.VerticalOffset);
			cancel = false;
			target.StartBringIntoView();
			Assert.True(view.VerticalOffset > 0);
		});
	}

	[Fact]
	public void Content_is_a_logical_child_and_can_be_replaced()
	{
		Run(() =>
		{
			var first = new Rectangle { Height = 10 };
			var second = new Rectangle { Height = 10 };
			var view = new ScrollView { Content = first };
			Assert.Same(view, first.Parent);
			view.Content = second;
			Assert.Null(first.Parent);
			Assert.Same(view, second.Parent);
			view.Content = null!;
			Assert.Null(second.Parent);
		});
	}

	[Fact]
	public void Content_replaced_after_a_zoom_is_shown_zoomed()
	{
		Run(() =>
		{
			var (view, _, host) = Tall();
			using var h = host;
			view.ZoomTo(2f, null);
			var replacement = new Rectangle { Width = 20, Height = 250 };
			view.Content = replacement;
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(view.ExtentHeight - 500) < 1), "extent " +
				view.ExtentHeight);
		});
	}

	[Fact]
	public void Anchor_candidates_are_accepted_and_null_is_rejected()
	{
		Run(() =>
		{
			var view = new ScrollView();
			var e = new Rectangle();
			view.RegisterAnchorCandidate(e);
			view.RegisterAnchorCandidate(e);
			view.UnregisterAnchorCandidate(e);
			Assert.Null(view.CurrentAnchor);
			Assert.Throws<System.ArgumentNullException>(() => view.RegisterAnchorCandidate(null!));
			Assert.Throws<System.ArgumentNullException>(() => view.ScrollTo(0, 0, null!));
		});
	}
}
