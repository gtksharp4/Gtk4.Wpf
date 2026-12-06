using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>FrameworkElement.EffectiveViewportChanged: real values from layout and a scroll viewer.</summary>
public class EffectiveViewportTests : GtkTestBase
{
	sealed class Probe : Grid
	{
		public void Invalidate() => InvalidateViewport();
	}

	sealed class Rig : IDisposable
	{
		public readonly ScrollViewer Viewer = new ScrollViewer();
		public readonly Probe Target = new Probe { Height = 50 };
		public readonly List<EffectiveViewportChangedEventArgs> Seen = new List<EffectiveViewportChangedEventArgs>();
		public readonly LayoutHarness Harness;
		public readonly TypedEventHandler<FrameworkElement, EffectiveViewportChangedEventArgs> Handler;

		public Rig(double targetTop)
		{
			var stack = new StackPanel();
			stack.Children.Add(new Border { Height = targetTop });
			stack.Children.Add(Target);
			stack.Children.Add(new Border { Height = 1500 });
			Viewer.Content = stack;
			Handler = (s, e) => Seen.Add(e);
			Target.EffectiveViewportChanged += Handler;
			Harness = new LayoutHarness(Viewer, 200, 100);
		}

		public void Dispose() => Harness.Dispose();
	}

	static bool Near(double a, double b) => Math.Abs(a - b) < 1.5;

	[Fact]
	public void The_event_reports_the_viewport_of_the_scroll_viewer_in_the_elements_own_coordinates()
	{
		Run(() =>
		{
			using var rig = new Rig(300);
			Assert.True(
				Pump(() => rig.Seen.Count > 0 && Near(rig.Seen[^1].EffectiveViewport.Y, -300)
					&& Near(rig.Seen[^1].EffectiveViewport.Height, rig.Viewer.ViewportHeight)
					&& Near(rig.Seen[^1].EffectiveViewport.Width, rig.Viewer.ViewportWidth)),
				"no settled EffectiveViewportChanged");
			var e = rig.Seen[^1];
			// The target is 300 below the top of the content: the viewport starts 300 above the target.
			Assert.True(Near(e.EffectiveViewport.Y, -300), "Y " + e.EffectiveViewport.Y);
			Assert.True(Near(e.EffectiveViewport.Height, rig.Viewer.ViewportHeight), "H " + e.EffectiveViewport.Height);
			Assert.True(Near(e.EffectiveViewport.Width, rig.Viewer.ViewportWidth), "W " + e.EffectiveViewport.Width);
			Assert.True(e.MaxViewport.Height >= rig.Viewer.ExtentHeight - 1.5, "max " + e.MaxViewport.Height);
			Assert.True(Near(e.MaxViewport.Y, -300), "maxY " + e.MaxViewport.Y);
			// The target is below the 100 pixel viewport: the gap is the rest of its distance.
			Assert.True(Near(e.BringIntoViewDistanceY, 300 - rig.Viewer.ViewportHeight), "dist " + e.BringIntoViewDistanceY);
			Assert.Equal(0, e.BringIntoViewDistanceX);
		});
	}

	[Fact]
	public void Scrolling_raises_the_event_with_the_moved_viewport()
	{
		Run(() =>
		{
			using var rig = new Rig(300);
			Assert.True(Pump(() => rig.Seen.Count > 0));
			int before = rig.Seen.Count;
			rig.Viewer.ChangeView(null, 150, null, true);
			Assert.True(Pump(() => rig.Seen.Count > before && Near(rig.Seen[^1].EffectiveViewport.Y, -150)),
				"viewport Y " + rig.Seen[^1].EffectiveViewport.Y);
		});
	}

	[Fact]
	public void An_element_inside_the_viewport_has_no_bring_into_view_distance()
	{
		Run(() =>
		{
			using var rig = new Rig(10);
			Assert.True(Pump(() => rig.Seen.Count > 0));
			var e = rig.Seen[^1];
			Assert.True(Near(e.EffectiveViewport.Y, -10));
			Assert.Equal(0, e.BringIntoViewDistanceY);
		});
	}

	[Fact]
	public void InvalidateViewport_raises_the_event_again_and_unchanged_layouts_do_not()
	{
		Run(() =>
		{
			using var rig = new Rig(10);
			Assert.True(Pump(() => rig.Seen.Count > 0));
			// Let any layout pass that is still pending settle, then count a quiet period.
			int settled = -1;
			var quietSince = System.Diagnostics.Stopwatch.StartNew();
			Pump(() =>
			{
				if (rig.Seen.Count != settled)
				{
					settled = rig.Seen.Count;
					quietSince.Restart();
				}
				return quietSince.ElapsedMilliseconds > 300;
			}, 5000);
			int count = rig.Seen.Count;
			rig.Target.Invalidate();
			Assert.Equal(count + 1, rig.Seen.Count);
			rig.Target.Invalidate();
			Assert.Equal(count + 2, rig.Seen.Count);
		});
	}

	[Fact]
	public void Removing_the_last_handler_stops_the_event_and_adding_one_again_resumes_it()
	{
		Run(() =>
		{
			using var rig = new Rig(300);
			Assert.True(Pump(() => rig.Seen.Count > 0));
			rig.Target.EffectiveViewportChanged -= rig.Handler;
			int before = rig.Seen.Count;
			rig.Viewer.ChangeView(null, 100, null, true);
			// Nothing listens, so nothing is raised; a quiet period is the only way to see that.
			Pump(() => false, 400);
			Assert.Equal(before, rig.Seen.Count);
			rig.Target.EffectiveViewportChanged += rig.Handler;
			Assert.True(Pump(() => rig.Seen.Count > before), "the event did not come back");
		});
	}

	[Fact]
	public void Without_a_scroll_viewer_the_viewport_is_the_window_content()
	{
		Run(() =>
		{
			var target = new Border { Width = 40, Height = 40 };
			var seen = new List<EffectiveViewportChangedEventArgs>();
			target.EffectiveViewportChanged += (s, e) => seen.Add(e);
			var host = new Grid();
			host.Children.Add(target);
			using var harness = new LayoutHarness(host, 300, 200);
			Assert.True(Pump(() => seen.Count > 0));
			var e = seen[^1];
			Assert.True(Near(e.EffectiveViewport.Width, 300), "W " + e.EffectiveViewport.Width);
			Assert.True(Near(e.EffectiveViewport.Height, 200), "H " + e.EffectiveViewport.Height);
			Assert.Equal(e.EffectiveViewport, e.MaxViewport);
			Assert.Equal(0, e.BringIntoViewDistanceX);
		});
	}

	[Fact]
	public void A_removed_element_stops_listening_to_the_scroll_viewer_and_tracks_it_again_when_added_back()
	{
		Run(() =>
		{
			var viewer = new ScrollViewer();
			var stack = new StackPanel();
			var probe = new Probe { Height = 50 };
			int seen = 0;
			probe.EffectiveViewportChanged += (s, e) => seen++;
			stack.Children.Add(new Border { Height = 300 });
			stack.Children.Add(probe);
			stack.Children.Add(new Border { Height = 1500 });
			viewer.Content = stack;
			using var harness = new LayoutHarness(viewer, 200, 100);
			Assert.True(Pump(() => seen > 0 && probe.TrackedViewerCount == 1), "not tracking the viewer");
			stack.Children.Remove(probe);
			Assert.True(Pump(() => probe.TrackedViewerCount == 0), "the removed element still tracks the viewer");
			int before = seen;
			stack.Children.Insert(1, probe);
			Assert.True(Pump(() => seen > before && probe.TrackedViewerCount == 1), "not tracking again");
		});
	}
}
