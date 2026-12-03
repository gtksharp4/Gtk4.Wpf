using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Flyout, FlyoutBase, Button.Flyout, AttachedFlyout and ContextFlyout.</summary>
public class FlyoutTests : GtkTestBase
{
	static Flyout NewFlyout(double width = 120, double height = 40) =>
		new Flyout { Content = new Border { Width = width, Height = height } };

	static void Settle(OverlayHarness h, Flyout flyout) =>
		Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Surface!.Card!)));

	[Fact]
	public void ShowAt_raises_Opening_then_Opened_and_Hide_raises_Closing_then_Closed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			var log = new List<string>();
			flyout.Opening += (s, e) => log.Add("opening:" + flyout.IsOpen);
			flyout.Opened += (s, e) => log.Add("opened:" + flyout.IsOpen);
			flyout.Closing += (s, e) => log.Add("closing:" + flyout.IsOpen);
			flyout.Closed += (s, e) => log.Add("closed:" + flyout.IsOpen);
			Assert.False(flyout.IsOpen);

			flyout.ShowAt(h.Target);
			Assert.True(flyout.IsOpen);
			Assert.Same(h.Target, flyout.Target);
			Assert.Equal(1, h.Window.OverlayCount - 1);
			flyout.Hide();
			Assert.False(flyout.IsOpen);
			Assert.Equal(new[] { "opening:False", "opened:True", "closing:True", "closed:False" }, log);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void ShowAt_an_element_outside_a_window_throws()
	{
		Run(() =>
		{
			var flyout = NewFlyout();
			Assert.Throws<InvalidOperationException>(() => flyout.ShowAt(new Button()));
			Assert.False(flyout.IsOpen);
		});
	}

	[Fact]
	public void Closing_can_be_cancelled()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			bool cancel = true;
			var closed = false;
			flyout.Closing += (s, e) => e.Cancel = cancel;
			flyout.Closed += (s, e) => closed = true;
			flyout.ShowAt(h.Target);
			flyout.Hide();
			Assert.True(flyout.IsOpen);
			Assert.False(closed);
			cancel = false;
			flyout.Hide();
			Assert.False(flyout.IsOpen);
			Assert.True(closed);
		});
	}

	[Fact]
	public void A_press_outside_the_flyout_dismisses_it_through_Closing()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			var log = new List<string>();
			flyout.Closing += (s, e) => log.Add("closing");
			flyout.Closed += (s, e) => log.Add("closed");
			flyout.ShowAt(h.Target);
			flyout.Surface!.Layer!.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(2, 2), 1, true);
			Assert.False(flyout.IsOpen);
			Assert.Equal(new[] { "closing", "closed" }, log);
		});
	}

	[Fact]
	public void Escape_closes_the_flyout()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			flyout.ShowAt(h.Target);
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Escape);
			Assert.False(flyout.IsOpen);
		});
	}

	[Fact]
	public void The_flyout_is_placed_above_the_target_by_default_and_below_for_Bottom()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout(80, 30);
			flyout.ShowAt(h.Target);
			Settle(h, flyout);
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface!.Card!);
			Assert.Equal(target.Y - 4, card.Bottom, 1.5);
			flyout.Hide();

			flyout.Placement = FlyoutPlacementMode.Bottom;
			flyout.ShowAt(h.Target);
			Settle(h, flyout);
			card = OverlayAssert.Bounds(h.Window, flyout.Surface!.Card!);
			Assert.Equal(target.Bottom + 4, card.Y, 1.5);
			flyout.Hide();
		});
	}

	[Fact]
	public void The_flyout_stays_inside_the_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			h.Target.Margin = new Thickness(0, 0, 0, 0);
			Assert.True(OverlayHarness.Pump(() => h.Target.Peer.ActualWidth > 0));
			var flyout = NewFlyout(100, 30);
			flyout.Placement = FlyoutPlacementMode.Top;
			flyout.ShowAt(h.Target);
			Settle(h, flyout);
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface!.Card!);
			Assert.True(card.X >= 0 && card.Y >= 0, $"the card is at {card}");
			flyout.Hide();
		});
	}

	[Fact]
	public void The_content_inherits_the_DataContext_of_the_target_while_open()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			h.Target.DataContext = "context";
			var content = new Border { Width = 50, Height = 20 };
			var flyout = new Flyout { Content = content };
			flyout.ShowAt(h.Target);
			Assert.Equal("context", content.DataContext);
			flyout.Hide();
			Assert.Null(content.DataContext);
		});
	}

	[Fact]
	public void Showing_a_flyout_that_is_open_moves_it_through_Closing_and_Closed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var other = new Button { Content = "other" };
			h.Root.Children.Add(other);
			var flyout = NewFlyout();
			var log = new List<string>();
			flyout.Opening += (s, e) => log.Add("opening");
			flyout.Closed += (s, e) => log.Add("closed");
			flyout.ShowAt(h.Target);
			flyout.ShowAt(other);
			Assert.Same(other, flyout.Target);
			Assert.Equal(new[] { "opening", "closed", "opening" }, log);
			flyout.Hide();
		});
	}

	[Fact]
	public void Button_Flyout_opens_when_the_button_is_clicked()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			h.Target.Flyout = flyout;
			Assert.Same(flyout, h.Target.Flyout);
			Assert.False(flyout.IsOpen);
			((System.Windows.Controls.Button)h.Target.Peer).AutomationClick();
			Assert.True(flyout.IsOpen);
			Assert.Same(h.Target, flyout.Target);
			flyout.Hide();
		});
	}

	[Fact]
	public void AttachedFlyout_is_stored_and_ShowAttachedFlyout_shows_it_at_the_element()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			Assert.Null(FlyoutBase.GetAttachedFlyout(h.Root));
			FlyoutBase.SetAttachedFlyout(h.Root, flyout);
			Assert.Same(flyout, FlyoutBase.GetAttachedFlyout(h.Root));
			FlyoutBase.ShowAttachedFlyout(h.Root);
			Assert.True(flyout.IsOpen);
			Assert.Same(h.Root, flyout.Target);
			flyout.Hide();
			FlyoutBase.ShowAttachedFlyout(h.Target);
			Assert.False(flyout.IsOpen);
		});
	}

	[Fact]
	public void ContextFlyout_opens_at_the_pointer_on_RightTapped_and_marks_the_event_handled()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new Flyout { Content = new Border { Width = 40, Height = 20 } };
			h.Target.ContextFlyout = flyout;
			Assert.Same(flyout, h.Target.ContextFlyout);
			var outer = new Flyout { Content = new Border { Width = 40, Height = 20 } };
			h.Root.ContextFlyout = outer;

			var point = new Wpf.Point(7, 9);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, true);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, false);
			Assert.True(flyout.IsOpen);
			Assert.False(outer.IsOpen);
			Assert.Same(h.Target, flyout.Target);
			Settle(h, flyout);
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface!.Card!);
			Assert.Equal(target.X + 7, card.X, 1.5);
			Assert.Equal(target.Y + 9, card.Y, 1.5);
			flyout.Hide();
		});
	}

	[Fact]
	public void A_RightTapped_on_a_child_without_a_ContextFlyout_reaches_the_ancestor_flyout()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			h.Root.ContextFlyout = flyout;
			var point = new Wpf.Point(5, 5);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, true);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, false);
			Assert.True(flyout.IsOpen);
			Assert.Same(h.Root, flyout.Target);
			flyout.Hide();
		});
	}

	[Fact]
	public void ShowAt_with_options_uses_the_position_and_the_placement_of_the_options()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout(50, 20);
			flyout.ShowAt(h.Root, new FlyoutShowOptions { Position = new Point(60, 70), Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft });
			Settle(h, flyout);
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface!.Card!);
			var root = OverlayAssert.Bounds(h.Window, h.Root.Peer);
			Assert.Equal(root.X + 60, card.X, 1.5);
			Assert.Equal(root.Y + 70, card.Y, 1.5);
			flyout.Hide();
		});
	}

	[Fact]
	public void Escape_closes_a_flyout_only_while_it_is_the_topmost_overlay()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var lower = NewFlyout();
			var upper = NewFlyout();
			lower.ShowAt(h.Target);
			lower.Surface!.Card!.RaiseKeyDownForTest(WpfInput.Key.Escape);
			Assert.False(lower.IsOpen);

			lower.ShowAt(h.Target);
			var old = lower.Surface!.Card!;
			upper.ShowAt(h.Root);
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Escape);
			Assert.False(upper.IsOpen);
			Assert.True(lower.IsOpen);
			lower.Hide();
		});
	}

	[Fact]
	public void Flyout_and_ContextFlyout_set_through_SetValue_still_work()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			h.Target.SetValue(Button.FlyoutProperty, flyout);
			((System.Windows.Controls.Button)h.Target.Peer).AutomationClick();
			Assert.True(flyout.IsOpen);
			flyout.Hide();

			var context = NewFlyout();
			h.Root.SetValue(UIElement.ContextFlyoutProperty, context);
			var point = new Wpf.Point(5, 5);
			h.Root.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, true);
			h.Root.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, false);
			Assert.True(context.IsOpen);
			context.Hide();
		});
	}

	[Fact]
	public void A_Button_Flyout_set_through_a_binding_opens_on_click()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			var source = new Border { Tag = flyout };
			h.Target.SetBinding(Button.FlyoutProperty,
				new Microsoft.UI.Xaml.Data.Binding { Source = source, Path = new PropertyPath("Tag") });
			Assert.Same(flyout, h.Target.Flyout);
			((System.Windows.Controls.Button)h.Target.Peer).AutomationClick();
			Assert.True(flyout.IsOpen);
			flyout.Hide();
		});
	}

	[Fact]
	public void The_flyout_XamlRoot_is_the_host_while_it_is_open_and_FlyoutShowOptions_is_derivable()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			Assert.Null(flyout.XamlRoot);
			flyout.ShowAt(h.Target, new DerivedOptions());
			Assert.Same(h.XamlRoot, flyout.XamlRoot);
			flyout.Hide();
		});
	}

	sealed class DerivedOptions : FlyoutShowOptions
	{
	}
}
