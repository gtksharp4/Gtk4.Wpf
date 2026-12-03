using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;
using Wpf = System.Windows;

namespace Gtk4.WinUI.Tests;

/// <summary>ToolTip and ToolTipService.</summary>
public class ToolTipTests : GtkTestBase
{
	/// <summary>Runs <paramref name="body"/> with the dispatcher timers on GLib, as a running application has them.</summary>
	static void WithGlibTimers(Action body)
	{
		var schedule = System.Windows.Threading.DispatcherTimer.ScheduleAction;
		var remove = System.Windows.Threading.DispatcherTimer.RemoveSourceAction;
		System.Windows.Threading.DispatcherTimer.ScheduleAction =
			(ms, cb) => GLib.Timeout.Add(ms, new GLib.TimeoutHandler(() => cb()));
		System.Windows.Threading.DispatcherTimer.RemoveSourceAction = id => GLib.Source.Remove(id);
		try
		{
			body();
		}
		finally
		{
			System.Windows.Threading.DispatcherTimer.ScheduleAction = schedule;
			System.Windows.Threading.DispatcherTimer.RemoveSourceAction = remove;
		}
	}

	[Fact]
	public void ToolTipService_stores_the_tooltip_placement_and_target_as_attached_properties()
	{
		Run(() =>
		{
			var button = new Button();
			Assert.Null(ToolTipService.GetToolTip(button));
			ToolTipService.SetToolTip(button, "hint");
			ToolTipService.SetPlacement(button, PlacementMode.Bottom);
			var target = new Border();
			ToolTipService.SetPlacementTarget(button, target);
			Assert.Equal("hint", ToolTipService.GetToolTip(button));
			Assert.Equal(PlacementMode.Bottom, ToolTipService.GetPlacement(button));
			Assert.Same(target, ToolTipService.GetPlacementTarget(button));
		});
	}

	[Fact]
	public void The_pointer_entering_shows_the_tooltip_after_the_delay_and_leaving_hides_it()
	{
		Run(() =>
		{
			var delay = ToolTipService.ShowDelay;
			ToolTipService.ShowDelay = TimeSpan.Zero;
			try
			{
				using var h = new OverlayHarness();
				ToolTipService.SetToolTip(h.Target, "Opens the file");
				Assert.Null(ToolTipService.OpenToolTipOf(h.Target));
				h.Target.Peer.SimulateMouseEnterForTest();
				var tip = ToolTipService.OpenToolTipOf(h.Target);
				Assert.NotNull(tip);
				Assert.True(tip!.IsOpen);
				Assert.Equal("Opens the file", tip.Content);
				Assert.Equal(1, h.Window.OverlayCount);

				h.Target.Peer.SimulateMouseLeaveForTest();
				Assert.False(tip.IsOpen);
				Assert.Null(ToolTipService.OpenToolTipOf(h.Target));
				Assert.Equal(0, h.Window.OverlayCount);
			}
			finally { ToolTipService.ShowDelay = delay; }
		});
	}

	[Fact]
	public void The_tooltip_waits_for_the_delay_before_it_shows()
	{
		Run(() => WithGlibTimers(() =>
		{
			var delay = ToolTipService.ShowDelay;
			ToolTipService.ShowDelay = TimeSpan.FromMilliseconds(80);
			try
			{
				using var h = new OverlayHarness();
				ToolTipService.SetToolTip(h.Target, "later");
				h.Target.Peer.SimulateMouseEnterForTest();
				Assert.Null(ToolTipService.OpenToolTipOf(h.Target));
				Assert.True(OverlayHarness.Pump(() => ToolTipService.OpenToolTipOf(h.Target) != null));
				h.Target.Peer.SimulateMouseLeaveForTest();
			}
			finally { ToolTipService.ShowDelay = delay; }
		}));
	}

	[Fact]
	public void Leaving_before_the_delay_cancels_the_tooltip()
	{
		Run(() => WithGlibTimers(() =>
		{
			var delay = ToolTipService.ShowDelay;
			ToolTipService.ShowDelay = TimeSpan.FromMilliseconds(60);
			try
			{
				using var h = new OverlayHarness();
				ToolTipService.SetToolTip(h.Target, "never");
				h.Target.Peer.SimulateMouseEnterForTest();
				h.Target.Peer.SimulateMouseLeaveForTest();
				Assert.False(LayoutHarness.Pump(() => ToolTipService.OpenToolTipOf(h.Target) != null, 300));
			}
			finally { ToolTipService.ShowDelay = delay; }
		}));
	}

	[Fact]
	public void A_ToolTip_element_value_is_shown_as_it_is_with_its_own_placement()
	{
		Run(() =>
		{
			var delay = ToolTipService.ShowDelay;
			ToolTipService.ShowDelay = TimeSpan.Zero;
			try
			{
				using var h = new OverlayHarness();
				var tip = new ToolTip { Content = new TextBlock { Text = "rich" }, Placement = PlacementMode.Bottom };
				var opened = 0;
				var closed = 0;
				tip.Opened += (s, e) => opened++;
				tip.Closed += (s, e) => closed++;
				ToolTipService.SetToolTip(h.Target, tip);
				h.Target.Peer.SimulateMouseEnterForTest();
				Assert.True(tip.IsOpen);
				Assert.Equal(1, opened);
				Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, tip.Surface!.Card!)));
				var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
				var card = OverlayAssert.Bounds(h.Window, tip.Surface!.Card!);
				Assert.Equal(target.Bottom + 4, card.Y, 1.5);
				h.Target.Peer.SimulateMouseLeaveForTest();
				Assert.Equal(1, closed);
			}
			finally { ToolTipService.ShowDelay = delay; }
		});
	}

	[Fact]
	public void ToolTipService_Placement_applies_to_a_plain_value()
	{
		Run(() =>
		{
			var delay = ToolTipService.ShowDelay;
			ToolTipService.ShowDelay = TimeSpan.Zero;
			try
			{
				using var h = new OverlayHarness();
				ToolTipService.SetToolTip(h.Target, "plain");
				ToolTipService.SetPlacement(h.Target, PlacementMode.Right);
				h.Target.Peer.SimulateMouseEnterForTest();
				var tip = ToolTipService.OpenToolTipOf(h.Target)!;
				Assert.Equal(PlacementMode.Right, tip.Placement);
				Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, tip.Surface!.Card!)));
				var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
				var card = OverlayAssert.Bounds(h.Window, tip.Surface!.Card!);
				Assert.Equal(target.Right + 4, card.X, 1.5);
				h.Target.Peer.SimulateMouseLeaveForTest();
			}
			finally { ToolTipService.ShowDelay = delay; }
		});
	}

	[Fact]
	public void Setting_IsOpen_shows_a_tooltip_at_its_PlacementTarget_and_throws_without_a_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var tip = new ToolTip { Content = "manual", PlacementTarget = h.Target };
			tip.IsOpen = true;
			Assert.NotNull(tip.Surface);
			tip.IsOpen = false;
			Assert.Null(tip.Surface);

			var lost = new ToolTip { Content = "x" };
			Assert.Throws<InvalidOperationException>(() => lost.IsOpen = true);
			Assert.False(lost.IsOpen);
		});
	}

	[Fact]
	public void Removing_the_tooltip_value_stops_it_showing()
	{
		Run(() =>
		{
			var delay = ToolTipService.ShowDelay;
			ToolTipService.ShowDelay = TimeSpan.Zero;
			try
			{
				using var h = new OverlayHarness();
				ToolTipService.SetToolTip(h.Target, "gone");
				h.Target.Peer.SimulateMouseLeaveForTest();
				ToolTipService.SetToolTip(h.Target, null!);
				h.Target.Peer.SimulateMouseEnterForTest();
				Assert.Null(ToolTipService.OpenToolTipOf(h.Target));
				h.Target.Peer.SimulateMouseLeaveForTest();
			}
			finally { ToolTipService.ShowDelay = delay; }
		});
	}

	[Fact]
	public void An_element_valued_tooltip_can_be_shown_again()
	{
		Run(() =>
		{
			var delay = ToolTipService.ShowDelay;
			ToolTipService.ShowDelay = TimeSpan.Zero;
			try
			{
				using var h = new OverlayHarness();
				var content = new TextBlock { Text = "Rich" };
				ToolTipService.SetToolTip(h.Target, content);
				for (int i = 0; i < 2; i++)
				{
					h.Target.Peer.SimulateMouseEnterForTest();
					var tip = ToolTipService.OpenToolTipOf(h.Target);
					Assert.NotNull(tip);
					Assert.Same(content, tip!.Content);
					Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, content.Peer)));
					h.Target.Peer.SimulateMouseLeaveForTest();
					Assert.Null(ToolTipService.OpenToolTipOf(h.Target));
				}
			}
			finally { ToolTipService.ShowDelay = delay; }
		});
	}
}
