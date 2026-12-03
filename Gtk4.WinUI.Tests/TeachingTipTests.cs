using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class TeachingTipTests : GtkTestBase
{
	static TeachingTip Tip(OverlayHarness h, FrameworkElement? target, bool lightDismiss = false)
	{
		var tip = new TeachingTip
		{
			Title = "Title", Subtitle = "Sub", Target = target!, IsLightDismissEnabled = lightDismiss,
			CloseButtonContent = "Got it",
		};
		h.Root.Children.Add(tip);
		OverlayHarness.Settle(h.Target);
		return tip;
	}

	static IEnumerable<DependencyObject> Walk(DependencyObject root)
	{
		yield return root;
		if (root is not FrameworkElement element)
			yield break;
		foreach (var child in element.LogicalChildrenForTests())
			foreach (var d in Walk(child))
				yield return d;
	}

	static void Log(TeachingTip tip, List<string> log)
	{
		tip.Closing += (s, e) => log.Add("closing:" + e.Reason);
		tip.Closed += (s, e) => log.Add("closed:" + e.Reason);
		tip.CloseButtonClick += (s, e) => log.Add("closebutton");
		tip.ActionButtonClick += (s, e) => log.Add("action");
	}

	[Fact]
	public void IsOpen_shows_the_tip_with_title_subtitle_content_and_buttons_in_the_overlay()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = Tip(h, h.Target);
			tip.Content = new TextBlock { Text = "Body text" };
			tip.ActionButtonContent = "Do it";
			Assert.False(tip.TipPopup.IsOpen);
			tip.IsOpen = true;
			Assert.True(tip.TipPopup.IsOpen);
			Assert.Equal(1, h.Window.OverlayCount);
			var texts = Walk(tip).OfType<TextBlock>().Select(t => t.Text).ToList();
			Assert.Contains("Title", texts);
			Assert.Contains("Sub", texts);
			Assert.Contains("Body text", texts);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, tip.TipPopup.Surface!.Card!)));
			Assert.True(tip.ActionButton.Peer.Widget.IsMapped);
			Assert.True(tip.CloseButton.Peer.Widget.IsMapped);
			var action = OverlayAssert.Bounds(h.Window, tip.ActionButton.Peer);
			var close = OverlayAssert.Bounds(h.Window, tip.CloseButton.Peer);
			Assert.True(action.X < close.X, "the action button comes first");
			tip.IsOpen = false;
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void PreferredPlacement_puts_the_tip_above_or_below_or_beside_the_target()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(700, 600);
			var tip = Tip(h, h.Target);
			tip.PreferredPlacement = TeachingTipPlacementMode.Bottom;
			tip.IsOpen = true;
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, tip.TipPopup.Surface!.Card!)));
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			var card = OverlayAssert.Bounds(h.Window, tip.TipPopup.Surface!.Card!);
			Assert.True(card.Y >= target.Bottom - 2, $"below: {card} {target}");

			tip.PreferredPlacement = TeachingTipPlacementMode.Top;
			Assert.True(OverlayHarness.Pump(() =>
				OverlayAssert.Bounds(h.Window, tip.TipPopup.Surface!.Card!).Bottom <= target.Top + 2),
				$"above: {OverlayAssert.Bounds(h.Window, tip.TipPopup.Surface!.Card!)} {target}");

			tip.PreferredPlacement = TeachingTipPlacementMode.Right;
			Assert.True(OverlayHarness.Pump(() =>
				OverlayAssert.Bounds(h.Window, tip.TipPopup.Surface!.Card!).X >= target.Right - 2));
			tip.IsOpen = false;
		});
	}

	[Fact]
	public void Without_a_target_the_tip_sits_at_the_bottom_centre_of_the_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = Tip(h, null);
			tip.IsOpen = true;
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, tip.TipPopup.Surface!.Card!)));
			var card = OverlayAssert.Bounds(h.Window, tip.TipPopup.Surface!.Card!);
			var overlay = h.Window.OverlaySize;
			Assert.True(System.Math.Abs(card.X + card.Width / 2 - overlay.Width / 2) < 8, $"{card} in {overlay}");
			Assert.True(card.Bottom > overlay.Height - 80, $"{card} in {overlay}");
			tip.IsOpen = false;
		});
	}

	[Fact]
	public void The_close_button_raises_CloseButtonClick_Closing_and_Closed_with_the_reason()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = Tip(h, h.Target);
			var log = new List<string>();
			Log(tip, log);
			tip.CloseButtonCommand = new Command(p => log.Add("command:" + p));
			tip.CloseButtonCommandParameter = "p";
			tip.IsOpen = true;
			((System.Windows.Controls.Button)tip.CloseButton.Peer).AutomationClick();
			Assert.False(tip.IsOpen);
			Assert.False(tip.TipPopup.IsOpen);
			Assert.Equal(new[] { "closebutton", "command:p", "closing:CloseButton", "closed:CloseButton" }, log);
		});
	}

	[Fact]
	public void A_tip_without_CloseButtonContent_and_light_dismiss_shows_a_corner_X_that_closes_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = new TeachingTip { Title = "Only a title", Target = h.Target };
			h.Root.Children.Add(tip);
			OverlayHarness.Settle(h.Target);
			var log = new List<string>();
			Log(tip, log);
			tip.IsOpen = true;
			Assert.True(tip.AlternateCloseButton.Peer.Widget.IsMapped);
			Assert.False(tip.CloseButton.Peer.Widget.IsMapped);
			((System.Windows.Controls.Button)tip.AlternateCloseButton.Peer).AutomationClick();
			Assert.False(tip.IsOpen);
			Assert.Equal(new[] { "closebutton", "closing:CloseButton", "closed:CloseButton" }, log);

			tip.CloseButtonContent = "Got it";
			Assert.Equal(Wpf.Visibility.Collapsed, tip.AlternateCloseButton.Peer.Visibility);
			tip.CloseButtonContent = null!;
			tip.IsLightDismissEnabled = true;
			Assert.Equal(Wpf.Visibility.Collapsed, tip.AlternateCloseButton.Peer.Visibility);
		});
	}

	sealed class Command : WpfInput.ICommand
	{
		readonly System.Action<object?> _run;

		public Command(System.Action<object?> run)
		{
			_run = run;
		}

		public event System.EventHandler? CanExecuteChanged
		{
			add { }
			remove { }
		}

		public bool CanExecute(object? parameter) => true;

		public void Execute(object? parameter) => _run(parameter);
	}

	[Fact]
	public void Programmatic_close_reports_Programmatic_and_Closing_can_cancel_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = Tip(h, h.Target);
			var log = new List<string>();
			Log(tip, log);
			tip.IsOpen = true;
			bool cancel = true;
			tip.Closing += (s, e) => e.Cancel = cancel;
			tip.IsOpen = false;
			Assert.True(tip.IsOpen, "cancelled: still open");
			Assert.True(tip.TipPopup.IsOpen);
			Assert.Equal(new[] { "closing:Programmatic" }, log);

			cancel = false;
			log.Clear();
			tip.IsOpen = false;
			Assert.False(tip.TipPopup.IsOpen);
			Assert.Equal(new[] { "closing:Programmatic", "closed:Programmatic" }, log);
		});
	}

	[Fact]
	public void Light_dismiss_closes_with_the_LightDismiss_reason_and_a_cancel_keeps_the_tip()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = Tip(h, h.Target, lightDismiss: true);
			var log = new List<string>();
			Log(tip, log);
			tip.IsOpen = true;
			var press = () => tip.TipPopup.Surface!.Layer!.RaiseMouseButton(
				WpfInput.MouseButton.Left, new Wpf.Point(2, 2), 1, true);
			bool cancel = true;
			tip.Closing += (s, e) => e.Cancel = cancel;
			press();
			Assert.True(tip.IsOpen);
			Assert.True(tip.TipPopup.IsOpen, "the cancelled dismissal reopened the popup");
			Assert.Equal(new[] { "closing:LightDismiss" }, log);

			cancel = false;
			log.Clear();
			press();
			Assert.False(tip.IsOpen);
			Assert.False(tip.TipPopup.IsOpen);
			Assert.Equal(new[] { "closing:LightDismiss", "closed:LightDismiss" }, log);
		});
	}

	[Fact]
	public void Without_light_dismiss_a_press_outside_does_not_close_the_tip()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = Tip(h, h.Target, lightDismiss: false);
			tip.IsOpen = true;
			Assert.Null(tip.TipPopup.Surface!.Layer);
			Assert.True(tip.IsOpen);
			tip.IsLightDismissEnabled = true;
			Assert.True(tip.TipPopup.IsLightDismissEnabled);
			tip.IsOpen = false;
		});
	}

	[Fact]
	public void The_action_button_raises_ActionButtonClick_and_runs_its_command_without_closing()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = Tip(h, h.Target);
			tip.ActionButtonContent = "Act";
			var log = new List<string>();
			Log(tip, log);
			tip.ActionButtonCommand = new Command(p => log.Add("command:" + p));
			tip.ActionButtonCommandParameter = 7;
			tip.IsOpen = true;
			((System.Windows.Controls.Button)tip.ActionButton.Peer).AutomationClick();
			Assert.True(tip.IsOpen);
			Assert.Equal(new[] { "action", "command:7" }, log);
			tip.IsOpen = false;
		});
	}

	[Fact]
	public void IsOpen_set_before_the_tip_is_in_a_window_opens_it_once_loaded()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = new TeachingTip { Title = "Early", Target = h.Target, IsOpen = true };
			Assert.False(tip.TipPopup.IsOpen);
			h.Root.Children.Add(tip);
			Assert.True(OverlayHarness.Pump(() => tip.TipPopup.IsOpen));
			Assert.True(tip.IsOpen);
			tip.IsOpen = false;
		});
	}

	[Fact]
	public void HeroContent_and_Content_templates_show_and_the_stored_properties_keep_their_values()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 500);
			var tip = Tip(h, h.Target);
			var hero = new Border { Height = 40, Name = "Hero" };
			tip.HeroContent = hero;
			tip.HeroContentPlacement = TeachingTipHeroContentPlacementMode.Bottom;
			tip.TailVisibility = TeachingTipTailVisibility.Collapsed;
			tip.IconSource = new SymbolIconSource { Symbol = Symbol.Help };
			tip.IsOpen = true;
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, hero.Peer)));
			Assert.Same(hero, tip.HeroContent);
			Assert.Equal(TeachingTipTailVisibility.Collapsed, tip.TailVisibility);
			var card = OverlayAssert.Bounds(h.Window, tip.TipPopup.Surface!.Card!);
			var heroBounds = OverlayAssert.Bounds(h.Window, hero.Peer);
			Assert.True(heroBounds.Bottom >= card.Bottom - 40, "the hero sits at the bottom");
			tip.IsOpen = false;
		});
	}
}
