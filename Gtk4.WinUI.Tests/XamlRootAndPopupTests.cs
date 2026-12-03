using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Shapes;
using Windows.Graphics;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>XamlRoot and Popup: the window host and the overlay area it provides.</summary>
public class XamlRootAndPopupTests : GtkTestBase
{
	[Fact]
	public void XamlRoot_is_null_outside_a_window_and_shared_by_the_elements_inside()
	{
		Run(() =>
		{
			var lonely = new Button();
			Assert.Null(lonely.XamlRoot);
			using var h = new OverlayHarness();
			var root = h.Target.XamlRoot;
			Assert.NotNull(root);
			Assert.Same(root, h.Root.XamlRoot);
			Assert.Same(root, h.Target.XamlRoot);
			Assert.Same(h.Root, root.Content);
			Assert.Equal(1.0, root.RasterizationScale);
			Assert.True(root.IsHostVisible);
			Assert.True(root.Size.Width > 0 && root.Size.Height > 0);
		});
	}

	[Fact]
	public void XamlRoot_can_be_set_for_an_element_that_is_not_in_a_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = new ContentDialog();
			Assert.Null(dialog.XamlRoot);
			dialog.XamlRoot = h.XamlRoot;
			Assert.Same(h.XamlRoot, dialog.XamlRoot);
		});
	}

	[Fact]
	public void XamlRoot_Changed_is_raised_when_the_host_is_hidden()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var root = h.XamlRoot;
			int raised = 0;
			root.Changed += (s, e) =>
			{
				Assert.Same(root, s);
				raised++;
			};
			h.Window.AppWindow.Hide();
			Assert.True(OverlayHarness.Pump(() => !root.IsHostVisible));
			Assert.True(raised > 0);
		});
	}

	[Fact]
	public void Popup_opens_at_its_offsets_and_raises_Opened_then_Closed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var log = new List<string>();
			var child = new Border { Width = 80, Height = 40 };
			var popup = new Popup { Child = child, HorizontalOffset = 30, VerticalOffset = 50, XamlRoot = h.XamlRoot };
			popup.Opened += (s, e) => log.Add("opened");
			popup.Closed += (s, e) => log.Add("closed");
			Assert.False(popup.IsOpen);

			popup.IsOpen = true;
			Assert.True(popup.IsOpen);
			Assert.Equal(1, h.Window.OverlayCount);
			Assert.Equal(new[] { "opened" }, log);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, child.Peer)));
			var origin = OverlayAssert.Bounds(h.Window, popup.Surface!.Card!);
			Assert.Equal(30, origin.X, 1);
			Assert.Equal(50, origin.Y, 1);

			popup.IsOpen = false;
			Assert.Equal(0, h.Window.OverlayCount);
			Assert.Equal(new[] { "opened", "closed" }, log);
		});
	}

	[Fact]
	public void Opening_a_popup_that_is_in_no_window_throws_and_leaves_it_closed()
	{
		Run(() =>
		{
			var popup = new Popup { Child = new Border() };
			Assert.Throws<InvalidOperationException>(() => popup.IsOpen = true);
			Assert.False(popup.IsOpen);
		});
	}

	[Fact]
	public void Popup_is_placed_next_to_its_PlacementTarget()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var child = new Border { Width = 60, Height = 20 };
			var popup = new Popup
			{
				Child = child,
				PlacementTarget = h.Target,
				DesiredPlacement = PopupPlacementMode.Bottom,
				XamlRoot = h.XamlRoot,
			};
			popup.IsOpen = true;
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, child.Peer)));
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			var at = OverlayAssert.Bounds(h.Window, popup.Surface!.Card!);
			Assert.Equal(PopupPlacementMode.Bottom, popup.ActualPlacement);
			Assert.Equal(target.Bottom, at.Y, 1);
			Assert.Equal(target.X + (target.Width - 60) / 2, at.X, 1);
		});
	}

	[Fact]
	public void A_light_dismiss_popup_closes_when_the_area_outside_it_is_pressed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var popup = new Popup
			{
				Child = new Border { Width = 40, Height = 40 },
				IsLightDismissEnabled = true,
				XamlRoot = h.XamlRoot,
			};
			popup.IsOpen = true;
			var layer = popup.Surface!.Layer;
			Assert.NotNull(layer);
			layer!.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(5, 5), 1, true);
			Assert.False(popup.IsOpen);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void A_popup_without_light_dismiss_has_no_layer_over_the_content()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var popup = new Popup { Child = new Border { Width = 40, Height = 40 }, XamlRoot = h.XamlRoot };
			popup.IsOpen = true;
			Assert.Null(popup.Surface!.Layer);
			Assert.True(popup.IsOpen);
		});
	}

	[Fact]
	public void Content_set_after_an_overlay_exists_is_shown_below_it_and_replaces_the_old_content()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var root = h.XamlRoot;
			var popup = new Popup { Child = new Border { Width = 40, Height = 40 }, XamlRoot = h.XamlRoot };
			popup.IsOpen = true;
			var replacement = new Grid();
			h.Window.Content = replacement;
			Assert.Equal(1, h.Window.OverlayCount);
			Assert.Same(replacement, root.Content);
			Assert.Null(h.Root.Peer.Parent);
			popup.IsOpen = false;
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}
}

/// <summary>The overlay area must not swallow input meant for the content below it.</summary>
public class OverlayPickingTests : GtkTestBase
{
	static bool PicksTarget(OverlayHarness h)
	{
		var window = h.Window.Peer.Widget;
		Assert.True(h.Target.Peer.Widget.ComputeBounds(window, out var b));
		var picked = window.Pick(b.X + b.Width / 2, b.Y + b.Height / 2, Gtk.PickFlags.Default);
		for (var w = picked; w != null; w = w.Parent)
			if (ReferenceEquals(w, h.Target.Peer.Widget))
				return true;
		return false;
	}

	[Fact]
	public void The_content_is_still_picked_while_an_overlay_without_a_layer_is_open()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			Assert.True(PicksTarget(h));
			var popup = new Popup { Child = new Border { Width = 40, Height = 20 }, XamlRoot = h.XamlRoot };
			popup.IsOpen = true;
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, popup.Surface!.Card!)));
			Assert.True(PicksTarget(h));
		});
	}

	[Fact]
	public void A_transparent_light_dismiss_layer_also_takes_the_picks_over_the_content()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var popup = new Popup
			{
				Child = new Border { Width = 40, Height = 20 },
				IsLightDismissEnabled = true,
				XamlRoot = h.XamlRoot,
			};
			popup.IsOpen = true;
			Assert.True(OverlayHarness.Pump(() => popup.Surface!.Layer!.ActualWidth > 100));
			Assert.False(PicksTarget(h));
		});
	}

	[Fact]
	public void The_content_is_not_picked_while_a_light_dismiss_layer_covers_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var popup = new Popup
			{
				Child = new Border { Width = 40, Height = 20 },
				IsLightDismissEnabled = true,
				LightDismissOverlayMode = LightDismissOverlayMode.On,
				XamlRoot = h.XamlRoot,
			};
			popup.IsOpen = true;
			Assert.True(OverlayHarness.Pump(() => popup.Surface!.Layer!.ActualWidth > 100));
			Assert.False(PicksTarget(h));
			popup.IsOpen = false;
			Assert.True(OverlayHarness.Pump(() => PicksTarget(h)));
		});
	}

	[Fact]
	public void A_popup_in_the_tree_is_placed_at_its_own_position_plus_the_offsets()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var child = new Border { Width = 50, Height = 30 };
			var popup = new Popup
			{
				Child = child, HorizontalOffset = 10, VerticalOffset = 6,
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(70, 90, 0, 0),
			};
			h.Root.Children.Add(popup);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, h.Target.Peer)));
			Assert.True(OverlayHarness.Pump(() => popup.Peer.HasBackingWidget && popup.Peer.Widget.IsMapped));
			popup.IsOpen = true;
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, child.Peer)));
			var origin = OverlayAssert.Bounds(h.Window, popup.Surface!.Card!);
			Assert.Equal(80, origin.X, 1.5);
			Assert.Equal(96, origin.Y, 1.5);
			popup.IsOpen = false;
		});
	}
}
