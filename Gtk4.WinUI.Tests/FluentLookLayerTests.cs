using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;
using WpfC = System.Windows.Controls;
using WpfM = System.Windows.Media;

namespace Gtk4.WinUI.Tests;

/// <summary>The Fluent look of the input controls yields to style and visual-state values, not only local ones.</summary>
public class FluentLookLayerTests : GtkTestBase
{
	static SolidColorBrush Brush(byte r, byte g, byte b) => new SolidColorBrush(Windows.UI.Color.FromArgb(255, r, g, b));

	static WpfM.Color PeerForeground(Control control) =>
		((WpfM.SolidColorBrush)((WpfC.Control)control.Peer).Foreground).Color;

	[Fact]
	public void A_style_setter_and_a_visual_state_value_win_over_the_Fluent_look()
	{
		Run(() =>
		{
			var check = new CheckBox { Content = "c" };
			new StackPanel().Children.Add(check);
			var themed = PeerForeground(check);
			var style = new Style(typeof(CheckBox));
			style.Setters.Add(new Setter(Control.ForegroundProperty, Brush(255, 0, 0)));
			check.Style = style;
			Assert.Equal(WpfM.Colors.Red, PeerForeground(check));

			check.IsEnabled = false;
			check.IsEnabled = true;
			Assert.Equal(WpfM.Colors.Red, PeerForeground(check));

			var owner = new object();
			check.SetOverlayValue(Control.ForegroundProperty, owner, Brush(0, 0, 255));
			Assert.Equal(WpfM.Colors.Blue, PeerForeground(check));
			check.ClearOverlayValue(Control.ForegroundProperty, owner);
			Assert.Equal(WpfM.Colors.Red, PeerForeground(check));

			check.Style = null!;
			Assert.Equal(themed, PeerForeground(check));
		});
	}
}
