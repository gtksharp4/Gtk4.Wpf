using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;
using UiColor = Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>ColorSpectrum, ColorPickerSlider and the ColorPicker template parts.</summary>
public class ColorSpectrumTests : GtkTestBase
{
	static UiColor C(byte r, byte g, byte b, byte a = 255) => UiColor.FromArgb(a, r, g, b);

	static (byte R, byte G, byte B, byte A) Pixel(ColorSpectrum spectrum, int x, int y)
	{
		var bytes = spectrum.Picture.PixelBuffer.ToArray();
		int i = (y * 256 + x) * 4;
		return (bytes[i + 2], bytes[i + 1], bytes[i], bytes[i + 3]);
	}

	static bool Is200(ColorSpectrum s) =>
		Math.Abs(s.Surface.ActualWidth - 200) < 0.5 && Math.Abs(s.Surface.ActualHeight - 200) < 0.5;

	static void Press(ColorSpectrum spectrum, double x, double y, bool release = true)
	{
		var p = new Wpf.Point(x, y);
		spectrum.Surface.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		if (release)
			spectrum.Surface.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	[Fact]
	public void Defaults_match_the_real_control()
	{
		Run(() =>
		{
			var s = new ColorSpectrum();
			Assert.Equal(C(255, 255, 255), s.Color);
			Assert.Equal(new Vector4(0, 0, 1, 1), s.HsvColor);
			Assert.Equal(ColorSpectrumComponents.HueSaturation, s.Components);
			Assert.Equal(ColorSpectrumShape.Box, s.Shape);
			Assert.Equal((0, 359, 0, 100, 0, 100), (s.MinHue, s.MaxHue, s.MinSaturation, s.MaxSaturation, s.MinValue, s.MaxValue));
		});
	}

	[Fact]
	public void Color_and_HsvColor_follow_each_other_and_ColorChanged_reports_both_colours()
	{
		Run(() =>
		{
			var s = new ColorSpectrum();
			var changes = new List<(UiColor Old, UiColor New)>();
			s.ColorChanged += (sender, e) => changes.Add((e.OldColor, e.NewColor));
			s.Color = C(255, 0, 0);
			Assert.Equal(new Vector4(0, 1, 1, 1), s.HsvColor);
			s.Color = C(0, 0, 255);
			Assert.Equal(240, s.HsvColor.X, 0.5);
			s.HsvColor = new Vector4(120, 1, 1, 1);
			Assert.Equal(C(0, 255, 0), s.Color);
			s.HsvColor = new Vector4(120, 1, 0.5f, 0.5f);
			Assert.Equal(C(0, 128, 0, 128), s.Color);
			Assert.Equal(new[] { C(255, 0, 0), C(0, 0, 255), C(0, 255, 0), C(0, 128, 0, 128) }, changes.Select(c => c.New));
			Assert.Equal(C(255, 255, 255), changes[0].Old);
			Assert.Equal(C(255, 0, 0), changes[1].Old);
		});
	}

	[Fact]
	public void A_grey_keeps_the_hue_the_spectrum_had()
	{
		Run(() =>
		{
			var s = new ColorSpectrum { Color = C(0, 0, 255) };
			s.Color = C(128, 128, 128);
			Assert.Equal(240, s.HsvColor.X, 0.5);
			Assert.Equal(0, s.HsvColor.Y, 0.01);
		});
	}

	[Fact]
	public void The_picture_draws_hue_across_and_saturation_up_with_the_value_of_the_colour()
	{
		Run(() =>
		{
			var s = new ColorSpectrum { Color = C(255, 0, 0) };
			var topLeft = Pixel(s, 0, 0);
			Assert.True(topLeft.R == 255 && topLeft.G < 6 && topLeft.B == 0 && topLeft.A == 255, $"top left {topLeft}");
			var bottomLeft = Pixel(s, 0, 255);
			Assert.True(bottomLeft.R == 255 && bottomLeft.G > 248 && bottomLeft.B > 248, $"bottom left {bottomLeft}");
			var topMiddle = Pixel(s, 128, 0);
			Assert.True(topMiddle.R < 6 && topMiddle.G > 248 && topMiddle.B > 248, $"top middle {topMiddle}");
			s.Color = C(128, 0, 0);
			var dark = Pixel(s, 0, 0);
			Assert.InRange(dark.R, 126, 129);
			Assert.True(dark.G < 4 && dark.B == 0, $"the third component (value 50) darkens the picture: {dark}");
		});
	}

	[Fact]
	public void The_other_component_pairs_draw_their_own_picture()
	{
		Run(() =>
		{
			var s = new ColorSpectrum { Color = C(255, 0, 0), Components = ColorSpectrumComponents.HueValue };
			var top = Pixel(s, 0, 0);
			Assert.True(top.R == 255 && top.G < 6, $"hue 0 at full value is red: {top}");
			var bottom = Pixel(s, 0, 255);
			Assert.True(bottom.R < 3 && bottom.G == 0 && bottom.B == 0, $"value 0 is black: {bottom}");
			s.Components = ColorSpectrumComponents.SaturationValue;
			var corner = Pixel(s, 255, 0);
			Assert.True(corner.R == 255 && corner.G < 3 && corner.B < 3, $"full saturation and value of hue 0: {corner}");
			var left = Pixel(s, 0, 0);
			Assert.True(left.R > 250 && left.G > 250 && left.B > 250, $"no saturation, full value is white: {left}");
		});
	}

	[Fact]
	public void The_ring_shape_draws_a_disc_with_hue_as_the_angle()
	{
		Run(() =>
		{
			var s = new ColorSpectrum { Color = C(255, 0, 0), Shape = ColorSpectrumShape.Ring };
			Assert.Equal(0, Pixel(s, 0, 0).A);
			Assert.Equal(0, Pixel(s, 255, 255).A);
			var center = Pixel(s, 128, 128);
			Assert.True(center.A == 255 && center.R > 245 && center.G > 245 && center.B > 245, $"the centre is white: {center}");
			var right = Pixel(s, 250, 128);
			Assert.True(right.A == 255 && right.R == 255 && right.G < 40 && right.B < 40, $"hue 0 on the right: {right}");
			var up = Pixel(s, 128, 5);
			Assert.True(up.A == 255 && up.G > up.R, $"a quarter turn up (hue about 90) is green: {up}");
		});
	}

	[Fact]
	public void The_marker_sits_where_the_colour_is_in_the_real_layout()
	{
		Run(() =>
		{
			var s = new ColorSpectrum { Color = C(255, 0, 0) };
			using var h = new LayoutHarness(s, 200, 200);
			Assert.True(LayoutHarness.Pump(() => s.Marker.Peer.ActualWidth > 0 && Is200(s)));
			var corner = h.Allocation(s.Marker);
			Assert.Equal(8, corner.X + corner.Width / 2, 1.5);
			Assert.Equal(8, corner.Y + corner.Height / 2, 1.5);
			s.Color = C(0, 255, 255);
			Assert.True(LayoutHarness.Pump(() =>
			{
				var b = h.Allocation(s.Marker);
				return Math.Abs(b.X + b.Width / 2 - 200 * 180 / 359.0) < 1.5;
			}));
			var moved = h.Allocation(s.Marker);
			Assert.Equal(8, moved.Y + moved.Height / 2, 1.5);
		});
	}

	[Fact]
	public void The_picture_is_drawn_on_the_surface_at_the_size_of_the_control()
	{
		Run(() =>
		{
			var s = new ColorSpectrum { Color = C(255, 0, 0) };
			using var h = new LayoutHarness(s, 200, 200);
			Assert.True(LayoutHarness.Pump(() => s.Surface.ActualWidth > 0));
			Assert.Equal(200, s.Surface.ActualWidth, 1);
			Assert.Equal(200, s.Surface.ActualHeight, 1);
			Assert.True(LayoutHarness.Pump(() =>
			{
				var p = WidgetPixels.Capture(s.Peer.Widget).At(100, 197);
				return p.A == 255 && p.R > 245;
			}), "the picture was not drawn");
			var pixels = WidgetPixels.Capture(s.Peer.Widget);
			var cyan = pixels.At(100, 3);
			Assert.True(cyan.R < 25 && cyan.G > 235 && cyan.B > 235, $"top middle is cyan: {cyan}");
			var white = pixels.At(100, 197);
			Assert.True(white.R > 245 && white.G > 245 && white.B > 245, $"bottom middle is white: {white}");
			var orange = pixels.At(20, 3);
			Assert.True(orange.R > 245 && orange.G is > 110 and < 200 && orange.B < 30, $"hue 36 at the top: {orange}");
		});
	}

	[Fact]
	public void A_press_and_a_drag_pick_the_colour_under_the_pointer()
	{
		Run(() =>
		{
			var s = new ColorSpectrum();
			using var h = new LayoutHarness(s, 200, 200);
			Assert.True(LayoutHarness.Pump(() => Is200(s)));
			Press(s, 100, 100, release: false);
			Assert.Equal(359 * 0.5, s.HsvColor.X, 1);
			Assert.Equal(0.5, s.HsvColor.Y, 0.01);
			s.Surface.Peer.RaiseMouseMove(new Wpf.Point(0, 200));
			Assert.Equal(0, s.HsvColor.X, 1);
			Assert.Equal(0, s.HsvColor.Y, 0.01);
			s.Surface.Peer.RaiseMouseMove(new Wpf.Point(400, -50));
			Assert.Equal(359, s.HsvColor.X, 1);
			Assert.Equal(1, s.HsvColor.Y, 0.01);
			Assert.Equal(1, s.HsvColor.W);
			s.Surface.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(0, 0), 1, false);
			s.Surface.Peer.RaiseMouseMove(new Wpf.Point(0, 200));
			Assert.Equal(359, s.HsvColor.X, 1);
		});
	}

	[Fact]
	public void The_ranges_bound_what_a_pick_can_reach()
	{
		Run(() =>
		{
			var s = new ColorSpectrum { MinHue = 100, MaxHue = 200, MinSaturation = 20, MaxSaturation = 60 };
			using var h = new LayoutHarness(s, 200, 200);
			Assert.True(LayoutHarness.Pump(() => Is200(s)));
			Press(s, 0, 200);
			Assert.Equal((100, 0.2), (Math.Round(s.HsvColor.X), Math.Round(s.HsvColor.Y, 2)));
			Press(s, 200, 0);
			Assert.Equal((200, 0.6), (Math.Round(s.HsvColor.X), Math.Round(s.HsvColor.Y, 2)));
		});
	}

	[Fact]
	public void A_pick_on_the_ring_reads_the_angle_and_the_distance_from_the_centre()
	{
		Run(() =>
		{
			var s = new ColorSpectrum { Shape = ColorSpectrumShape.Ring };
			using var h = new LayoutHarness(s, 200, 200);
			Assert.True(LayoutHarness.Pump(() => Is200(s)));
			Press(s, 190, 100);
			Assert.Equal(0, s.HsvColor.X, 1);
			Assert.Equal(0.9, s.HsvColor.Y, 0.01);
			Press(s, 100, 20);
			Assert.Equal(359 * 0.25, s.HsvColor.X, 1.5);
			Assert.Equal(0.8, s.HsvColor.Y, 0.01);
			var marker = s.MarkerCenter(200, 200);
			Assert.Equal(100, marker.X, 1.5);
			Assert.Equal(20, marker.Y, 1.5);
		});
	}

	[Fact]
	public void The_arrow_keys_move_the_colour_one_step()
	{
		Run(() =>
		{
			var s = new ColorSpectrum { Color = C(255, 0, 0) };
			s.Peer.RaiseKeyDownForTest(WpfInput.Key.Right);
			Assert.Equal(1, s.HsvColor.X, 0.01);
			s.Peer.RaiseKeyDownForTest(WpfInput.Key.Down);
			Assert.Equal(0.99, s.HsvColor.Y, 0.001);
			s.Peer.RaiseKeyDownForTest(WpfInput.Key.Left);
			s.Peer.RaiseKeyDownForTest(WpfInput.Key.Left);
			Assert.Equal(0, s.HsvColor.X, 0.01);
			s.Peer.RaiseKeyDownForTest(WpfInput.Key.Up);
			Assert.Equal(1, s.HsvColor.Y, 0.001);
		});
	}

	[Fact]
	public void A_ColorPickerSlider_takes_the_range_of_its_channel_unless_it_has_one_of_its_own()
	{
		Run(() =>
		{
			var slider = new ColorPickerSlider();
			Assert.Equal(ColorPickerHsvChannel.Hue, slider.ColorChannel);
			Assert.Equal(359, slider.Maximum);
			slider.ColorChannel = ColorPickerHsvChannel.Saturation;
			Assert.Equal(100, slider.Maximum);
			slider.ColorChannel = ColorPickerHsvChannel.Hue;
			Assert.Equal(359, slider.Maximum);
			var own = new ColorPickerSlider { Maximum = 50 };
			own.ColorChannel = ColorPickerHsvChannel.Alpha;
			Assert.Equal(50, own.Maximum);
		});
	}

	static (ColorPicker Picker, ColorSpectrum Spectrum, ColorPickerSlider Third, ColorPickerSlider Alpha) TemplatedPicker()
	{
		var picker = new ColorPicker { IsAlphaEnabled = true };
		picker.Template = GtkTemplateRuntime.CreateControlTemplate(typeof(ColorPicker), owner =>
		{
			var root = new StackPanel();
			root.Children.Add(new ColorSpectrum { Name = "ColorSpectrum", Width = 200, Height = 200 });
			root.Children.Add(new ColorPickerSlider { Name = "ThirdDimensionSlider", Width = 200 });
			root.Children.Add(new ColorPickerSlider { Name = "AlphaSlider", Width = 200 });
			return root;
		});
		picker.ApplyTemplate();
		var root = picker.TemplateRoot!;
		return (picker, (ColorSpectrum)root.FindName("ColorSpectrum"), (ColorPickerSlider)root.FindName("ThirdDimensionSlider"),
			(ColorPickerSlider)root.FindName("AlphaSlider"));
	}

	[Fact]
	public void A_ColorPicker_template_with_a_ColorSpectrum_shows_and_sets_the_picker_colour()
	{
		Run(() =>
		{
			var (picker, spectrum, third, alpha) = TemplatedPicker();
			picker.Color = C(255, 0, 0);
			Assert.Equal(C(255, 0, 0), spectrum.Color);
			Assert.Equal(ColorPickerHsvChannel.Value, third.ColorChannel);
			Assert.Equal(100, third.Value);
			Assert.Equal(ColorPickerHsvChannel.Alpha, alpha.ColorChannel);
			Assert.Equal(100, alpha.Value);
			spectrum.Color = C(0, 255, 0);
			Assert.Equal(C(0, 255, 0), picker.Color);
			third.Value = 50;
			Assert.Equal(C(0, 128, 0), picker.Color);
			Assert.Equal(C(0, 128, 0), spectrum.Color);
			alpha.Value = 50;
			Assert.Equal(128, picker.Color.A);
			Assert.Equal(128, spectrum.Color.A);
			picker.ColorSpectrumComponents = ColorSpectrumComponents.HueValue;
			Assert.Equal(ColorSpectrumComponents.HueValue, spectrum.Components);
			Assert.Equal(ColorPickerHsvChannel.Saturation, third.ColorChannel);
			picker.MaxHue = 200;
			Assert.Equal(200, spectrum.MaxHue);
		});
	}

	[Fact]
	public void A_pick_in_a_templated_spectrum_changes_the_picker_in_a_real_window()
	{
		Run(() =>
		{
			var (picker, spectrum, _, _) = TemplatedPicker();
			using var h = new LayoutHarness(picker, 220, 320);
			Assert.True(LayoutHarness.Pump(() => Is200(spectrum)));
			Press(spectrum, 100, 0);
			Assert.Equal(359 * 0.5, ColorMath.ToHsv(picker.Color).H, 1.5);
			Assert.Equal(100, ColorMath.ToHsv(picker.Color).S, 1);
		});
	}
}
