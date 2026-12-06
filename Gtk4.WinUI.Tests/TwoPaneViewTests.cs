using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>TwoPaneView: the mode follows the real size and the panes are placed by it.</summary>
public class TwoPaneViewTests : GtkTestBase
{
	sealed class Fixture : System.IDisposable
	{
		public Fixture(double width, double height)
		{
			Harness = new OverlayHarness(1200, 900);
			Pane1 = new Border { Name = "One", MinWidth = 40, MinHeight = 40 };
			Pane2 = new Border { Name = "Two", MinWidth = 40, MinHeight = 40 };
			View = new TwoPaneView
			{
				Pane1 = Pane1, Pane2 = Pane2, Width = width, Height = height,
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			};
			Harness.Root.Children.Add(View);
		}

		public OverlayHarness Harness { get; }

		public TwoPaneView View { get; }

		public Border Pane1 { get; }

		public Border Pane2 { get; }

		public Windows.Foundation.Rect Bounds(Border pane) => OverlayAssert.Bounds(Harness.Window, pane.Peer);

		public void WaitMode(TwoPaneViewMode mode)
		{
			Assert.True(OverlayHarness.Pump(() => View.Mode == mode && Pane1.Peer.HasBackingWidget
				&& (Pane1.Visibility == Visibility.Collapsed || Pane1.Peer.Widget.IsMapped)),
				$"the mode is {View.Mode}, not {mode}");
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(
				Harness.Window, Pane1.Visibility == Visibility.Visible ? Pane1.Peer : Pane2.Peer)));
		}

		public void Dispose() => Harness.Dispose();
	}

	[Fact]
	public void The_defaults_are_the_documented_ones()
	{
		Run(() =>
		{
			var view = new TwoPaneView();
			Assert.Equal(641.0, view.MinWideModeWidth);
			Assert.Equal(641.0, view.MinTallModeHeight);
			Assert.Equal(TwoPaneViewMode.SinglePane, view.Mode);
			Assert.Equal(TwoPaneViewPriority.Pane1, view.PanePriority);
			Assert.Equal(TwoPaneViewWideModeConfiguration.LeftRight, view.WideModeConfiguration);
			Assert.Equal(TwoPaneViewTallModeConfiguration.TopBottom, view.TallModeConfiguration);
			Assert.Equal(GridLength.Auto, view.Pane1Length);
			Assert.Equal(new GridLength(1, GridUnitType.Star), view.Pane2Length);
		});
	}

	[Fact]
	public void A_narrow_short_view_shows_the_priority_pane_alone()
	{
		Run(() =>
		{
			using var f = new Fixture(400, 300);
			f.WaitMode(TwoPaneViewMode.SinglePane);
			Assert.True(OverlayHarness.Pump(() => f.Bounds(f.Pane1).Width > 390));
			Assert.Equal(400, f.Bounds(f.Pane1).Width, 1.5);
			Assert.False(f.Pane2.Peer.IsVisible);

			f.View.PanePriority = TwoPaneViewPriority.Pane2;
			Assert.True(OverlayHarness.Pump(() => f.Pane2.Peer.HasBackingWidget && f.Pane2.Peer.Widget.IsMapped
				&& f.Bounds(f.Pane2).Width > 390));
			Assert.False(f.Pane1.Peer.IsVisible);
		});
	}

	[Fact]
	public void A_wide_view_puts_the_panes_side_by_side_with_the_lengths_given()
	{
		Run(() =>
		{
			using var f = new Fixture(800, 300);
			f.View.Pane1Length = new GridLength(250);
			f.WaitMode(TwoPaneViewMode.Wide);
			Assert.True(OverlayHarness.Pump(() => System.Math.Abs(f.Bounds(f.Pane1).Width - 250) < 1.5));
			var one = f.Bounds(f.Pane1);
			Assert.True(OverlayHarness.Pump(() => f.Pane2.Peer.HasBackingWidget && f.Pane2.Peer.Widget.IsMapped
				&& f.Bounds(f.Pane2).Width > 100));
			var two = f.Bounds(f.Pane2);
			Assert.True(two.X >= one.Right - 1.5, $"pane 2 at {two} is right of pane 1 at {one}");
			Assert.Equal(550, two.Width, 1.5);
			Assert.Equal(one.Y, two.Y, 1.5);
			Assert.Equal(300, one.Height, 1.5);
		});
	}

	[Fact]
	public void RightLeft_swaps_the_panes_and_keeps_each_length()
	{
		Run(() =>
		{
			using var f = new Fixture(800, 300);
			f.View.Pane1Length = new GridLength(250);
			f.View.WideModeConfiguration = TwoPaneViewWideModeConfiguration.RightLeft;
			f.WaitMode(TwoPaneViewMode.Wide);
			Assert.True(OverlayHarness.Pump(() => f.Pane2.Peer.HasBackingWidget && f.Pane2.Peer.Widget.IsMapped
				&& System.Math.Abs(f.Bounds(f.Pane1).Width - 250) < 1.5));
			var one = f.Bounds(f.Pane1);
			var two = f.Bounds(f.Pane2);
			Assert.True(one.X >= two.Right - 1.5, $"pane 1 at {one} is right of pane 2 at {two}");
		});
	}

	[Fact]
	public void A_tall_view_stacks_the_panes_and_Pane1Length_is_a_height()
	{
		Run(() =>
		{
			using var f = new Fixture(400, 700);
			f.View.Pane1Length = new GridLength(200);
			f.WaitMode(TwoPaneViewMode.Tall);
			Assert.True(OverlayHarness.Pump(() => f.Pane2.Peer.HasBackingWidget && f.Pane2.Peer.Widget.IsMapped
				&& System.Math.Abs(f.Bounds(f.Pane1).Height - 200) < 1.5));
			var one = f.Bounds(f.Pane1);
			var two = f.Bounds(f.Pane2);
			Assert.True(two.Y >= one.Bottom - 1.5, $"pane 2 at {two} is below pane 1 at {one}");
			Assert.Equal(500, two.Height, 1.5);
			Assert.Equal(400, one.Width, 1.5);

			f.View.TallModeConfiguration = TwoPaneViewTallModeConfiguration.BottomTop;
			Assert.True(OverlayHarness.Pump(() => f.Bounds(f.Pane1).Y > f.Bounds(f.Pane2).Y));
		});
	}

	[Fact]
	public void The_mode_changes_with_the_size_and_ModeChanged_is_raised()
	{
		Run(() =>
		{
			using var f = new Fixture(400, 300);
			var log = new List<TwoPaneViewMode>();
			f.View.ModeChanged += (s, e) =>
			{
				Assert.Same(f.View, s);
				log.Add(s.Mode);
			};
			f.WaitMode(TwoPaneViewMode.SinglePane);

			f.View.Width = 900;
			f.WaitMode(TwoPaneViewMode.Wide);
			f.View.Width = 400;
			f.View.Height = 800;
			f.WaitMode(TwoPaneViewMode.Tall);
			f.View.Height = 300;
			f.WaitMode(TwoPaneViewMode.SinglePane);

			Assert.Equal(
				new[] { TwoPaneViewMode.Wide, TwoPaneViewMode.Tall, TwoPaneViewMode.SinglePane }, log);
		});
	}

	[Fact]
	public void The_thresholds_and_a_SinglePane_configuration_decide_the_mode()
	{
		Run(() =>
		{
			using var f = new Fixture(500, 300);
			f.View.MinWideModeWidth = 400;
			f.WaitMode(TwoPaneViewMode.Wide);

			f.View.WideModeConfiguration = TwoPaneViewWideModeConfiguration.SinglePane;
			f.WaitMode(TwoPaneViewMode.SinglePane);

			f.View.WideModeConfiguration = TwoPaneViewWideModeConfiguration.LeftRight;
			f.View.MinWideModeWidth = 500; // the width must exceed the threshold
			f.WaitMode(TwoPaneViewMode.SinglePane);
		});
	}

	[Fact]
	public void A_wide_view_with_a_SinglePane_wide_configuration_falls_back_to_the_tall_mode()
	{
		Run(() =>
		{
			using var f = new Fixture(900, 800);
			f.WaitMode(TwoPaneViewMode.Wide);
			f.View.WideModeConfiguration = TwoPaneViewWideModeConfiguration.SinglePane;
			f.WaitMode(TwoPaneViewMode.Tall);
			f.View.TallModeConfiguration = TwoPaneViewTallModeConfiguration.SinglePane;
			f.WaitMode(TwoPaneViewMode.SinglePane);
		});
	}
}
