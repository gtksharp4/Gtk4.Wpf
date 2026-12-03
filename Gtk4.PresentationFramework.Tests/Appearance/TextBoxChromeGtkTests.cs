using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>WPF's Aero2 TextBox look on real widgets: square 1 px #ABADB3 border, white fill, 0.56 disabled opacity.</summary>
public class TextBoxChromeGtkTests : WpfGtkTestBase
{
	static bool Near((int R, int G, int B) c, int r, int g, int b) =>
		Math.Abs(c.R - r) <= 3 && Math.Abs(c.G - g) <= 3 && Math.Abs(c.B - b) <= 3;

	// The box sits top-left in a 200x100 host on a green backdrop; the host is captured so that the box's own
	// pixels (and what shows through it) are read at host coordinates.
	static (Window Win, WidgetPixels Px) Show(TextBox box, double width, double height)
	{
		box.Width = width;
		box.Height = height;
		box.HorizontalAlignment = HorizontalAlignment.Left;
		box.VerticalAlignment = VerticalAlignment.Top;
		box.Focusable = false;
		box.IsHitTestVisible = false;
		var host = new Grid { Background = new SolidColorBrush(Color.FromRgb(0, 128, 0)), Width = 200, Height = 100 };
		host.Children.Add(box);
		var win = new Window { Content = host, Width = 300, Height = 200 };
		win.Show();
		GtkPump.Until(() => host.Widget.IsMapped && host.Widget.Width > 0);
		GtkPump.For(250);
		return (win, WidgetPixels.Capture(host.Widget));
	}

	static void AssertBorder(WidgetPixels px, int width, int height)
	{
		var border = (171, 173, 179);
		Assert.True(Near(px.At(0, 0), 171, 173, 179), $"square corner, was {px.At(0, 0)}");
		Assert.True(Near(px.At(0, height / 2), border.Item1, border.Item2, border.Item3), "left edge");
		Assert.True(Near(px.At(width - 1, height / 2), 171, 173, 179), "right edge");
		Assert.True(Near(px.At(width / 2, height - 1), 171, 173, 179), "bottom edge");
		Assert.True(Near(px.At(1, height / 2), 255, 255, 255), $"white right inside the border, was {px.At(1, height / 2)}");
	}

	[Fact]
	public void SingleLine_has_a_square_1px_ABADB3_border_and_a_white_fill() => Run(() =>
	{
		var (win, px) = Show(new TextBox(), 100, 23);
		try { AssertBorder(px, 100, 23); }
		finally { win.Close(); }
	});

	[Fact]
	public void Multiline_has_the_same_border() => Run(() =>
	{
		var (win, px) = Show(new TextBox { AcceptsReturn = true }, 100, 60);
		try { AssertBorder(px, 100, 60); }
		finally { win.Close(); }
	});

	[Fact]
	public void Disabled_box_is_the_whole_control_at_0_56_opacity() => Run(() =>
	{
		var (win, px) = Show(new TextBox { IsEnabled = false }, 100, 23);
		try
		{
			// White at 0.56 over (0,128,0): 143 red, 199 green, 143 blue.
			var c = px.At(80, 11);
			Assert.True(Near(c, 143, 199, 143), $"disabled fill blends with the backdrop, was {c}");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Explicit_Background_overrides_the_default_white() => Run(() =>
	{
		var (win, px) = Show(new TextBox { Background = Brushes.Red }, 100, 23);
		try { Assert.True(Near(px.At(80, 11), 255, 0, 0), $"was {px.At(80, 11)}"); }
		finally { win.Close(); }
	});

	[Fact]
	public void Multiline_translucent_Background_blends_with_the_backdrop() => Run(() =>
	{
		// The box paints the Background, as WPF's Border does; the text area adds no white under it.
		var brush = new SolidColorBrush(Color.FromArgb(0xB3, 0xFF, 0xFF, 0xFF));
		var (win, px) = Show(new TextBox { TextWrapping = TextWrapping.Wrap, Background = brush }, 100, 40);
		try
		{
			// 0.7 white over (0,128,0): 179 red, 217 green, 179 blue.
			var c = px.At(80, 20);
			Assert.True(Near(c, 179, 217, 179), $"translucent fill blends with the backdrop, was {c}");
		}
		finally { win.Close(); }
	});

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void BorderBrush_alone_recolours_the_1px_frame(bool multiline) => Run(() =>
	{
		var (win, px) = Show(new TextBox { AcceptsReturn = multiline, BorderBrush = Brushes.Red }, 100, 40);
		try
		{
			Assert.True(Near(px.At(0, 20), 255, 0, 0), $"left edge, was {px.At(0, 20)}");
			Assert.True(Near(px.At(50, 39), 255, 0, 0), $"bottom edge, was {px.At(50, 39)}");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Wrapping_box_with_an_explicit_Height_wraps_and_clips() => Run(() =>
	{
		var tb = new TextBox { TextWrapping = TextWrapping.Wrap, Text = "2675 Middlefield Rd" };
		var (win, px) = Show(tb, 60, 23);
		try
		{
			var view = (Gtk.TextView)((Gtk.ScrolledWindow)tb.Widget).Child!;
			Assert.Equal(Gtk.WrapMode.WordChar, view.WrapMode);
			AssertBorder(px, 60, 23);
			var scroller = (Gtk.ScrolledWindow)tb.Widget;
			Assert.True(scroller.Vadjustment.Upper > scroller.Vadjustment.PageSize, "the wrapped text overflows the box");
		}
		finally { win.Close(); }
	});
}
