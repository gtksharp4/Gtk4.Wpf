using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>A panel or border with an explicit TextElement.Foreground passes the colour to descendants through GTK's inherited color.</summary>
public class PanelTextForegroundGtkTests : WpfGtkTestBase
{
	[Fact]
	public void A_panel_with_a_local_text_foreground_emits_color() => Run(() =>
	{
		var panel = new StackPanel();
		_ = panel.Widget;
		TextElement.SetForeground(panel, Brushes.Red);
		Assert.Contains("color: rgba(255,0,0", panel.AppearanceCss);
	});

	[Fact]
	public void Changing_the_panel_text_foreground_updates_the_css() => Run(() =>
	{
		var panel = new StackPanel();
		_ = panel.Widget;
		TextElement.SetForeground(panel, Brushes.Red);
		Assert.Contains("color: rgba(255,0,0", panel.AppearanceCss);
		TextElement.SetForeground(panel, Brushes.Blue);
		Assert.Contains("color: rgba(0,0,255", panel.AppearanceCss);
		Assert.DoesNotContain("rgba(255,0,0", panel.AppearanceCss);
	});

	[Fact]
	public void A_border_with_a_local_text_foreground_emits_color() => Run(() =>
	{
		var border = new Border { Background = Brushes.Lime };
		_ = border.Widget;
		TextElement.SetForeground(border, Brushes.Red);
		Assert.Contains("color: rgba(255,0,0", border.AppearanceCss);
	});

	[Fact]
	public void A_button_inside_the_panel_keeps_its_own_foreground_css() => Run(() =>
	{
		var panel = new StackPanel();
		_ = panel.Widget;
		var button = new Button { Content = "b", Foreground = Brushes.Green };
		_ = panel.Widget;
		panel.Children.Add(button);
		_ = button.Widget;
		TextElement.SetForeground(panel, Brushes.Red);
		Assert.DoesNotContain("rgba(255,0,0", button.AppearanceCss);
		Assert.Contains("color: rgba(0,128,0", button.AppearanceCss);
	});
}
