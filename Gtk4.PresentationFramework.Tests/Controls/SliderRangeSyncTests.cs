using Xunit;
using WpfSlider = System.Windows.Controls.Slider;

namespace Gtk4.PresentationFramework.Tests.Controls;

public class SliderRangeSyncTests : WpfGtkTestBase
{
	[Fact]
	public void Value_survives_the_range_shrinking_and_growing_back() => Run(() =>
	{
		var slider = new WpfSlider { Maximum = 10, Value = 8 };
		var scale = (Gtk.Scale)slider.Widget;

		slider.Maximum = 5;
		Assert.Equal(5, slider.Value);

		slider.Maximum = 10;
		Assert.Equal(8, slider.Value);
		Assert.Equal(8, scale.Value);
	});

	[Fact]
	public void An_empty_range_creates_a_scale_and_grows_later() => Run(() =>
	{
		var slider = new WpfSlider { Minimum = 0, Maximum = 0 };
		var scale = (Gtk.Scale)slider.Widget;
		Assert.NotNull(scale.Adjustment);

		slider.Maximum = 4;
		slider.Value = 3;
		Assert.Equal(3, scale.Value);
	});
}
