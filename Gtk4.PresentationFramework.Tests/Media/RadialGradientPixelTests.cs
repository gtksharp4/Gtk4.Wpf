using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Appearance;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Media;

/// <summary>
/// A RadialGradientBrush background (and what is drawn over it), read back from GTK's renderer and compared with the
/// analytic WPF value: straight-alpha interpolation of the stops in sRGB, then source-over on white.
/// </summary>
public class RadialGradientPixelTests : WpfGtkTestBase
{
	const int W = 300, H = 200;

	// GTK renders gradients through an 8-bit premultiplied ramp: up to ~2 levels off the exact value.
	const double Tolerance = 2.5;

	static void Near((int R, int G, int B) actual, (double R, double G, double B) expected, string what)
	{
		bool ok = Math.Abs(actual.R - expected.R) <= Tolerance && Math.Abs(actual.G - expected.G) <= Tolerance
			&& Math.Abs(actual.B - expected.B) <= Tolerance;
		Assert.True(ok, $"{what}: {actual} expected ~({expected.R:F1}, {expected.G:F1}, {expected.B:F1})");
	}

	static RadialGradientBrush CrmLike() => new RadialGradientBrush
	{
		GradientStops =
		{
			new GradientStop(Color.FromArgb(0x80, 0xB7, 0xD8, 0x29), 0),
			new GradientStop(Color.FromArgb(0xFF, 0xB7, 0xD8, 0x29), 1),
		},
	};

	static (double R, double G, double B) Wpf(double a0, double a1, (int R, int G, int B) c0, (int R, int G, int B) c1,
		double offset)
	{
		offset = Math.Min(offset, 1);
		double a = a0 + (a1 - a0) * offset;
		double Ch(int v0, int v1) => v0 + (v1 - v0) * offset;
		double Over(double c) => 255 * (1 - a) + c * a;
		return (Over(Ch(c0.R, c1.R)), Over(Ch(c0.G, c1.G)), Over(Ch(c0.B, c1.B)));
	}

	// Normalised distance of the pixel centre from the centre of the W x H box (the gradient offset).
	static double Offset(int x, int y)
	{
		double dx = (x + 0.5 - W / 2.0) / (W / 2.0), dy = (y + 0.5 - H / 2.0) / (H / 2.0);
		return Math.Sqrt(dx * dx + dy * dy);
	}

	// The element sits on an opaque white root so the captured pixels are not premultiplied.
	static void Shown(UIElement content, Action<WidgetPixels> check)
	{
		var root = new Grid { Width = W, Height = H, Background = Brushes.White };
		root.Children.Add(content);
		var win = new WpfWindow { Content = root, Width = W + 40, Height = H + 60 };
		try
		{
			win.Show();
			GtkPump.Until(() => root.Widget.IsMapped && root.Widget.Width > 0 && root.Widget.Height > 0);
			GtkPump.For(400);
			check(WidgetPixels.Capture(root.Widget));
		}
		finally { win.Close(); }
	}

	static readonly (int X, int Y)[] Samples =
	{
		(150, 100), (190, 100), (230, 100), (270, 100), (295, 100), (150, 130), (150, 160), (200, 130), (110, 60),
		(40, 150), (2, 2), (297, 197),
	};

	[Fact]
	public void A_radial_gradient_background_matches_the_WPF_ellipse_and_alpha_interpolation() => Run(() =>
		Shown(new Grid { Background = CrmLike() }, px =>
		{
			var c = (183, 216, 41);
			foreach (var (x, y) in Samples)
				Near(px.At(x, y), Wpf(0.5, 1, c, c, Offset(x, y)), $"({x},{y})");
		}));

	[Fact]
	public void A_radial_gradient_interpolates_alpha_without_premultiplying() => Run(() =>
	{
		var brush = new RadialGradientBrush
		{
			GradientStops =
			{
				new GradientStop(Color.FromArgb(0, 255, 0, 0), 0),
				new GradientStop(Color.FromArgb(255, 0, 0, 255), 1),
			},
		};
		Shown(new Grid { Background = brush }, px =>
		{
			foreach (var (x, y) in Samples)
				Near(px.At(x, y), Wpf(0, 1, (255, 0, 0), (0, 0, 255), Offset(x, y)), $"({x},{y})");
		});
	});

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void A_disabled_TextBox_over_a_radial_gradient_shows_the_gradient_at_44_percent(bool wrapping) => Run(() =>
	{
		var grid = new Grid { Background = CrmLike() };
		grid.Children.Add(new TextBox
		{
			IsEnabled = false, TextWrapping = wrapping ? TextWrapping.Wrap : TextWrapping.NoWrap,
			Width = 100, Height = 23, HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(100, 120, 0, 0),
		});
		Shown(grid, px =>
		{
			var c = (183, 216, 41);
			foreach (var (x, y) in new[] { (110, 131), (150, 131), (195, 131) })
			{
				var bg = Wpf(0.5, 1, c, c, Offset(x, y));
				Near(px.At(x, y), (0.56 * 255 + 0.44 * bg.R, 0.56 * 255 + 0.44 * bg.G, 0.56 * 255 + 0.44 * bg.B),
					$"disabled box ({x},{y})");
			}
		});
	});
}
