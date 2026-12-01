using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>WPF's DatePicker: culture-formatted text, 'Select a date' watermark, one compact 26 px bordered control.</summary>
public class DatePickerChromeGtkTests : WpfGtkTestBase
{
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
		Assert.Equal("04/03/2017", ((Gtk.Entry)((Gtk.Overlay)((Gtk.Box)dp.Widget).FirstChild!).LastChild!).Text);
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
		var entry = (Gtk.Entry)((Gtk.Overlay)((Gtk.Box)dp.Widget).FirstChild!).LastChild!;
		entry.Text = "04/03/2017";
		Assert.Equal(new DateTime(2017, 3, 4), dp.SelectedDate);
	}));

	[Fact]
	public void Empty_picker_shows_the_Select_a_date_watermark() => Run(() =>
	{
		var dp = new DatePicker();
		var entry = (Gtk.Entry)((Gtk.Overlay)((Gtk.Box)dp.Widget).FirstChild!).LastChild!;
		Assert.Equal("Select a date", entry.PlaceholderText);
	});

	[Fact]
	public void Natural_size_is_one_compact_26px_high_control() => Run(() => WithCulture("it-IT", () =>
	{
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
			Assert.InRange(empty.ActualWidth, 90, 105);
			Assert.InRange(filled.ActualWidth, 85, 115);
		}
		finally { win.Close(); }
	}));
}
