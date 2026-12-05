using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>ScrollPresenter, its scroll controllers and snap points, and the ScrollView members that expose them.</summary>
public class ScrollPresenterTests : GtkTestBase
{
	/// <summary>A controller that records what the presenter tells it and raises requests on demand.</summary>
	sealed class FakeController : IScrollController
	{
		public double Min, Max, Offset, Viewport;
		public bool Scrollable;
		public List<int> Completed { get; } = new();
		public bool CanScroll => Scrollable;
		public bool IsScrollingWithMouse => false;
		public IScrollControllerPanningInfo PanningInfo => null!;
		public event TypedEventHandler<IScrollController, ScrollControllerAddScrollVelocityRequestedEventArgs>?
			AddScrollVelocityRequested;
		public event TypedEventHandler<IScrollController, object>? CanScrollChanged
		{
			add { }
			remove { }
		}
		public event TypedEventHandler<IScrollController, object>? IsScrollingWithMouseChanged
		{
			add { }
			remove { }
		}
		public event TypedEventHandler<IScrollController, ScrollControllerScrollByRequestedEventArgs>? ScrollByRequested;
		public event TypedEventHandler<IScrollController, ScrollControllerScrollToRequestedEventArgs>? ScrollToRequested;

		public CompositionAnimation GetScrollAnimation(int correlationId, Vector2 startPosition, Vector2 endPosition,
			CompositionAnimation defaultAnimation) => defaultAnimation;

		public void NotifyRequestedScrollCompleted(int correlationId) => Completed.Add(correlationId);

		public void SetIsScrollable(bool isScrollable) => Scrollable = isScrollable;

		public void SetValues(double minOffset, double maxOffset, double offset, double viewportLength)
		{
			Min = minOffset;
			Max = maxOffset;
			Offset = offset;
			Viewport = viewportLength;
		}

		public int RequestScrollTo(double offset, ScrollingScrollOptions options)
		{
			var args = new ScrollControllerScrollToRequestedEventArgs(offset, options);
			ScrollToRequested?.Invoke(this, args);
			return args.CorrelationId;
		}

		public int RequestScrollBy(double delta, ScrollingScrollOptions options)
		{
			var args = new ScrollControllerScrollByRequestedEventArgs(delta, options);
			ScrollByRequested?.Invoke(this, args);
			return args.CorrelationId;
		}

		public int RequestVelocity(float velocity)
		{
			var args = new ScrollControllerAddScrollVelocityRequestedEventArgs(velocity, null);
			AddScrollVelocityRequested?.Invoke(this, args);
			return args.CorrelationId;
		}
	}

	static (ScrollPresenter Presenter, LayoutHarness Host) Tall(double height = 400, double size = 100)
	{
		var presenter = new ScrollPresenter { Content = new Rectangle { Width = 50, Height = height } };
		var host = new LayoutHarness(presenter, size, size);
		Assert.True(LayoutHarness.Pump(() => presenter.ExtentHeight >= height), "no extent");
		return (presenter, host);
	}

	[Fact]
	public void The_defaults_are_those_of_the_real_presenter()
	{
		Run(() =>
		{
			var p = new ScrollPresenter();
			Assert.Equal(ScrollingContentOrientation.Vertical, p.ContentOrientation);
			Assert.Equal(ScrollingScrollMode.Auto, p.HorizontalScrollMode);
			Assert.Equal(ScrollingScrollMode.Auto, p.VerticalScrollMode);
			Assert.Equal(ScrollingZoomMode.Disabled, p.ZoomMode);
			Assert.Equal(0.1, p.MinZoomFactor);
			Assert.Equal(10, p.MaxZoomFactor);
			Assert.Equal(1f, p.ZoomFactor);
			Assert.Equal(ScrollingInteractionState.Idle, p.State);
			Assert.Equal(ScrollingRailMode.Enabled, p.VerticalScrollRailMode);
			Assert.Equal(ScrollingChainMode.Auto, p.ZoomChainMode);
			Assert.Null(p.Content);
			Assert.Null(p.HorizontalScrollController);
			Assert.Empty(p.VerticalSnapPoints);
		});
	}

	[Fact]
	public void A_standalone_presenter_shows_its_content_and_scrolls_it()
	{
		Run(() =>
		{
			var (p, host) = Tall();
			using var h = host;
			Assert.Equal(400, p.ExtentHeight);
			Assert.Equal(p.ExtentHeight - p.ViewportHeight, p.ScrollableHeight, 1);
			Assert.Equal(ScrollingScrollMode.Enabled, p.ComputedVerticalScrollMode);
			Assert.Equal(ScrollingScrollMode.Disabled, p.ComputedHorizontalScrollMode);
			int id = p.ScrollTo(0, 80);
			Assert.True(id > 0);
			Assert.Equal(80, p.VerticalOffset);
			p.ScrollBy(0, 20);
			Assert.Equal(100, p.VerticalOffset);
			p.ScrollTo(0, 99999, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
			Assert.Equal(p.ScrollableHeight, p.VerticalOffset);
		});
	}

	[Fact]
	public void Events_are_raised_with_the_presenter_as_the_sender()
	{
		Run(() =>
		{
			var (p, host) = Tall();
			using var h = host;
			var senders = new List<object>();
			var completed = new List<int>();
			p.ViewChanged += (s, e) => senders.Add(s);
			p.ScrollCompleted += (s, e) =>
			{
				senders.Add(s);
				completed.Add(e.CorrelationId);
			};
			int id = p.ScrollTo(0, 40);
			Assert.True(LayoutHarness.Pump(() => completed.Count == 1));
			Assert.Equal(id, completed[0]);
			Assert.NotEmpty(senders);
			Assert.All(senders, s => Assert.Same(p, s));
		});
	}

	[Fact]
	public void Property_changes_reach_the_scrolling_model()
	{
		Run(() =>
		{
			var (p, host) = Tall();
			using var h = host;
			p.VerticalScrollMode = ScrollingScrollMode.Disabled;
			Assert.Equal(ScrollingScrollMode.Disabled, p.VerticalScrollMode);
			Assert.Equal(-1, p.ScrollTo(0, 50));
			Assert.Equal(0, p.VerticalOffset);
			Assert.Equal(ScrollingScrollMode.Disabled, p.ComputedVerticalScrollMode);
			p.SetValue(ScrollPresenter.VerticalScrollModeProperty, ScrollingScrollMode.Enabled);
			Assert.Equal(ScrollingScrollMode.Enabled, p.VerticalScrollMode);
			Assert.True(p.ScrollTo(0, 50) > 0);
			p.ContentOrientation = ScrollingContentOrientation.Both;
			Assert.Equal(ScrollingContentOrientation.Both, p.ContentOrientation);
		});
	}

	[Fact]
	public void ZoomTo_scales_the_extent_and_raises_ZoomCompleted()
	{
		Run(() =>
		{
			var (p, host) = Tall();
			using var h = host;
			var done = new List<int>();
			p.ZoomCompleted += (s, e) => done.Add(e.CorrelationId);
			p.ZoomMode = ScrollingZoomMode.Enabled;
			int id = p.ZoomTo(2f, null);
			Assert.Equal(2f, p.ZoomFactor);
			Assert.True(LayoutHarness.Pump(() => done.Count == 1));
			Assert.Equal(id, done[0]);
			Assert.True(p.ExtentHeight >= 700);
		});
	}

	[Fact]
	public void The_presenter_of_a_ScrollView_shares_its_state()
	{
		Run(() =>
		{
			var content = new Rectangle { Width = 50, Height = 300 };
			var view = new ScrollView { Content = content };
			using var host = new LayoutHarness(view, 100, 100);
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 300));
			var presenter = view.ScrollPresenter;
			Assert.Same(presenter, view.ScrollPresenter);
			Assert.Same(content, presenter.Content);
			Assert.Equal(view.ExtentHeight, presenter.ExtentHeight);
			presenter.ScrollTo(0, 70);
			Assert.Equal(70, view.VerticalOffset);
			view.ScrollTo(0, 30);
			Assert.Equal(30, presenter.VerticalOffset);
			presenter.ContentOrientation = ScrollingContentOrientation.Both;
			Assert.Equal(ScrollingContentOrientation.Both, view.ContentOrientation);
			view.ContentOrientation = ScrollingContentOrientation.Vertical;
			Assert.Equal(ScrollingContentOrientation.Vertical, presenter.ContentOrientation);
			var senders = new List<object>();
			presenter.ViewChanged += (s, e) => senders.Add(s);
			view.ScrollTo(0, 90);
			Assert.True(LayoutHarness.Pump(() => senders.Count > 0));
			Assert.Same(presenter, senders[0]);
		});
	}

	[Fact]
	public void A_vertical_controller_learns_the_range_and_scrolls_the_view()
	{
		Run(() =>
		{
			var (p, host) = Tall();
			using var h = host;
			var controller = new FakeController();
			p.VerticalScrollController = controller;
			Assert.Same(controller, p.VerticalScrollController);
			Assert.Equal(0, controller.Min);
			Assert.Equal(p.ScrollableHeight, controller.Max, 1);
			Assert.Equal(p.ViewportHeight, controller.Viewport, 1);
			Assert.True(controller.Scrollable);

			int id = controller.RequestScrollTo(120, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
			Assert.True(id > 0);
			Assert.Equal(120, p.VerticalOffset);
			Assert.Equal(120, controller.Offset);
			Assert.True(LayoutHarness.Pump(() => controller.Completed.Contains(id)), "completion not reported");

			controller.RequestScrollBy(-20, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
			Assert.Equal(100, p.VerticalOffset);
			controller.RequestVelocity(0);
			Assert.Equal(100, p.VerticalOffset);

			p.VerticalScrollController = null!;
			controller.RequestScrollTo(10, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
			Assert.Equal(100, p.VerticalOffset);
		});
	}

	[Fact]
	public void A_controller_on_the_ScrollView_presenter_drives_the_view()
	{
		Run(() =>
		{
			var view = new ScrollView { Content = new Rectangle { Width = 50, Height = 300 } };
			using var host = new LayoutHarness(view, 100, 100);
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 300));
			var controller = new FakeController();
			view.ScrollPresenter.VerticalScrollController = controller;
			controller.RequestScrollTo(50, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
			Assert.Equal(50, view.VerticalOffset);
			Assert.Equal(50, controller.Offset);
		});
	}

	[Fact]
	public void A_horizontal_controller_scrolls_only_the_horizontal_axis()
	{
		Run(() =>
		{
			var p = new ScrollPresenter
			{
				ContentOrientation = ScrollingContentOrientation.Both,
				Content = new Rectangle { Width = 500, Height = 500 },
			};
			using var host = new LayoutHarness(p, 100, 100);
			Assert.True(LayoutHarness.Pump(() => p.ExtentWidth >= 500));
			var controller = new FakeController();
			p.HorizontalScrollController = controller;
			p.ScrollTo(0, 30);
			controller.RequestScrollTo(200, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
			Assert.Equal(200, p.HorizontalOffset);
			Assert.Equal(30, p.VerticalOffset);
		});
	}

	[Fact]
	public void Snap_points_move_a_programmatic_scroll_to_the_nearest_point()
	{
		Run(() =>
		{
			var (p, host) = Tall();
			using var h = host;
			p.VerticalSnapPoints.Add(new ScrollSnapPoint(0, ScrollSnapPointsAlignment.Near));
			p.VerticalSnapPoints.Add(new ScrollSnapPoint(100, ScrollSnapPointsAlignment.Near));
			p.VerticalSnapPoints.Add(new ScrollSnapPoint(250, ScrollSnapPointsAlignment.Near));
			p.ScrollTo(0, 90);
			Assert.Equal(100, p.VerticalOffset);
			p.ScrollTo(0, 200);
			Assert.Equal(250, p.VerticalOffset);
			p.ScrollBy(0, -140);
			Assert.Equal(100, p.VerticalOffset);
			p.ScrollTo(0, 130, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled, ScrollingSnapPointsMode.Ignore));
			Assert.Equal(130, p.VerticalOffset);
		});
	}

	[Fact]
	public void Repeated_and_aligned_snap_points_compute_their_offsets()
	{
		Run(() =>
		{
			var (p, host) = Tall(1000);
			using var h = host;
			p.VerticalSnapPoints.Add(new RepeatedScrollSnapPoint(0, 150, 0, 1000, ScrollSnapPointsAlignment.Near));
			p.ScrollTo(0, 340);
			Assert.Equal(300, p.VerticalOffset);
			p.VerticalSnapPoints.Clear();
			double viewport = p.ViewportHeight;
			p.VerticalSnapPoints.Add(new ScrollSnapPoint(500, ScrollSnapPointsAlignment.Center));
			p.ScrollTo(0, 0);
			Assert.Equal(500 - viewport / 2, p.VerticalOffset, 1);
			p.VerticalSnapPoints.Clear();
			p.VerticalSnapPoints.Add(new ScrollSnapPoint(600, ScrollSnapPointsAlignment.Far));
			p.ScrollTo(0, 0);
			Assert.Equal(600 - viewport, p.VerticalOffset, 1);
			Assert.Throws<System.ArgumentException>(() => new RepeatedScrollSnapPoint(0, 0, 0, 10,
				ScrollSnapPointsAlignment.Near));
		});
	}

	[Fact]
	public void Zoom_snap_points_move_a_programmatic_zoom()
	{
		Run(() =>
		{
			var (p, host) = Tall();
			using var h = host;
			p.ZoomSnapPoints.Add(new ZoomSnapPoint(1));
			p.ZoomSnapPoints.Add(new ZoomSnapPoint(2));
			p.ZoomTo(1.8f, null);
			Assert.Equal(2f, p.ZoomFactor);
			p.ZoomTo(1.2f, null, new ScrollingZoomOptions(ScrollingAnimationMode.Disabled,
				ScrollingSnapPointsMode.Ignore));
			Assert.Equal(1.2f, p.ZoomFactor);
		});
	}

	[Fact]
	public void ScrollAnimationStarting_is_raised_for_an_enabled_animation_with_the_positions()
	{
		Run(() =>
		{
			var view = new ScrollView { Content = new Rectangle { Width = 50, Height = 300 } };
			using var host = new LayoutHarness(view, 100, 100);
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 300));
			var seen = new List<ScrollingScrollAnimationStartingEventArgs>();
			var viaPresenter = new List<object>();
			view.ScrollAnimationStarting += (s, e) =>
			{
				Assert.Same(view, s);
				seen.Add(e);
			};
			view.ScrollPresenter.ScrollAnimationStarting += (s, e) => viaPresenter.Add(s);
			view.ScrollTo(0, 60, new ScrollingScrollOptions(ScrollingAnimationMode.Disabled));
			Assert.Empty(seen);
			int id = view.ScrollTo(0, 20, new ScrollingScrollOptions(ScrollingAnimationMode.Enabled));
			Assert.Single(seen);
			Assert.Equal(id, seen[0].CorrelationId);
			Assert.Equal(new Vector2(0, 60), seen[0].StartPosition);
			Assert.Equal(new Vector2(0, 20), seen[0].EndPosition);
			Assert.NotNull(seen[0].Animation);
			Assert.Equal(20, view.VerticalOffset);
			Assert.Single(viaPresenter);
		});
	}

	[Fact]
	public void ZoomAnimationStarting_is_raised_with_the_zoom_factors()
	{
		Run(() =>
		{
			var view = new ScrollView { Content = new Rectangle { Width = 50, Height = 300 } };
			using var host = new LayoutHarness(view, 100, 100);
			ScrollingZoomAnimationStartingEventArgs? seen = null;
			view.ZoomAnimationStarting += (s, e) => seen = e;
			view.ZoomTo(3f, new Vector2(10, 10), new ScrollingZoomOptions(ScrollingAnimationMode.Enabled));
			Assert.NotNull(seen);
			Assert.Equal(1f, seen!.StartZoomFactor);
			Assert.Equal(3f, seen.EndZoomFactor);
			Assert.Equal(new Vector2(10, 10), seen.CenterPoint);
		});
	}

	[Fact]
	public void ExpressionAnimationSources_follows_the_view()
	{
		Run(() =>
		{
			var view = new ScrollView { Content = new Rectangle { Width = 50, Height = 300 } };
			using var host = new LayoutHarness(view, 100, 100);
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 300));
			var sources = view.ExpressionAnimationSources;
			Assert.Same(sources, view.ExpressionAnimationSources);
			Assert.Equal(CompositionGetValueStatus.Succeeded, sources.TryGetVector2("Extent", out var extent));
			Assert.Equal(300f, extent.Y);
			view.ScrollTo(0, 45);
			Assert.Equal(CompositionGetValueStatus.Succeeded, sources.TryGetVector2("Position", out var position));
			Assert.Equal(new Vector2(0, 45), position);
			sources.TryGetVector2("Offset", out var offset);
			Assert.Equal(position, offset);
			sources.TryGetVector2("MaxPosition", out var max);
			Assert.Equal((float)view.ScrollableHeight, max.Y);
			sources.TryGetVector2("Viewport", out var viewport);
			Assert.Equal((float)view.ViewportHeight, viewport.Y);
			sources.TryGetScalar("ZoomFactor", out float zoom);
			Assert.Equal(1f, zoom);
			Assert.Same(sources, view.ScrollPresenter.ExpressionAnimationSources);
		});
	}

	[Fact]
	public void A_Background_is_applied_to_a_standalone_presenter()
	{
		Run(() =>
		{
			var p = new ScrollPresenter { Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(
				Windows.UI.Color.FromArgb(255, 10, 20, 30)) };
			Assert.NotNull(p.Background);
			Assert.NotNull(((System.Windows.Controls.ContentControl)p.Peer).Background);
		});
	}

	[Fact]
	public void A_repeated_snap_point_with_no_end_snaps_without_listing_its_points()
	{
		Run(() =>
		{
			var (p, host) = Tall(1000);
			using var h = host;
			p.VerticalSnapPoints.Add(new RepeatedScrollSnapPoint(0, 50, 0, double.MaxValue, ScrollSnapPointsAlignment.Near));
			p.ScrollTo(0, 340);
			Assert.Equal(350, p.VerticalOffset);
			p.VerticalSnapPoints.Clear();
			p.VerticalSnapPoints.Add(new RepeatedScrollSnapPoint(100, 200, 250, 1e7, ScrollSnapPointsAlignment.Near));
			p.ScrollTo(0, 0);
			Assert.Equal(300, p.VerticalOffset);
			p.ZoomSnapPoints.Add(new RepeatedZoomSnapPoint(0, 0.5, 0, double.MaxValue));
			p.ZoomTo(1.3f, null);
			Assert.Equal(1.5f, p.ZoomFactor, 3);
		});
	}
}
