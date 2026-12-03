using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>ContentDialog: the in-window modal, driven through the API and the buttons' click route.</summary>
public class ContentDialogTests : GtkTestBase
{
	sealed class CountingCommand : ICommand
	{
		public int Executed { get; private set; }

		public object? Parameter { get; private set; }

		public bool Can { get; set; } = true;

		public event EventHandler? CanExecuteChanged
		{
			add { }
			remove { }
		}

		public bool CanExecute(object? parameter) => Can;

		public void Execute(object? parameter)
		{
			Executed++;
			Parameter = parameter;
		}
	}

	static ContentDialog NewDialog(OverlayHarness h) => new ContentDialog
	{
		XamlRoot = h.XamlRoot,
		Title = "Delete file?",
		Content = new TextBlock { Text = "This cannot be undone." },
		PrimaryButtonText = "Delete",
		SecondaryButtonText = "Keep",
		CloseButtonText = "Cancel",
	};

	static Task<ContentDialogResult> Show(ContentDialog dialog) => dialog.ShowAsync().AsTask();

	[Fact]
	public void ShowAsync_without_a_XamlRoot_throws()
	{
		Run(() =>
		{
			var dialog = new ContentDialog { Title = "x", CloseButtonText = "Close" };
			var ex = Assert.Throws<InvalidOperationException>(() => dialog.ShowAsync());
			Assert.Contains("XamlRoot", ex.Message);
		});
	}

	[Fact]
	public void ShowAsync_puts_the_dialog_over_a_smoke_layer_and_returns_the_pressed_button()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			var log = new List<string>();
			dialog.Opened += (s, e) => log.Add("opened");
			var task = Show(dialog);
			Assert.False(task.IsCompleted);
			Assert.Equal(new[] { "opened" }, log);
			Assert.True(dialog.IsShown);
			Assert.Equal(2, h.Window.OverlayCount);
			var smoke = Assert.IsType<System.Windows.Media.SolidColorBrush>(dialog.Surface!.Layer!.Background);
			Assert.True(smoke.Color.A > 0 && smoke.Color.A < 255);

			dialog.ClickButton(ContentDialogButton.Primary);
			Assert.True(task.IsCompleted);
			Assert.Equal(ContentDialogResult.Primary, task.Result);
			Assert.False(dialog.IsShown);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void The_events_come_in_order_PrimaryButtonClick_Closing_Closed_and_the_task_completes_last()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			var log = new List<string>();
			Task<ContentDialogResult>? task = null;
			dialog.PrimaryButtonClick += (s, e) => log.Add("primary");
			dialog.Closing += (s, e) => log.Add("closing:" + e.Result);
			dialog.Closed += (s, e) => log.Add("closed:" + e.Result + ":" + task!.IsCompleted);
			task = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Primary);
			Assert.Equal(new[] { "primary", "closing:Primary", "closed:Primary:False" }, log);
			Assert.True(task.IsCompleted);
		});
	}

	[Fact]
	public void Secondary_and_close_buttons_return_their_results()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			var log = new List<string>();
			dialog.SecondaryButtonClick += (s, e) => log.Add("secondary");
			dialog.CloseButtonClick += (s, e) => log.Add("close");
			var task = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Secondary);
			Assert.Equal(ContentDialogResult.Secondary, task.Result);

			task = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Close);
			Assert.Equal(ContentDialogResult.None, task.Result);
			Assert.Equal(new[] { "secondary", "close" }, log);
		});
	}

	[Fact]
	public void Cancel_in_a_button_click_keeps_the_dialog_open()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			dialog.PrimaryButtonClick += (s, e) => e.Cancel = true;
			var closed = false;
			dialog.Closed += (s, e) => closed = true;
			var task = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Primary);
			Assert.False(task.IsCompleted);
			Assert.True(dialog.IsShown);
			Assert.False(closed);
			dialog.Hide();
			Assert.True(task.IsCompleted);
			Assert.Equal(ContentDialogResult.None, task.Result);
		});
	}

	[Fact]
	public void A_deferral_holds_the_close_until_it_is_completed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			ContentDialogButtonClickDeferral? deferral = null;
			bool cancel = false;
			dialog.PrimaryButtonClick += (s, e) =>
			{
				deferral = e.GetDeferral();
				e.Cancel = cancel;
			};
			var closing = 0;
			dialog.Closing += (s, e) => closing++;

			var task = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Primary);
			Assert.False(task.IsCompleted);
			Assert.Equal(0, closing);
			deferral!.Complete();
			Assert.True(task.IsCompleted);
			Assert.Equal(1, closing);
			Assert.Equal(ContentDialogResult.Primary, task.Result);

			cancel = true;
			task = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Primary);
			deferral!.Complete();
			Assert.False(task.IsCompleted);
			Assert.True(dialog.IsShown);
			dialog.Hide();
		});
	}

	[Fact]
	public void Cancelling_Closing_keeps_the_dialog_open_and_Hide_closes_it_with_None()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			bool veto = true;
			dialog.Closing += (s, e) => e.Cancel = veto;
			var task = Show(dialog);
			dialog.Hide();
			Assert.False(task.IsCompleted);
			veto = false;
			dialog.Hide();
			Assert.Equal(ContentDialogResult.None, task.Result);
		});
	}

	[Fact]
	public void Only_one_dialog_can_be_open_in_a_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var first = NewDialog(h);
			var second = NewDialog(h);
			var task = Show(first);
			var ex = Assert.Throws<InvalidOperationException>(() => second.ShowAsync());
			Assert.Contains("single ContentDialog", ex.Message);
			Assert.Throws<InvalidOperationException>(() => first.ShowAsync());
			first.Hide();
			Assert.True(task.IsCompleted);
			var again = Show(second);
			Assert.True(second.IsShown);
			second.Hide();
			Assert.True(again.IsCompleted);
		});
	}

	[Fact]
	public void The_dialog_chrome_follows_the_texts_and_the_enabled_flags()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = new ContentDialog
			{
				XamlRoot = h.XamlRoot,
				Title = "T",
				PrimaryButtonText = "OK",
				IsPrimaryButtonEnabled = false,
				DefaultButton = ContentDialogButton.Primary,
			};
			var task = Show(dialog);
			Assert.Equal(System.Windows.Visibility.Visible, dialog.PrimaryButtonPeer!.Visibility);
			Assert.Equal(System.Windows.Visibility.Collapsed, dialog.SecondaryButtonPeer!.Visibility);
			Assert.Equal(System.Windows.Visibility.Collapsed, dialog.CloseButtonPeer!.Visibility);
			Assert.False(dialog.PrimaryButtonPeer.IsEnabled);
			Assert.Equal("OK", dialog.PrimaryButtonPeer.Content);

			dialog.IsPrimaryButtonEnabled = true;
			dialog.CloseButtonText = "Close";
			Assert.True(dialog.PrimaryButtonPeer.IsEnabled);
			Assert.Equal(System.Windows.Visibility.Visible, dialog.CloseButtonPeer.Visibility);
			Assert.Equal("Close", dialog.CloseButtonPeer.Content);
			dialog.Hide();
			Assert.True(task.IsCompleted);
		});
	}

	[Fact]
	public void The_default_button_is_filled_with_the_accent_colour_and_the_others_are_not()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			dialog.DefaultButton = ContentDialogButton.Primary;
			var task = Show(dialog);
			Assert.NotNull(dialog.PrimaryButtonPeer!.Background);
			Assert.True(dialog.PrimaryButtonPeer.Background is System.Windows.Media.SolidColorBrush);
			Assert.Null(dialog.SecondaryButtonPeer!.Background);
			dialog.DefaultButton = ContentDialogButton.Secondary;
			Assert.Null(dialog.PrimaryButtonPeer.Background);
			Assert.NotNull(dialog.SecondaryButtonPeer.Background);
			dialog.Hide();
			Assert.True(task.IsCompleted);
		});
	}

	[Fact]
	public void Escape_closes_the_dialog_through_the_close_button_and_Enter_presses_the_default_button()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			dialog.DefaultButton = ContentDialogButton.Primary;
			var log = new List<string>();
			dialog.CloseButtonClick += (s, e) => log.Add("close");
			dialog.PrimaryButtonClick += (s, e) => log.Add("primary");

			var task = Show(dialog);
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Escape);
			Assert.Equal(ContentDialogResult.None, task.Result);

			task = Show(dialog);
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Enter);
			Assert.Equal(ContentDialogResult.Primary, task.Result);
			Assert.Equal(new[] { "close", "primary" }, log);
		});
	}

	[Fact]
	public void The_button_commands_run_with_their_parameters()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var command = new CountingCommand();
			var dialog = NewDialog(h);
			dialog.PrimaryButtonCommand = command;
			dialog.PrimaryButtonCommandParameter = "p";
			var task = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Primary);
			Assert.Equal(1, command.Executed);
			Assert.Equal("p", command.Parameter);

			command.Can = false;
			task = Show(dialog);
			dialog.ClickButton(ContentDialogButton.Primary);
			Assert.Equal(1, command.Executed);
			Assert.True(task.IsCompleted);
		});
	}

	[Fact]
	public void The_content_is_hosted_in_the_dialog_and_given_back_when_it_closes()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			var body = (TextBlock)dialog.Content;
			var task = Show(dialog);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, body.Peer)));
			Assert.NotNull(body.XamlRoot);
			dialog.Hide();
			Assert.True(task.IsCompleted);
			// The same dialog shows again with its content.
			var again = Show(dialog);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, body.Peer)));
			dialog.Hide();
			Assert.True(again.IsCompleted);
		});
	}

	[Fact]
	public void The_dialog_card_is_centered_in_the_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			var task = Show(dialog);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, dialog.CardPeer!)));
			var card = OverlayAssert.Bounds(h.Window, dialog.CardPeer!);
			var area = OverlayAssert.Bounds(h.Window, dialog.Surface!.Layer!);
			// GTK allocates whole pixels: an odd card height centers to a half pixel that is rounded down.
			Assert.Equal(area.X + (area.Width - card.Width) / 2, card.X, 0.5);
			Assert.Equal(area.Y + (area.Height - card.Height) / 2, card.Y, 0.5);
			dialog.Hide();
			Assert.True(task.IsCompleted);
		});
	}

	[Fact]
	public void The_smoke_layer_takes_the_picks_over_the_content_while_the_dialog_is_open()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			var task = Show(dialog);
			Assert.True(OverlayHarness.Pump(() => dialog.Surface!.Layer!.ActualWidth > 100));
			var window = h.Window.Peer.Widget;
			Assert.True(h.Target.Peer.Widget.ComputeBounds(window, out var b));
			var picked = window.Pick(b.X + 5, b.Y + 5, Gtk.PickFlags.Default);
			for (var w = picked; w != null; w = w.Parent)
				Assert.False(ReferenceEquals(w, h.Target.Peer.Widget), "the content was picked through the smoke");
			dialog.Hide();
			Assert.True(task.IsCompleted);
		});
	}

	[Fact]
	public void The_dialog_follows_the_requested_theme_of_the_window_content()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			h.Root.RequestedTheme = ElementTheme.Dark;
			var dialog = NewDialog(h);
			var task = Show(dialog);
			var dark = Assert.IsType<System.Windows.Media.SolidColorBrush>(dialog.CardPeer!.Background).Color;
			dialog.Hide();
			Assert.True(task.IsCompleted);

			h.Root.RequestedTheme = ElementTheme.Light;
			task = Show(dialog);
			var light = Assert.IsType<System.Windows.Media.SolidColorBrush>(dialog.CardPeer!.Background).Color;
			dialog.Hide();
			Assert.True(light.R > dark.R);
		});
	}

	[Fact]
	public void The_result_is_awaitable_like_the_projection_shape()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			IAsyncOperation<ContentDialogResult> operation = dialog.ShowAsync();
			Assert.Equal(AsyncStatus.Started, operation.Status);
			AsyncOperationCompletedHandler<ContentDialogResult>? handler = null;
			ContentDialogResult? seen = null;
			handler = (info, status) => seen = info.GetResults();
			operation.Completed = handler;
			dialog.ClickButton(ContentDialogButton.Secondary);
			Assert.Equal(AsyncStatus.Completed, operation.Status);
			Assert.Equal(ContentDialogResult.Secondary, seen);
			Assert.Equal(ContentDialogResult.Secondary, operation.GetResults());
		});
	}

	[Fact]
	public void Escape_closes_the_dialog_when_focus_is_on_the_element_that_opened_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			var task = Show(dialog);
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Escape);
			Assert.True(task.IsCompleted);
		});
	}

	[Fact]
	public void A_dialog_declared_in_the_page_is_hidden_until_shown_and_hosts_its_content_in_the_card()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var content = new TextBlock { Text = "Inline" };
			var dialog = new ContentDialog { Title = "T", Content = content, CloseButtonText = "Close" };
			h.Root.Children.Add(dialog);
			Assert.Equal(System.Windows.Visibility.Collapsed, dialog.Peer.Visibility);
			dialog.XamlRoot = h.XamlRoot;

			var task = Show(dialog);
			Assert.Equal(System.Windows.Visibility.Visible, dialog.Peer.Visibility);
			Assert.DoesNotContain(dialog.Peer, ((System.Windows.Controls.Panel)h.Root.Peer).Children.Cast<System.Windows.UIElement>());
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, content.Peer)));

			dialog.Hide();
			Assert.True(task.IsCompleted);
			Assert.Contains(dialog.Peer, ((System.Windows.Controls.Panel)h.Root.Peer).Children.Cast<System.Windows.UIElement>());
			Assert.Equal(System.Windows.Visibility.Collapsed, dialog.Peer.Visibility);
			Assert.Same(h.Root, dialog.Parent);
		});
	}

	[Fact]
	public void An_element_title_is_shown_in_the_dialog()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var title = new Border { Width = 60, Height = 20 };
			var dialog = NewDialog(h);
			dialog.Title = title;
			var task = Show(dialog);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, title.Peer)));
			Assert.Same(dialog, title.Parent);
			dialog.Hide();
			Assert.True(task.IsCompleted);
			Assert.Null(title.Parent);
		});
	}

	[Fact]
	public void Closing_the_window_completes_the_dialog_and_a_throwing_handler_does_not_wedge_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var dialog = NewDialog(h);
			dialog.CloseButtonClick += (s, e) => throw new InvalidOperationException("boom");
			var task = Show(dialog);
			Assert.Throws<InvalidOperationException>(() => dialog.ClickButton(ContentDialogButton.Close));
			Assert.False(task.IsCompleted);

			var other = NewDialog(h);
			Assert.Throws<InvalidOperationException>(() => { _ = other.ShowAsync(); });
			h.Window.Close();
			Assert.True(task.IsCompleted);
			Assert.Equal(ContentDialogResult.None, task.Result);
		});
	}
}
