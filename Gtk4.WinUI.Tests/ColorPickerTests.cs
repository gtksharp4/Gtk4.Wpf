using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;
using UiColor = Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

public class ColorPickerTests : GtkTestBase
{
	static UiColor C(byte r, byte g, byte b, byte a = 255) => UiColor.FromArgb(a, r, g, b);

	static void PressAt(UIElement element, double x, double y)
	{
		var p = new Wpf.Point(x, y);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	[Fact]
	public void Defaults_match_the_real_control()
	{
		Run(() =>
		{
			var p = new ColorPicker();
			Assert.Equal(C(255, 255, 255), p.Color);
			Assert.False(p.IsAlphaEnabled);
			Assert.True(p.IsAlphaSliderVisible && p.IsHexInputVisible && p.IsColorSpectrumVisible);
			Assert.False(p.IsMoreButtonVisible);
			Assert.Equal(359, p.MaxHue);
			Assert.Equal(100, p.MaxSaturation);
			Assert.Equal(ColorSpectrumComponents.HueSaturation, p.ColorSpectrumComponents);
			Assert.Null(p.PreviousColor);
			Assert.Equal("#FFFFFF", p.HexBox.Text);
		});
	}

	[Theory]
	[InlineData(255, 0, 0, 0, 100, 100)]
	[InlineData(0, 255, 0, 120, 100, 100)]
	[InlineData(0, 0, 255, 240, 100, 100)]
	[InlineData(255, 255, 255, double.NaN, 0, 100)]
	[InlineData(0, 0, 0, double.NaN, 0, 0)]
	[InlineData(128, 128, 0, 60, 100, 50.2)]
	public void ToHsv_matches_known_colours(byte r, byte g, byte b, double h, double s, double v)
	{
		var hsv = ColorMath.ToHsv(C(r, g, b));
		if (double.IsNaN(h))
			Assert.True(double.IsNaN(hsv.H));
		else
			Assert.Equal(h, hsv.H, 0);
		Assert.Equal(s, hsv.S, 0);
		Assert.Equal(v, hsv.V, 0);
	}

	[Fact]
	public void HSV_round_trips_every_primary_secondary_and_a_ramp_of_greys()
	{
		for (int i = 0; i <= 255; i += 5)
		{
			var grey = C((byte)i, (byte)i, (byte)i);
			var (h, s, v) = ColorMath.ToHsv(grey);
			Assert.Equal(grey, ColorMath.FromHsv(double.IsNaN(h) ? 0 : h, s, v, 255));
		}
		foreach (var c in new[] { C(255, 0, 0), C(255, 255, 0), C(0, 255, 255), C(255, 0, 255), C(12, 200, 99) })
		{
			var (h, s, v) = ColorMath.ToHsv(c);
			Assert.Equal(c, ColorMath.FromHsv(h, s, v, 255));
		}
	}

	[Theory]
	[InlineData("#FF8000", true, 255, 255, 128, 0)]
	[InlineData("ff8000", true, 255, 255, 128, 0)]
	[InlineData("#80FF8000", true, 128, 255, 128, 0)]
	[InlineData(" #00ff00 ", true, 255, 0, 255, 0)]
	[InlineData("#FF80", false, 0, 0, 0, 0)]
	[InlineData("#GG0000", false, 0, 0, 0, 0)]
	[InlineData("", false, 0, 0, 0, 0)]
	public void Hex_parsing_accepts_six_or_eight_digits_only(string text, bool ok, int a, int r, int g, int b)
	{
		Assert.Equal(ok, ColorMath.TryParseHex(text, out var color));
		if (ok)
			Assert.Equal(C((byte)r, (byte)g, (byte)b, (byte)a), color);
	}

	[Fact]
	public void Setting_Color_raises_ColorChanged_and_updates_every_input()
	{
		Run(() =>
		{
			var p = new ColorPicker { IsAlphaEnabled = true };
			var log = new List<(UiColor Old, UiColor New)>();
			p.ColorChanged += (s, e) => log.Add((e.OldColor, e.NewColor));
			p.Color = C(255, 128, 0, 128);
			Assert.Single(log);
			Assert.Equal(C(255, 255, 255), log[0].Old);
			Assert.Equal("#80FF8000", p.HexBox.Text);
			Assert.Equal("255", p.RedBox.Text);
			Assert.Equal("128", p.GreenBox.Text);
			Assert.Equal("0", p.BlueBox.Text);
			Assert.Equal("50", p.AlphaBox.Text);
			Assert.Equal(50, p.AlphaSlider.Value);
			Assert.Equal(100, p.ThirdSlider.Value);
			p.Color = p.Color;
			Assert.Single(log);
		});
	}

	[Fact]
	public void Typing_a_complete_hex_value_sets_the_colour_and_an_incomplete_one_does_nothing()
	{
		Run(() =>
		{
			var p = new ColorPicker();
			p.HexBox.Text = "#12";
			Assert.Equal(C(255, 255, 255), p.Color);
			p.HexBox.Text = "#336699";
			Assert.Equal(C(0x33, 0x66, 0x99), p.Color);
			Assert.Equal("#336699", p.HexBox.Text);
			Assert.Equal("51", p.RedBox.Text);
		});
	}

	[Fact]
	public void Typing_a_channel_changes_only_that_channel_and_rejects_out_of_range_text()
	{
		Run(() =>
		{
			var p = new ColorPicker { Color = C(10, 20, 30) };
			p.GreenBox.Text = "200";
			Assert.Equal(C(10, 200, 30), p.Color);
			p.GreenBox.Text = "300";
			Assert.Equal(C(10, 200, 30), p.Color);
			p.RedBox.Text = "abc";
			Assert.Equal(C(10, 200, 30), p.Color);
			p.BlueBox.Text = "0";
			Assert.Equal(C(10, 200, 0), p.Color);
		});
	}

	[Fact]
	public void Alpha_input_scales_a_percentage_to_a_byte()
	{
		Run(() =>
		{
			var p = new ColorPicker { IsAlphaEnabled = true, Color = C(1, 2, 3) };
			p.AlphaBox.Text = "50";
			Assert.Equal(128, p.Color.A);
			p.AlphaSlider.Value = 100;
			Assert.Equal(255, p.Color.A);
			p.AlphaSlider.Value = 0;
			Assert.Equal(0, p.Color.A);
			Assert.Equal(C(1, 2, 3, 0), p.Color);
		});
	}

	[Fact]
	public void Hex_without_alpha_digits_keeps_the_current_alpha()
	{
		Run(() =>
		{
			var p = new ColorPicker { IsAlphaEnabled = true, Color = C(1, 2, 3, 100) };
			p.HexBox.Text = "#FF0000";
			Assert.Equal(C(255, 0, 0, 100), p.Color);
		});
	}

	[Fact]
	public void The_value_slider_keeps_hue_and_saturation()
	{
		Run(() =>
		{
			var p = new ColorPicker { Color = C(255, 0, 0) };
			p.ThirdSlider.Value = 50;
			Assert.Equal(C(128, 0, 0), p.Color);
			var (h, s, v) = p.Hsv;
			Assert.Equal(0, h);
			Assert.Equal(100, s);
			Assert.Equal(50, v);
		});
	}

	[Fact]
	public void Dragging_to_black_and_back_keeps_the_hue()
	{
		Run(() =>
		{
			var p = new ColorPicker { Color = C(0, 0, 255) };
			p.ThirdSlider.Value = 0;
			Assert.Equal(C(0, 0, 0), p.Color);
			Assert.Equal(240, p.Hsv.H, 0);
			p.ThirdSlider.Value = 100;
			Assert.Equal(C(0, 0, 255), p.Color);
		});
	}

	[Fact]
	public void Picking_in_the_spectrum_sets_hue_and_saturation_and_keeps_the_value()
	{
		Run(() =>
		{
			var p = new ColorPicker { Color = C(255, 0, 0) };
			using var h = new LayoutHarness(p, 300, 560);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(p.SpectrumHost).Width > 0), "not laid out");
			// Left edge, top: hue 0, saturation 100. Right edge, bottom: hue 359, saturation 0 (white).
			PressAt(p.SpectrumHost, 0, 0);
			Assert.Equal(C(255, 0, 0), p.Color);
			PressAt(p.SpectrumHost, 255.9, 255.9);
			Assert.Equal(C(255, 255, 255), p.Color);
			PressAt(p.SpectrumHost, 128, 0);
			Assert.Equal(179.5, p.Hsv.H, 1);
			Assert.Equal(100, p.Hsv.S, 0);
			Assert.Equal(C(0, 255, 253), p.Color);
		});
	}

	[Fact]
	public void Other_component_pairs_map_the_axes_and_the_slider_to_the_third()
	{
		Run(() =>
		{
			var p = new ColorPicker { Color = C(255, 0, 0), ColorSpectrumComponents = ColorSpectrumComponents.SaturationValue };
			Assert.Equal(0, p.ThirdSlider.Minimum);
			Assert.Equal(359, p.ThirdSlider.Maximum);
			p.ThirdSlider.Value = 120;
			Assert.Equal(C(0, 255, 0), p.Color);
			using var h = new LayoutHarness(p, 300, 560);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(p.SpectrumHost).Width > 0));
			PressAt(p.SpectrumHost, 255.9, 0);
			Assert.Equal(C(0, 255, 0), p.Color);
			PressAt(p.SpectrumHost, 0, 255.9);
			Assert.Equal(C(0, 0, 0), p.Color);
		});
	}

	[Fact]
	public void Min_and_Max_ranges_bound_what_the_slider_and_spectrum_can_pick()
	{
		Run(() =>
		{
			var p = new ColorPicker { MinValue = 20, MaxValue = 80, Color = C(255, 0, 0) };
			Assert.Equal(20, p.ThirdSlider.Minimum);
			Assert.Equal(80, p.ThirdSlider.Maximum);
			p.ThirdSlider.Value = 5;
			Assert.Equal(20, p.Hsv.V);
		});
	}

	[Fact]
	public void Visibility_flags_show_and_hide_the_parts()
	{
		Run(() =>
		{
			var p = new ColorPicker();
			Assert.Equal(Visibility.Collapsed, p.AlphaSlider.Visibility);
			Assert.Equal(Visibility.Collapsed, p.AlphaBox.Visibility);
			p.IsAlphaEnabled = true;
			Assert.Equal(Visibility.Visible, p.AlphaSlider.Visibility);
			p.IsAlphaSliderVisible = false;
			Assert.Equal(Visibility.Collapsed, p.AlphaSlider.Visibility);
			p.IsHexInputVisible = false;
			Assert.Equal(Visibility.Collapsed, p.HexBox.Visibility);
			p.IsColorSliderVisible = false;
			Assert.Equal(Visibility.Collapsed, p.ThirdSlider.Visibility);
			p.IsColorSpectrumVisible = false;
			Assert.Equal(Visibility.Collapsed, p.SpectrumHost.Visibility);
			p.IsColorChannelTextInputVisible = false;
			Assert.Equal(Visibility.Collapsed, p.RedBox.Visibility);
			p.IsColorChannelTextInputVisible = true;
			p.IsMoreButtonVisible = true;
			Assert.Equal(Visibility.Collapsed, p.RedBox.Visibility);
			((System.Windows.Controls.Button)p.MoreButton.Peer).AutomationClick();
			Assert.Equal(Visibility.Visible, p.RedBox.Visibility);
		});
	}

	[Fact]
	public void The_preview_shows_PreviousColor_beside_the_new_colour()
	{
		Run(() =>
		{
			var p = new ColorPicker { Color = C(1, 2, 3), PreviousColor = C(9, 9, 9) };
			Assert.Equal(C(1, 2, 3), ((Microsoft.UI.Xaml.Media.SolidColorBrush)p.NewColorBox.Background).Color);
			Assert.Equal(C(9, 9, 9), ((Microsoft.UI.Xaml.Media.SolidColorBrush)p.OldColorBox.Background).Color);
		});
	}
}
