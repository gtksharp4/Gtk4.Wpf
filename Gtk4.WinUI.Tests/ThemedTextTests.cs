using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Text under an element with an explicit RequestedTheme, and the look of a bare Border: both reached the screen wrong
/// (black text on a Dark panel, a theme frame around every Border without a thickness).
/// </summary>
public class ThemedTextTests : GtkTestBase
{
	[Theory]
	[InlineData(ElementTheme.Dark, "color: rgba(255,255,255,1")]
	[InlineData(ElementTheme.Light, "color: rgba(0,0,0,0.89")]
	public void A_panel_with_a_RequestedTheme_puts_the_theme_text_colour_on_its_widget(ElementTheme theme, string expected)
	{
		Run(() =>
		{
			var text = new TextBlock { Text = "Themed" };
			var grid = new Grid { RequestedTheme = theme };
			grid.Children.Add(text);
			var window = new Window { NoActivate = true, Content = grid };
			try
			{
				window.Activate();
				Pump(() => grid.Peer.Widget.IsMapped);
				Assert.StartsWith(expected, ((System.Windows.UIElement)grid.Peer).AppearanceCss.Trim());
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_theme_colour_follows_a_change_of_RequestedTheme_on_a_panel()
	{
		Run(() =>
		{
			var grid = new Grid { RequestedTheme = ElementTheme.Light };
			grid.Children.Add(new TextBlock { Text = "Themed" });
			var window = new Window { NoActivate = true, Content = grid };
			try
			{
				window.Activate();
				Pump(() => grid.Peer.Widget.IsMapped);
				string light = grid.Peer.AppearanceCss;
				grid.RequestedTheme = ElementTheme.Dark;
				Assert.NotEqual(light, grid.Peer.AppearanceCss);
				grid.RequestedTheme = ElementTheme.Default;
				Assert.Equal(string.Empty, grid.Peer.AppearanceCss.Trim());
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_Border_without_a_thickness_draws_no_theme_frame()
	{
		Run(() =>
		{
			var border = new Border { Width = 40, Height = 40 };
			var window = new Window { NoActivate = true, Content = border };
			try
			{
				window.Activate();
				Pump(() => border.Peer.Widget.IsMapped);
				Assert.Contains("border-width: 0", border.Peer.AppearanceCss);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void A_Border_with_a_thickness_keeps_it()
	{
		Run(() =>
		{
			var border = new Border { Width = 40, Height = 40, BorderThickness = new Thickness(2) };
			var window = new Window { NoActivate = true, Content = border };
			try
			{
				window.Activate();
				Pump(() => border.Peer.Widget.IsMapped);
				Assert.DoesNotContain("border-width: 0;", border.Peer.AppearanceCss);
				Assert.Contains("border-width", border.Peer.AppearanceCss);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void The_layer_rasterises_text_in_greyscale()
	{
		Assert.True(System.Windows.WpfTextRaster.GreyscaleText);
	}
}
