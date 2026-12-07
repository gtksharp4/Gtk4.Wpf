using System;
using System.Linq;
using Gtk4.WinUI.Tests;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Xunit;
using WpfMedia = System.Windows.Media;

namespace Gtk4.Uwp.Tests;

/// <summary>The brushes and the controls whose UWP shape differs from WinUI 3.</summary>
public sealed class ControlsTests : GtkTestBase
{
	[Fact]
	public void Reveal_brushes_are_flat_in_their_Color_or_the_FallbackColor()
	{
		Run(() =>
		{
			var background = new RevealBackgroundBrush { Color = Color.FromArgb(255, 10, 20, 30), FallbackColor = Colors.Red };
			var peer = (WpfMedia.SolidColorBrush)background.CreatePeerBrush()!;
			background.UpdatePeerBrush(peer);
			Assert.Equal(WpfMedia.Color.FromArgb(255, 10, 20, 30), peer.Color);
			background.AlwaysUseFallback = true;
			background.UpdatePeerBrush(peer);
			Assert.Equal(WpfMedia.Color.FromArgb(255, 255, 0, 0), peer.Color);
			Assert.IsAssignableFrom<RevealBrush>(new RevealBorderBrush());
			Assert.Equal(ApplicationTheme.Light, background.TargetTheme);
		});
	}

	[Fact]
	public void The_reveal_state_is_an_attached_value_that_defaults_to_Normal()
	{
		Run(() =>
		{
			var button = new Button();
			Assert.Equal(RevealBrushState.Normal, RevealBrush.GetState(button));
			RevealBrush.SetState(button, RevealBrushState.PointerOver);
			Assert.Equal(RevealBrushState.PointerOver, RevealBrush.GetState(button));
			Assert.Throws<ArgumentNullException>(() => RevealBrush.GetState(null!));
		});
	}

	[Fact]
	public void A_reveal_brush_paints_a_Border_background()
	{
		Run(() =>
		{
			var border = new Border { Width = 40, Height = 30, Background = new RevealBackgroundBrush { Color = Colors.Blue } };
			Assert.IsType<RevealBackgroundBrush>(border.Background);
			var peerBrush = ((System.Windows.Controls.Border)border.Peer).Background as WpfMedia.SolidColorBrush;
			Assert.NotNull(peerBrush);
			Assert.Equal(WpfMedia.Color.FromArgb(255, 0, 0, 255), peerBrush!.Color);
		});
	}

	[Fact]
	public void AcrylicBrush_stores_the_BackgroundSource()
	{
		Run(() =>
		{
			var brush = new AcrylicBrush();
			Assert.Equal(AcrylicBackgroundSource.HostBackdrop, brush.BackgroundSource);
			brush.BackgroundSource = AcrylicBackgroundSource.Backdrop;
			Assert.Equal(AcrylicBackgroundSource.Backdrop, brush.BackgroundSource);
		});
	}

	[Fact]
	public void The_command_bar_elements_split_the_overflow_members_into_ICommandBarElement2()
	{
		Run(() =>
		{
			ICommandBarElement[] elements =
				{ new AppBarButton(), new AppBarToggleButton(), new AppBarSeparator(), new AppBarElementContainer() };
			foreach (var element in elements)
			{
				var two = Assert.IsAssignableFrom<ICommandBarElement2>(element);
				two.DynamicOverflowOrder = 3;
				Assert.Equal(3, two.DynamicOverflowOrder);
				Assert.False(two.IsInOverflow);
			}
			// The interface of the first version has IsCompact only.
			Assert.Equal(new[] { "IsCompact" }, typeof(ICommandBarElement).GetProperties().Select(p => p.Name).ToArray());
		});
	}

	[Fact]
	public void A_CommandBar_moves_the_highest_order_element_to_overflow_through_ICommandBarElement2()
	{
		Run(() =>
		{
			var bar = new CommandBar { Width = 400 };
			var keep = new AppBarButton { Label = "keep" };
			var first = new AppBarButton { Label = "first" };
			bar.PrimaryCommands.Add(keep);
			bar.PrimaryCommands.Add(first);
			((ICommandBarElement2)first).DynamicOverflowOrder = 1;
			Assert.Equal(1, first.DynamicOverflowOrder);
			Assert.Equal(2, bar.PrimaryCommands.Count);
		});
	}

	[Fact]
	public void The_activation_state_has_the_UWP_members()
	{
		Assert.Equal(
			new[] { "None", "Deactivated", "ActivatedNotForeground", "ActivatedInForeground" },
			Enum.GetNames(typeof(global::Windows.UI.Input.InputActivationState)));
		Assert.False(Enum.IsDefined(typeof(global::Windows.UI.Xaml.Automation.Peers.AutomationControlType), 41));
	}

	[Fact]
	public void A_ContentDialog_without_a_XamlRoot_opens_over_Window_Current()
	{
		Run(() =>
		{
			var window = Window.Current;
			window.NoActivate = true;
			window.Content = new Grid { Width = 400, Height = 300 };
			window.Activate();
			try
			{
				Assert.True(Pump(() => window.Visible));
				var dialog = new ContentDialog { Title = "Title", Content = "Body", CloseButtonText = "Close" };
				Assert.Null(dialog.XamlRoot);
				var result = dialog.ShowAsync().AsTask();
				Assert.True(dialog.IsShown);
				var second = new ContentDialog { Title = "Second", CloseButtonText = "Close" };
				Assert.Throws<InvalidOperationException>(() => second.ShowAsync());
				dialog.Hide();
				Assert.True(Pump(() => result.IsCompleted));
				Assert.Equal(ContentDialogResult.None, result.Result);
				Assert.False(dialog.IsShown);
			}
			finally
			{
				window.Close();
			}
		});
	}
}
