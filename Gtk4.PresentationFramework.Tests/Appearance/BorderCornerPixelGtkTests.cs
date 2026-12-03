using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>
/// A rounded Border's corner pixels against real WPF: a 60 x 20 Border at (10, 10) on white, CornerRadius 5,
/// BorderThickness 1, BorderBrush #371C1E and a vertical gradient #9F5009 at 0 to #371C1E at 0.1. The expected
/// 8 x 8 blocks at each corner were read once from a WPF RenderTargetBitmap of the same tree (96 dpi, Pbgra32).
/// WPF draws the border as the band between outer radius 5.5 and inner radius 4.5, the background in the inner
/// rect, both flattened to 4 chords per corner and antialiased with 8 x 8 point samples.
/// </summary>
public class BorderCornerPixelGtkTests : WpfGtkTestBase
{
	static WidgetPixels Render(double radius = 5, double thickness = 1)
	{
		var grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
		grad.GradientStops.Add(new GradientStop(Color.FromRgb(0x9F, 0x50, 0x09), 0));
		grad.GradientStops.Add(new GradientStop(Color.FromRgb(0x37, 0x1C, 0x1E), 0.1));
		var button = new Border
		{
			Width = 60, Height = 20, HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10),
			CornerRadius = new CornerRadius(radius), BorderThickness = new Thickness(thickness),
			BorderBrush = new SolidColorBrush(Color.FromRgb(0x37, 0x1C, 0x1E)), Background = grad,
		};
		var host = new Grid { Background = Brushes.White, Width = 80, Height = 40 };
		host.Children.Add(button);
		var win = new WpfWindow { Width = 300, Height = 200, Content = host };
		try
		{
			win.Show();
			GtkPump.Until(() => host.Widget.IsMapped && host.ActualWidth > 0);
			GtkPump.For(250);
			return WidgetPixels.Capture(host.Widget);
		}
		finally { win.Close(); }
	}

	static readonly string[][] Corners =
	{
		new[]
		{
			"FFFFFF FFFFFF F9F8F8 A19495 736061 442A2C 371C1E 371C1E",
			"FFFFFF DCD8D8 564041 825F4E 956643 894C1D 82410F 82410F",
			"F9F8F8 564041 705650 48251B 48251B 48251B 48251B 48251B",
			"A19495 665253 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"736061 614C4D 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"442A2C 43292B 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
		},
		new[]
		{
			"371C1E 371C1E 442A2C 6C595A 988A8B F2F1F1 FFFFFF FFFFFF",
			"82410F 82410F 894C1D 95643F 88624E 513939 D0CACA FFFFFF",
			"48251B 48251B 48251B 48251B 48251B 694E46 4A3132 EFEDED",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 695556 89797A",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 543C3E 5A4345",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
		},
		new[]
		{
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 4F3739 533C3E",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 695456 7F6E6F",
			"371C1E 371C1E 371C1E 371C1E 371C1E 513A3C 4A3032 E6E3E3",
			"371C1E 371C1E 371C1E 4F3739 695456 4A3032 BDB4B5 FFFFFF",
			"371C1E 371C1E 371C1E 533C3E 7F6E6F E6E3E3 FFFFFF FFFFFF",
		},
		new[]
		{
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"402729 402628 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"6C595A 5E494A 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"988A8B 685455 371C1E 371C1E 371C1E 371C1E 371C1E 371C1E",
			"F2F1F1 503839 5C4749 371C1E 371C1E 371C1E 371C1E 371C1E",
			"FFFFFF CDC6C7 4A3032 695456 543C3E 371C1E 371C1E 371C1E",
			"FFFFFF FFFFFF EFEDED 89797A 5A4345 371C1E 371C1E 371C1E",
		},
	};

	static readonly (int X, int Y)[] Origins = { (10, 10), (62, 10), (62, 22), (10, 22) };

	[Fact]
	public void Rounded_border_corners_match_the_WPF_pixels() => Run(() =>
	{
		var px = Render();
		for (int c = 0; c < 4; c++)
			for (int row = 0; row < 8; row++)
			{
				var cells = Corners[c][row].Split(' ');
				for (int col = 0; col < 8; col++)
				{
					int e = Convert.ToInt32(cells[col], 16);
					var g = px.At(Origins[c].X + col, Origins[c].Y + row);
					bool near = Math.Abs(g.R - (e >> 16)) <= 5 && Math.Abs(g.G - ((e >> 8) & 255)) <= 5
						&& Math.Abs(g.B - (e & 255)) <= 5;
					Assert.True(near, $"corner {c} row {row} col {col}: WPF {cells[col]}, GTK {g.R:X2}{g.G:X2}{g.B:X2}");
				}
			}
	});

	[Fact]
	public void Unset_CornerRadius_paints_square_corners() => Run(() =>
	{
		// WPF's default CornerRadius is 0: the corner pixels are the border colour, not the theme frame's rounding.
		var border = new Border
		{
			Width = 60, Height = 20, HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(10),
			BorderThickness = new Thickness(1), BorderBrush = Brushes.Black, Background = Brushes.Red,
		};
		var host = new Grid { Background = Brushes.White, Width = 80, Height = 40 };
		host.Children.Add(border);
		var win = new WpfWindow { Width = 300, Height = 200, Content = host };
		try
		{
			win.Show();
			GtkPump.Until(() => host.Widget.IsMapped && host.ActualWidth > 0);
			GtkPump.For(250);
			var px = WidgetPixels.Capture(host.Widget);
			foreach (var (x, y) in new[] { (10, 10), (69, 10), (69, 29), (10, 29) })
				Assert.Equal((0, 0, 0), px.At(x, y));
			Assert.Equal((255, 0, 0), px.At(11, 11));
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Straight_edges_and_interior_are_not_inset_or_clipped() => Run(() =>
	{
		var px = Render();
		Assert.Equal((0x37, 0x1C, 0x1E), px.At(40, 10));
		Assert.Equal((0x37, 0x1C, 0x1E), px.At(40, 29));
		Assert.Equal((0x37, 0x1C, 0x1E), px.At(10, 20));
		Assert.Equal((0x37, 0x1C, 0x1E), px.At(69, 20));
		Assert.Equal((255, 255, 255), px.At(40, 9));
		Assert.Equal((255, 255, 255), px.At(40, 30));
		Assert.Equal((255, 255, 255), px.At(9, 20));
		Assert.Equal((255, 255, 255), px.At(70, 20));
	});
}
