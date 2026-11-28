using System.Linq;
using System.Windows.Controls;
using System.Windows.Automation;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Samples;

/// <summary>
/// WPF-Samples "PerMonitorDPI/ImageScaling": two images pick the logo bitmap that matches the DPI, one through
/// Image.DpiChanged and one through a DpiAwareImage subclass (OnDpiChanged).
/// </summary>
public class ImageScalingTests : WpfUiWindowTest<ImageScaling.MainWindow>
{
	ImageScaling.MainWindow Window => (ImageScaling.MainWindow)App.Window;

	[WpfUiFact]
	public void The_window_shows_both_headings_and_the_scale_label()
	{
		Assert.NotNull(App.TryFind(By.Name("Using <local:DpiAwareImage Source=\"...\" />:")));
		Assert.Contains("MSFT_logo.scale-", App.Invoke(() => Window.textLabel.Text));
	}

	[WpfUiFact]
	public void The_label_names_the_bitmap_for_the_current_scale_factor()
	{
		// DpiChanged raises on first load, so the label holds the bitmap chosen for the real scale factor.
		string label = App.Invoke(() => Window.textLabel.Text);
		double dpi = App.Invoke(() => System.Windows.Media.VisualTreeHelper.GetDpi(Window).PixelsPerDip);
		string expected = "MSFT_logo.scale-" + ImageScaling.ImageDpiHelper.GetBestScale(dpi) + ".";
		Assert.Contains(expected, label);
		Assert.EndsWith("for DPI of " + dpi * 100, label);
	}

	[WpfUiFact]
	public void The_DpiAwareImage_gets_a_size_from_its_bitmap()
	{
		var image = App.Invoke(() => App.Window.Content is System.Windows.Controls.Grid g
			? g.Children.OfType<ImageScaling.DpiAwareImage>().Single() : null);
		Assert.NotNull(image);
		Assert.True(App.Invoke(() => image.Width) > 0);
	}
}
