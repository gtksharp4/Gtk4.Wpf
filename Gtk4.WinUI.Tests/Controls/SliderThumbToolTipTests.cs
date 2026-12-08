using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>The thumb tooltip of Slider: shown while the user moves the thumb, converted, closed when it is let go.</summary>
public class SliderThumbToolTipTests : GtkTestBase
{
	sealed class Percent : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, string language) =>
			((double)value).ToString("0") + " %";

		public object ConvertBack(object value, Type targetType, object parameter, string language) =>
			throw new NotSupportedException();
	}

	static Slider Add(OverlayHarness h, Action<Slider>? setup = null)
	{
		var s = new Slider
		{
			Minimum = 0, Maximum = 100, Width = 200, HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(20, 20, 0, 0),
		};
		setup?.Invoke(s);
		h.Root.Children.Add(s);
		OverlayHarness.Settle(s);
		return s;
	}

	// What the user does to the thumb: the change comes from the peer, not through the Value property.
	static void UserMoves(Slider s, double value) => ((WpfC.Slider)s.Peer).Value = value;

	[Fact]
	public void A_value_set_from_code_shows_no_tooltip()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var s = Add(h);
			s.Value = 40;
			Assert.Null(s.ThumbToolTip);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void A_user_move_opens_a_tooltip_with_the_snapped_value_and_a_release_closes_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var s = Add(h, v => v.StepFrequency = 10);
			UserMoves(s, 37);
			var tip = s.ThumbToolTip;
			Assert.NotNull(tip);
			Assert.True(tip!.IsOpen);
			Assert.Equal("40", tip.Content);
			Assert.Equal(1, h.Window.OverlayCount);

			UserMoves(s, 82);
			Assert.Equal("80", tip.Content);
			Assert.Equal(1, h.Window.OverlayCount);

			s.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(10, 10), 1, false);
			Assert.True(OverlayHarness.Pump(() => !tip.IsOpen), "the tooltip stayed open after the release");
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void Without_a_converter_a_fractional_step_shows_no_floating_point_noise()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var s = Add(h, v => { v.Minimum = 0; v.Maximum = 1; v.StepFrequency = 0.1; });
			UserMoves(s, 0.3);
			Assert.Equal("0.3", s.ThumbToolTip!.Content);
		});
	}

	[Fact]
	public void The_converter_makes_the_content()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var s = Add(h, v => v.ThumbToolTipValueConverter = new Percent());
			UserMoves(s, 25);
			Assert.Equal("25 %", s.ThumbToolTip!.Content);
		});
	}

	[Fact]
	public void IsThumbToolTipEnabled_false_shows_none()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var s = Add(h, v => v.IsThumbToolTipEnabled = false);
			UserMoves(s, 25);
			Assert.Null(s.ThumbToolTip);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void Without_a_pressed_pointer_the_tooltip_closes_after_it_idles()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var s = Add(h);
			UserMoves(s, 60);
			var tip = s.ThumbToolTip!;
			Assert.True(tip.IsOpen);
			Assert.True(OverlayHarness.Pump(() => !tip.IsOpen), "the tooltip did not close when idle");
		});
	}

	[Fact]
	public void The_tooltip_points_at_the_thumb_position_above_a_horizontal_slider()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var s = Add(h);
			UserMoves(s, 100);
			var tip = s.ThumbToolTip!;
			Assert.Equal(PlacementMode.Top, tip.Placement);
			Assert.Equal(s.ActualWidth, tip.PlacementRect!.Value.X, 1.5);
			s.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(10, 10), 1, true);
			UserMoves(s, 0);
			Assert.Equal(0, tip.PlacementRect!.Value.X, 1.5);
			Assert.True(tip.IsOpen);
		});
	}
}
