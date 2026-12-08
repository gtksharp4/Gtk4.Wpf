using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>The key tips drawn in access key display mode.</summary>
public class KeyTipTests : GtkTestBase
{
	static void Reset()
	{
		AccessKeyManager.ExitDisplayMode();
		AccessKeyManager.AreKeyTipsEnabled = true;
	}

	static void Press(UIElement root, WpfInput.Key key)
	{
		try
		{
			root.Peer.RaiseKeyDownForTest(key, WpfInput.ModifierKeys.None);
		}
		finally
		{
			WpfInput.Keyboard.SetKeyUp(key);
		}
	}

	static Wpf.Rect TipBounds(UIElement element)
	{
		Assert.True(LayoutHarness.Pump(() => KeyTipPresenter.BoundsOf(element) is { Width: > 4, Height: > 4 }),
			"The key tip was not laid out.");
		return KeyTipPresenter.BoundsOf(element)!.Value;
	}

	[Fact]
	public void Display_mode_draws_a_key_tip_with_the_access_key_over_the_element_and_removes_it_on_exit()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			try
			{
				h.Target.AccessKey = "F";
				var overlays = h.Window.OverlayCount;
				AccessKeyManager.EnterDisplayMode(h.XamlRoot);
				Assert.Same(h.Target, Assert.Single(KeyTipPresenter.Showing));
				Assert.Equal("F", KeyTipPresenter.TextOf(h.Target));
				Assert.Equal(overlays + 1, h.Window.OverlayCount);

				var tip = TipBounds(h.Target);
				var element = h.Window.RectInOverlay(h.Target.Peer, null);
				// Auto is Bottom: centred on the bottom edge of the element.
				Assert.InRange(tip.X + tip.Width / 2, element.X + element.Width / 2 - 1.5, element.X + element.Width / 2 + 1.5);
				Assert.InRange(tip.Y + tip.Height / 2, element.Bottom - 1.5, element.Bottom + 1.5);

				AccessKeyManager.ExitDisplayMode();
				Assert.Empty(KeyTipPresenter.Showing);
				Assert.Equal(overlays, h.Window.OverlayCount);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void The_placement_mode_target_and_offsets_decide_where_the_tip_is()
	{
		var target = new Wpf.Rect(100, 50, 80, 40);
		var size = new Wpf.Size(20, 10);
		Assert.Equal(new Wpf.Point(130, 85), KeyTipPresenter.Place(KeyTipPlacementMode.Auto, target, size, 0, 0));
		Assert.Equal(new Wpf.Point(130, 85), KeyTipPresenter.Place(KeyTipPlacementMode.Bottom, target, size, 0, 0));
		Assert.Equal(new Wpf.Point(130, 45), KeyTipPresenter.Place(KeyTipPlacementMode.Top, target, size, 0, 0));
		Assert.Equal(new Wpf.Point(90, 65), KeyTipPresenter.Place(KeyTipPlacementMode.Left, target, size, 0, 0));
		Assert.Equal(new Wpf.Point(170, 65), KeyTipPresenter.Place(KeyTipPlacementMode.Right, target, size, 0, 0));
		Assert.Equal(new Wpf.Point(130, 65), KeyTipPresenter.Place(KeyTipPlacementMode.Center, target, size, 0, 0));
		Assert.Equal(new Wpf.Point(125, 79), KeyTipPresenter.Place(KeyTipPlacementMode.Center, target, size, -5, 14));
	}

	[Fact]
	public void KeyTipPlacementMode_and_the_offsets_move_the_drawn_tip_and_Hidden_draws_none()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			try
			{
				h.Target.AccessKey = "X";
				h.Target.KeyTipPlacementMode = KeyTipPlacementMode.Center;
				h.Target.KeyTipHorizontalOffset = 10;
				h.Target.KeyTipVerticalOffset = -4;
				AccessKeyManager.EnterDisplayMode(h.XamlRoot);
				var tip = TipBounds(h.Target);
				var element = h.Window.RectInOverlay(h.Target.Peer, null);
				Assert.InRange(tip.X + tip.Width / 2, element.X + element.Width / 2 + 10 - 1.5,
					element.X + element.Width / 2 + 10 + 1.5);
				Assert.InRange(tip.Y + tip.Height / 2, element.Y + element.Height / 2 - 4 - 1.5,
					element.Y + element.Height / 2 - 4 + 1.5);
				AccessKeyManager.ExitDisplayMode();

				h.Target.KeyTipPlacementMode = KeyTipPlacementMode.Hidden;
				AccessKeyManager.EnterDisplayMode(h.XamlRoot);
				Assert.True(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Empty(KeyTipPresenter.Showing);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void KeyTipTarget_places_the_tip_against_another_element()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			try
			{
				var other = new Border
				{
					Width = 60,
					Height = 20,
					HorizontalAlignment = HorizontalAlignment.Left,
					VerticalAlignment = VerticalAlignment.Top,
					Margin = new Thickness(10, 10, 0, 0),
				};
				h.Root.Children.Add(other);
				OverlayHarness.Settle(other);
				h.Target.AccessKey = "T";
				h.Target.KeyTipTarget = other;
				h.Target.KeyTipPlacementMode = KeyTipPlacementMode.Center;
				AccessKeyManager.EnterDisplayMode(h.XamlRoot);
				var tip = TipBounds(h.Target);
				var element = h.Window.RectInOverlay(other.Peer, null);
				Assert.InRange(tip.X + tip.Width / 2, element.X + element.Width / 2 - 1.5, element.X + element.Width / 2 + 1.5);
				Assert.InRange(tip.Y + tip.Height / 2, element.Y + element.Height / 2 - 1.5, element.Y + element.Height / 2 + 1.5);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void Typing_narrows_the_tips_to_the_matching_elements_and_invoking_removes_them_all()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			try
			{
				var ab = new Button { AccessKey = "AB", Content = "ab" };
				var ac = new Button { AccessKey = "AC", Content = "ac" };
				var d = new Button { AccessKey = "D", Content = "d" };
				foreach (var b in new[] { ab, ac, d })
					h.Root.Children.Add(b);
				h.Target.AccessKey = "Z";
				AccessKeyManager.EnterDisplayMode(h.XamlRoot);
				Assert.Equal(4, KeyTipPresenter.Showing.Count);

				Press(h.Root, WpfInput.Key.A);
				Assert.True(KeyTipPresenter.Showing.OrderBy(e => e.AccessKey).SequenceEqual(new UIElement[] { ab, ac }));
				Assert.Equal("AB", KeyTipPresenter.TextOf(ab));

				Press(h.Root, WpfInput.Key.C);
				Assert.False(AccessKeyManager.IsDisplayModeEnabled);
				Assert.Empty(KeyTipPresenter.Showing);
			}
			finally
			{
				Reset();
			}
		});
	}

	[Fact]
	public void A_key_tip_does_not_take_hits_and_AreKeyTipsEnabled_false_draws_none()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			try
			{
				h.Target.AccessKey = "H";
				AccessKeyManager.EnterDisplayMode(h.XamlRoot);
				Assert.False(KeyTipPresenter.Showing.Count == 0);
				var card = KeyTipPresenter.CardOf(h.Target)!;
				Assert.False(card.IsHitTestVisible);
				Assert.True(LayoutHarness.Pump(() => card.Widget is { CanTarget: false }),
					"The key tip widget still takes hits.");
				AccessKeyManager.AreKeyTipsEnabled = false;
				Assert.Empty(KeyTipPresenter.Showing);
				AccessKeyManager.EnterDisplayMode(h.XamlRoot);
				Assert.Empty(KeyTipPresenter.Showing);
			}
			finally
			{
				Reset();
			}
		});
	}
}
