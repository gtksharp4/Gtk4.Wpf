using System.Windows.Media;
using Xunit;

namespace System.Windows;

/// <summary>An unstyled Window paints WPF's WindowBrush (white) and its text defaults to WindowTextBrush (black).</summary>
public class WindowDefaultColorTests : WpfGtkTestBase
{
	[Fact]
	public void Unstyled_window_background_is_white() => Run(() =>
	{
		Themes.Generic.Reset();
		var w = new Window();
		_ = w.Widget;
		var brush = Assert.IsType<SolidColorBrush>(w.Background);
		Assert.Equal(Colors.White, brush.Color);
		Assert.Contains("background-color: rgba(255,255,255,1);", w.AppearanceCss);
	});

	[Fact]
	public void Unstyled_window_text_is_black_and_reaches_children() => Run(() =>
	{
		Themes.Generic.Reset();
		var w = new Window { Content = new System.Windows.Controls.TextBlock { Text = "x" } };
		_ = w.Widget;
		Assert.Contains("color: rgba(0,0,0,1);", w.AppearanceCss);
		var text = (System.Windows.Controls.TextBlock)w.Content;
		var inherited = Assert.IsType<SolidColorBrush>(text.Foreground);
		Assert.Equal(Colors.Black, inherited.Color);
	});

	[Fact]
	public void Explicit_window_colors_win() => Run(() =>
	{
		Themes.Generic.Reset();
		var w = new Window { Background = Brushes.Red, Foreground = Brushes.Blue };
		_ = w.Widget;
		Assert.Contains("rgba(255,0,0,1)", w.AppearanceCss);
		Assert.Contains("color: rgba(0,0,255,1);", w.AppearanceCss);
		Assert.DoesNotContain("rgba(255,255,255,1)", w.AppearanceCss);
	});

	[Fact]
	public void Transparent_window_is_not_covered_by_the_default_white() => Run(() =>
	{
		Themes.Generic.Reset();
		var w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true };
		_ = w.Widget;
		Assert.EndsWith("background: transparent;", w.AppearanceCss);
	});
}
