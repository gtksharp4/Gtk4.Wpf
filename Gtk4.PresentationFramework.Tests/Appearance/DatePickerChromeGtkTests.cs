using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>WPF's DatePicker: culture-formatted text, 'Select a date' watermark, one compact 26 px bordered control.</summary>
public class DatePickerChromeGtkTests : WpfGtkTestBase
{
	// Widget tree: border box > [text box > overlay > (sizer, entry), calendar menu button].
	static Gtk.Box TextBoxOf(DatePicker dp) => (Gtk.Box)((Gtk.Box)dp.Widget).FirstChild!;

	static Gtk.Entry EntryOf(DatePicker dp) => (Gtk.Entry)((Gtk.Overlay)TextBoxOf(dp).FirstChild!).LastChild!;

	static void WithCulture(string name, Action body)
	{
		var saved = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = new CultureInfo(name);
		try { body(); }
		finally { CultureInfo.CurrentCulture = saved; }
	}

	[Fact]
	public void Text_uses_the_current_culture_short_date_pattern() => Run(() => WithCulture("it-IT", () =>
	{
		var dp = new DatePicker { SelectedDate = new DateTime(2017, 3, 4) };
		Assert.Equal("04/03/2017", dp.Text);
		Assert.Equal("04/03/2017", EntryOf(dp).Text);
	}));

	[Fact]
	public void An_explicit_Language_wins_over_the_current_culture() => Run(() => WithCulture("it-IT", () =>
	{
		var dp = new DatePicker { Language = XmlLanguage.GetLanguage("en-US"), SelectedDate = new DateTime(2017, 3, 4) };
		Assert.Equal("3/4/2017", dp.Text);
	}));

	[Fact]
	public void Language_inherited_from_an_ancestor_counts_as_explicit() => Run(() => WithCulture("it-IT", () =>
	{
		var dp = new DatePicker { SelectedDate = new DateTime(2017, 3, 4) };
		var panel = new StackPanel { Language = XmlLanguage.GetLanguage("en-US") };
		panel.Children.Add(dp);
		dp.SelectedDate = new DateTime(2017, 3, 5);
		Assert.Equal("3/5/2017", dp.Text);
	}));

	[Fact]
	public void Long_format_uses_the_long_date_pattern() => Run(() => WithCulture("en-US", () =>
	{
		var dp = new DatePicker { SelectedDateFormat = DatePickerFormat.Long, SelectedDate = new DateTime(2017, 3, 4) };
		Assert.Equal("Saturday, March 4, 2017", dp.Text);
	}));

	[Fact]
	public void Typed_text_is_parsed_with_the_culture() => Run(() => WithCulture("it-IT", () =>
	{
		var dp = new DatePicker();
		var entry = EntryOf(dp);
		entry.Text = "04/03/2017";
		Assert.Equal(new DateTime(2017, 3, 4), dp.SelectedDate);
	}));

	[Fact]
	public void Empty_picker_shows_the_Select_a_date_watermark() => Run(() =>
	{
		var dp = new DatePicker();
		var entry = EntryOf(dp);
		Assert.Equal("Select a date", entry.PlaceholderText);
	});

	[Fact]
	public void Natural_size_is_one_compact_26px_high_control() => Run(() => WithCulture("it-IT", () =>
	{
		SegoeUi.Require();
		var empty = new DatePicker { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
		var filled = new DatePicker
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			SelectedDate = new DateTime(2017, 3, 4),
		};
		var stack = new StackPanel();
		stack.Children.Add(empty);
		stack.Children.Add(filled);
		var win = new Window { Content = stack, Width = 320, Height = 200 };
		win.Show();
		try
		{
			GtkPump.Until(() => empty.Widget.IsMapped && empty.Widget.Width > 0);
			GtkPump.For(250);
			Assert.Equal(26, empty.ActualHeight);
			Assert.Equal(26, filled.ActualHeight);
			Assert.InRange(empty.ActualWidth, 99, 105);
			Assert.InRange(filled.ActualWidth, 99, 105);
		}
		finally { win.Close(); }
	}));

	static (Window Win, WidgetPixels Px) ShowOnGreen(DatePicker dp)
	{
		dp.HorizontalAlignment = HorizontalAlignment.Left;
		dp.VerticalAlignment = VerticalAlignment.Top;
		var host = new Grid { Background = new SolidColorBrush(Color.FromRgb(0, 128, 0)), Width = 200, Height = 60 };
		host.Children.Add(dp);
		var win = new Window { Content = host, Width = 300, Height = 200 };
		win.Show();
		GtkPump.Until(() => host.Widget.IsMapped && host.Widget.Width > 0 && dp.Widget.Width > 0);
		GtkPump.For(250);
		return (win, WidgetPixels.Capture(host.Widget));
	}

	static bool Near((int R, int G, int B) c, int r, int g, int b, int tol = 6) =>
		Math.Abs(c.R - r) <= tol && Math.Abs(c.G - g) <= tol && Math.Abs(c.B - b) <= tol;

	[Fact]
	public void Structure_is_a_padded_border_around_a_text_box_and_a_20px_button() => Run(() => WithCulture("it-IT", () =>
	{
		var dp = new DatePicker { SelectedDate = new DateTime(2017, 3, 4) };
		var (win, _) = ShowOnGreen(dp);
		try
		{
			var textBox = TextBoxOf(dp);
			var button = (Gtk.MenuButton)textBox.NextSibling!;
			Assert.Equal(26, dp.ActualHeight);
			Assert.Equal(20, textBox.Height);
			Assert.Equal(26, button.Width); // 20 px button with a 3 px margin on each side
			Assert.Equal(dp.Widget.Width, textBox.Width + button.Width); // content, inside the 1 px border and 2 px padding
		}
		finally { win.Close(); }
	}));

	[Fact]
	public void Padding_around_the_text_box_is_transparent_and_the_text_box_is_white() => Run(() => WithCulture("it-IT", () =>
	{
		var dp = new DatePicker { SelectedDate = new DateTime(2017, 3, 4) };
		var (win, px) = ShowOnGreen(dp);
		try
		{
			Assert.True(Near(px.At(1, 12), 0, 128, 0), $"left padding, was {px.At(1, 12)}");
			Assert.True(Near(px.At(30, 1), 0, 128, 0), $"top padding, was {px.At(30, 1)}");
			Assert.True(Near(px.At(30, 24), 0, 128, 0), $"bottom padding, was {px.At(30, 24)}");
			Assert.True(Near(px.At(3, 12), 255, 255, 255), $"text box, was {px.At(3, 12)}");
			Assert.True(Near(px.At(3, 3), 255, 255, 255), $"text box corner, was {px.At(3, 3)}");
		}
		finally { win.Close(); }
	}));

	[Fact]
	public void Text_is_top_aligned_in_the_text_box() => Run(() => WithCulture("it-IT", () =>
	{
		var dp = new DatePicker { SelectedDate = new DateTime(2017, 3, 4) };
		var (win, px) = ShowOnGreen(dp);
		try
		{
			int firstInk = -1;
			for (int y = 3; y < 23 && firstInk < 0; y++)
				for (int x = 6; x < 60; x++)
					if (px.At(x, y).R < 140) { firstInk = y; break; }
			// WPF: the text box starts at y 3 and the digits' ink at y 7 (4 px below the box top).
			Assert.InRange(firstInk, 6, 8);
		}
		finally { win.Close(); }
	}));

	[Fact]
	public void Calendar_button_is_drawn_from_the_template_with_a_blue_header_and_dark_edges() => Run(() =>
	{
		var dp = new DatePicker();
		var (win, px) = ShowOnGreen(dp);
		try
		{
			var button = (Gtk.MenuButton)TextBoxOf(dp).NextSibling!;
			int left = (int)dp.ActualWidth - 3 - 3 - 20;
			var header = px.At(left + 4, 6);
			Assert.True(header.B > header.R + 30, $"blue header, was {header}");
			var top = px.At(left + 4, 4);
			Assert.True(Math.Abs(top.R - top.G) < 14 && top.R < 0x90, $"grey top edge, was {top}");
			Assert.True(Near(px.At(left + 10, 21), 0x40, 0x40, 0x40, 14), $"dark bottom edge, was {px.At(left + 10, 21)}");
			Assert.True(px.At(left + 3, 18).R > 0xB0, $"light page, was {px.At(left + 3, 18)}");
		}
		finally { win.Close(); }
	});
}
