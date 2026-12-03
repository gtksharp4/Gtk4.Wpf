using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// A visual state entered while the control is being built must reach the WPF peer in the default (Light) theme too:
/// the template binds the chrome's own Background after the state's setter held it, and that local write used to
/// push the base brush over the state's value (Dark hid it because the theme refresh re-pushed every effective value).
/// </summary>
public class StatePaintTests : GtkTestBase
{
	static (SolidColorBrush Layer, System.Windows.Media.SolidColorBrush Peer) ChromeBackground(ToggleButton t)
	{
		var chrome = (Border)FrameworkElement.FindNameIn(t.TemplateRoot!, "Chrome")!;
		return ((SolidColorBrush)chrome.Background, (System.Windows.Media.SolidColorBrush)((System.Windows.Controls.Border)chrome.Peer).Background!);
	}

	static void Show(ToggleButton button, ElementTheme theme, System.Action<Window> body)
	{
		var panel = new StackPanel { Margin = new Thickness(20) };
		panel.Children.Add(button);
		var root = new Grid { Width = 400, Height = 300, RequestedTheme = theme };
		root.Children.Add(panel);
		var window = new Window { NoActivate = true, Content = root };
		try
		{
			window.Activate();
			Pump(() => false, 500);
			body(window);
		}
		finally
		{
			window.Close();
		}
	}

	[Theory]
	[InlineData(ElementTheme.Light)]
	[InlineData(ElementTheme.Dark)]
	public void A_checked_toggle_button_paints_the_Checked_background_on_the_peer(ElementTheme theme)
	{
		Run(() =>
		{
			var toggle = new ToggleButton { Content = "Checked", IsChecked = true };
			Show(toggle, theme, _ =>
			{
				var (layer, peer) = ChromeBackground(toggle);
				Assert.Equal(layer.Color.R, peer.Color.R);
				Assert.Equal(layer.Color.G, peer.Color.G);
				Assert.Equal(layer.Color.B, peer.Color.B);
				Assert.Equal(layer.Color.A, peer.Color.A);
				// The accent fill of Checked is opaque; the Normal fill is the translucent control fill.
				Assert.Equal(255, peer.Color.A);
			});
		});
	}

	[Fact]
	public void A_disabled_toggle_button_paints_the_Disabled_background_on_the_peer_in_Light()
	{
		Run(() =>
		{
			var toggle = new ToggleButton { Content = "Disabled", IsEnabled = false };
			Show(toggle, ElementTheme.Light, _ =>
			{
				var (layer, peer) = ChromeBackground(toggle);
				Assert.Equal(layer.Color.A, peer.Color.A);
				Assert.Equal(layer.Color.R, peer.Color.R);
			});
		});
	}

	[Fact]
	public void A_local_write_under_a_held_overlay_leaves_the_effective_value_on_the_peer()
	{
		Run(() =>
		{
			var border = new Border();
			var held = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 1, 2, 3));
			var local = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 9, 9, 9));
			var owner = new object();
			border.SetOverlayValue(Border.BackgroundProperty, owner, held);
			border.Background = local;
			var peerBrush = (System.Windows.Media.SolidColorBrush)((System.Windows.Controls.Border)border.Peer).Background!;
			Assert.Equal((byte)3, peerBrush.Color.B);
			border.ClearOverlayValue(Border.BackgroundProperty, owner);
			peerBrush = (System.Windows.Media.SolidColorBrush)((System.Windows.Controls.Border)border.Peer).Background!;
			Assert.Equal((byte)9, peerBrush.Color.B);
		});
	}
}
