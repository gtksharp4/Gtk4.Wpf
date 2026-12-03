using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>ContentDialog: reuse, live property changes, layout limits and theme.</summary>
public class ContentDialogDepthTests : GtkTestBase
{
	static ContentDialog Dialog(OverlayHarness h, string? primary = "OK", string? secondary = null, string? close = "Cancel") =>
		new ContentDialog
		{
			XamlRoot = h.XamlRoot,
			Title = "Title",
			Content = new TextBlock { Text = "Body" },
			PrimaryButtonText = primary!,
			SecondaryButtonText = secondary!,
			CloseButtonText = close!,
		};

	static Task<ContentDialogResult> Show(ContentDialog dialog) => dialog.ShowAsync().AsTask();

	[Fact]
	public void The_same_dialog_can_be_shown_again_after_it_closed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h);
			var first = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Primary);
			Assert.Equal(ContentDialogResult.Primary, first.Result);
			var second = Show(dialog);
			Assert.False(second.IsCompleted);
			dialog.ClickButton(ContentDialogButton.Close);
			Assert.Equal(ContentDialogResult.None, second.Result);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void Hide_on_a_dialog_that_is_not_shown_does_nothing()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h);
			var closed = 0;
			dialog.Closed += (s, e) => closed++;
			dialog.Hide();
			Assert.Equal(0, closed);
			Assert.False(dialog.IsShown);
		});
	}

	[Fact]
	public void A_cancelled_button_click_keeps_the_dialog_and_a_later_click_closes_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h);
			var cancel = true;
			dialog.PrimaryButtonClick += (s, e) => e.Cancel = cancel;
			var task = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Primary);
			Assert.False(task.IsCompleted);
			Assert.True(dialog.IsShown);
			cancel = false;
			dialog.ClickButton(ContentDialogButton.Primary);
			Assert.Equal(ContentDialogResult.Primary, task.Result);
		});
	}

	[Fact]
	public void Changing_the_button_texts_while_open_updates_which_buttons_exist()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h, primary: "OK", secondary: null, close: "Cancel");
			_ = Show(dialog);
			Assert.NotNull(dialog.PrimaryButtonPeer);
			Assert.True(dialog.SecondaryButtonPeer == null || !dialog.SecondaryButtonPeer.IsVisible);
			dialog.SecondaryButtonText = "Later";
			Assert.True(dialog.SecondaryButtonPeer!.IsVisible);
			dialog.PrimaryButtonText = "";
			Assert.True(dialog.PrimaryButtonPeer == null || !dialog.PrimaryButtonPeer.IsVisible);
			dialog.Hide();
		});
	}

	[Fact]
	public void Enter_presses_the_secondary_button_when_it_is_the_default()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h, "Yes", "No", "Cancel");
			dialog.DefaultButton = ContentDialogButton.Secondary;
			var task = Show(dialog);
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Enter);
			Assert.Equal(ContentDialogResult.Secondary, task.Result);
		});
	}

	[Fact]
	public void Enter_does_nothing_without_a_default_button()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h);
			var task = Show(dialog);
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Enter);
			Assert.False(task.IsCompleted);
			dialog.Hide();
		});
	}

	[Fact]
	public void A_disabled_primary_button_is_not_pressed_by_Enter()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h);
			dialog.DefaultButton = ContentDialogButton.Primary;
			dialog.IsPrimaryButtonEnabled = false;
			var task = Show(dialog);
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Enter);
			Assert.False(task.IsCompleted);
			dialog.IsPrimaryButtonEnabled = true;
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Enter);
			Assert.Equal(ContentDialogResult.Primary, task.Result);
		});
	}

	[Fact]
	public void The_card_is_at_most_548_wide_and_FullSizeDesired_makes_it_taller()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(900, 700);
			var dialog = Dialog(h);
			dialog.Content = new Border { Width = 2000, Height = 20 };
			_ = Show(dialog);
			Assert.True(OverlayHarness.Pump(() => dialog.CardPeer!.ActualWidth > 0));
			Assert.True(dialog.CardPeer!.ActualWidth <= 548.5);
			var normal = dialog.CardPeer.ActualHeight;
			dialog.Hide();
			dialog.FullSizeDesired = true;
			_ = Show(dialog);
			Assert.True(OverlayHarness.Pump(() => dialog.CardPeer!.ActualHeight > normal + 20));
			dialog.Hide();
		});
	}

	[Fact]
	public void Short_content_takes_its_natural_height_without_scrolling()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(800, 600);
			var dialog = Dialog(h);
			var lines = new StackPanel();
			for (var i = 0; i < 4; i++)
				lines.Children.Add(new TextBlock { Text = "Line " + i });
			dialog.Content = lines;
			_ = Show(dialog);
			Assert.True(OverlayHarness.Pump(() => lines.Peer.ActualHeight > 0));
			var scroller = (System.Windows.Controls.ScrollViewer)((System.Windows.Controls.Grid)dialog.CardPeer!.Child!)
				.Children[0];
			Assert.Equal(0, scroller.ScrollableHeight, 1);
			Assert.True(scroller.ActualHeight >= lines.Peer.ActualHeight - 1);
			dialog.Hide();
		});
	}

	[Fact]
	public void Tall_content_does_not_push_the_card_out_of_the_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 400);
			var dialog = Dialog(h);
			dialog.Content = new Border { Height = 3000 };
			_ = Show(dialog);
			Assert.True(OverlayHarness.Pump(() => dialog.CardPeer!.ActualHeight > 0));
			Assert.True(dialog.CardPeer!.ActualHeight <= 400);
			var window = h.Window;
			var footer = OverlayAssert.Bounds(window, dialog.PrimaryButtonPeer!);
			Assert.True(footer.Bottom <= 400.5, "footer buttons are outside the window");
			dialog.Hide();
		});
	}

	[Fact]
	public void The_requested_theme_of_the_dialog_decides_its_card_each_time_it_is_shown()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h);
			dialog.RequestedTheme = ElementTheme.Light;
			_ = Show(dialog);
			string Fill() => (dialog.CardPeer!.Background as System.Windows.Media.SolidColorBrush)?.Color.ToString() ?? "none";
			var light = Fill();
			dialog.Hide();
			dialog.RequestedTheme = ElementTheme.Dark;
			_ = Show(dialog);
			Assert.NotEqual(light, Fill());
			dialog.Hide();
		});
	}

	[Fact]
	public void Opened_comes_after_the_dialog_is_in_the_window_and_Closed_after_it_left()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h);
			var seen = new List<string>();
			dialog.Opened += (s, e) => seen.Add("opened:" + h.Window.OverlayCount);
			dialog.Closed += (s, e) => seen.Add("closed:" + h.Window.OverlayCount);
			_ = Show(dialog);
			dialog.Hide();
			Assert.Equal(new[] { "opened:2", "closed:0" }, seen);
		});
	}

	[Fact]
	public void A_second_dialog_in_another_window_can_be_open_at_the_same_time()
	{
		Run(() =>
		{
			using var one = new OverlayHarness();
			using var two = new OverlayHarness();
			var first = Dialog(one);
			var second = Dialog(two);
			var a = Show(first);
			var b = Show(second);
			Assert.False(b.IsCompleted);
			first.Hide();
			second.Hide();
			Assert.Equal(ContentDialogResult.None, a.Result);
			Assert.Equal(ContentDialogResult.None, b.Result);
		});
	}

	[Fact]
	public void The_title_and_content_can_be_changed_while_the_dialog_is_open()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = Dialog(h);
			_ = Show(dialog);
			var body = new TextBlock { Text = "new body" };
			dialog.Content = body;
			dialog.Title = "New title";
			Assert.True(OverlayHarness.Pump(() => body.Peer.IsLoaded));
			Assert.Same(body, dialog.Content);
			dialog.Hide();
			Assert.Same(body, dialog.Content);
		});
	}
}
