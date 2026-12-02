using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>WPF's Aero2 ComboBox and CheckBox on real widgets, and a ComboBox with nothing selected showing nothing.</summary>
public class ComboBoxCheckBoxChromeGtkTests : WpfGtkTestBase
{
	static bool Near((int R, int G, int B) c, int r, int g, int b) =>
		Math.Abs(c.R - r) <= 3 && Math.Abs(c.G - g) <= 3 && Math.Abs(c.B - b) <= 3;

	static Window Show(params FrameworkElement[] children)
	{
		var stack = new StackPanel { Background = new SolidColorBrush(Color.FromRgb(0, 128, 0)) };
		foreach (var child in children)
		{
			child.HorizontalAlignment = HorizontalAlignment.Left;
			stack.Children.Add(child);
		}
		var win = new Window { Content = stack, Width = 300, Height = 200 };
		win.Show();
		GtkPump.Until(() => stack.Widget.IsMapped && stack.Widget.Width > 0);
		GtkPump.For(250);
		return win;
	}

	static ComboBox Gender() => new ComboBox { Width = 120, Items = { "m", "f" } };

	static Gtk.Widget Row(Gtk.Widget parent)
	{
		for (var w = parent.FirstChild; w != null; w = w.NextSibling)
			if (w.CssName == "row") return w;
			else if (!(w is Gtk.Popover) && Row(w) is { } found) return found;
		return null!;
	}

	[Fact]
	public void Unselected_ComboBox_has_no_selection_and_no_text_and_shows_none() => Run(() =>
	{
		var cb = Gender();
		var win = Show(cb);
		try
		{
			Assert.Equal(-1, cb.SelectedIndex);
			Assert.Null(cb.SelectedItem);
			Assert.Equal(string.Empty, cb.Text);
			Assert.Equal(0, Row(cb.Widget).Opacity);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Selecting_an_item_shows_it_and_clearing_hides_it_again() => Run(() =>
	{
		var cb = Gender();
		var win = Show(cb);
		try
		{
			cb.SelectedIndex = 1;
			Assert.Equal(1, Row(cb.Widget).Opacity);
			Assert.Equal("f", cb.Text);
			cb.SelectedItem = null;
			Assert.Equal(0, Row(cb.Widget).Opacity);
			Assert.Equal(string.Empty, cb.Text);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_GTK_pick_while_nothing_is_selected_selects_the_item() => Run(() =>
	{
		var cb = Gender();
		var win = Show(cb);
		try
		{
			((Gtk.DropDown)cb.Widget).Selected = 1;
			Assert.Equal(1, cb.SelectedIndex);
			Assert.Equal("f", cb.SelectedItem);
			Assert.Equal(1, Row(cb.Widget).Opacity);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_row_activation_of_the_item_GTK_already_holds_selects_it_while_nothing_is_selected() => Run(() =>
	{
		var cb = Gender();
		var win = Show(cb);
		try
		{
			typeof(ComboBox).GetMethod("OnPopupRowActivated",
				System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
				.Invoke(cb, new object[] { 0u });
			Assert.Equal(0, cb.SelectedIndex);
			Assert.Equal("m", cb.SelectedItem);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Natural_height_is_22() => Run(() =>
	{
		SegoeUi.Require();
		var cb = Gender();
		var win = Show(cb);
		try { Assert.Equal(22, cb.ActualHeight); }
		finally { win.Close(); }
	});

	[Fact]
	public void ComboBox_has_a_square_1px_ACACAC_border_and_a_light_gradient() => Run(() =>
	{
		SegoeUi.Require();
		var cb = Gender();
		var win = Show(cb);
		try
		{
			var px = WidgetPixels.Capture(cb.Widget);
			Assert.True(Near(px.At(0, 0), 172, 172, 172), $"square corner, was {px.At(0, 0)}");
			Assert.True(Near(px.At(0, 11), 172, 172, 172), "left edge");
			Assert.True(Near(px.At(60, 21), 172, 172, 172), "bottom edge");
			var top = px.At(60, 1);
			var bottom = px.At(60, 20);
			Assert.True(top.R > bottom.R, $"gradient gets darker downwards, {top} then {bottom}");
			Assert.InRange(top.R, 232, 245);
			Assert.InRange(bottom.R, 225, 238);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void ComboBox_chevron_is_dark_and_small_near_the_right_edge() => Run(() =>
	{
		var cb = Gender();
		var win = Show(cb);
		try
		{
			var px = WidgetPixels.Capture(cb.Widget);
			int minX = int.MaxValue, maxX = -1;
			for (int x = 90; x < 119; x++)
				for (int y = 3; y < 19; y++)
				{
					var c = px.At(x, y);
					if (c.R < 150) { minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); }
				}
			Assert.True(maxX >= 0, "a chevron is drawn");
			Assert.InRange(maxX - minX + 1, 3, 8);
			Assert.InRange(119 - maxX, 5, 11);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Explicit_ComboBox_Background_wins() => Run(() =>
	{
		var cb = Gender();
		cb.Background = Brushes.Red;
		var win = Show(cb);
		try
		{
			var c = WidgetPixels.Capture(cb.Widget).At(60, 11);
			Assert.True(Near(c, 255, 0, 0), $"was {c}");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void CheckBox_glyph_is_a_14x13_box_with_a_707070_border_and_white_fill() => Run(() =>
	{
		var chk = new CheckBox { Content = "Main contact" };
		var win = Show(chk);
		try
		{
			var px = WidgetPixels.Capture(chk.Widget);
			int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
			for (int x = 0; x < 16; x++)
				for (int y = 0; y < px.Height; y++)
					if (Near(px.At(x, y), 112, 112, 112))
					{
						minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
						minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
					}
			Assert.Equal(14, maxX - minX + 1);
			Assert.Equal(13, maxY - minY + 1);
			Assert.True(Near(px.At(minX + 6, minY + 6), 255, 255, 255), "white fill");
			Assert.True(Near(px.At(minX, minY), 112, 112, 112), "square corner");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void CheckBox_content_starts_6px_after_the_glyph_box() => Run(() =>
	{
		var chk = new CheckBox { Content = "Main contact" };
		var win = Show(chk);
		try
		{
			var label = (Gtk.Label)chk.Widget.LastChild!;
			Assert.Equal(20, label.Allocation.X);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void CheckBox_glyph_is_top_aligned_at_y1_and_the_on_a_tall_line() => Run(() =>
	{
		var chk = new CheckBox { Content = new TextBlock { Text = "Main contact", FontSize = 40 } };
		var win = Show(chk);
		try
		{
			Assert.Equal(VerticalAlignment.Top, chk.VerticalContentAlignment);
			var glyph = chk.Widget.FirstChild!;
			Assert.True(chk.ActualHeight > 40, $"tall, was {chk.ActualHeight}");
			Assert.Equal(1, glyph.Allocation.Y);
			Assert.Equal(1, glyph.Allocation.X);
			Assert.Equal(14, glyph.Allocation.Width);
			Assert.Equal(13, glyph.Allocation.Height);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void ComboBox_chevron_is_the_5x4_Aero2_path_12px_from_the_right_edge() => Run(() =>
	{
		SegoeUi.Require();
		var cb = Gender();
		var win = Show(cb);
		try
		{
			var px = WidgetPixels.Capture(cb.Widget);
			int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
			for (int x = 90; x < px.Width - 1; x++)
				for (int y = 3; y < px.Height - 3; y++)
					if (px.At(x, y).R < 200)
					{
						minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
						minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
					}
			Assert.True(maxX >= 0, "a chevron is drawn");
			Assert.Equal(px.Width - 12, minX);
			Assert.Equal(5, maxX - minX + 1);
			Assert.Equal(4, maxY - minY + 1);
			Assert.Equal(8, minY);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void CheckBox_default_style_is_Aero2_Top_Left_with_the_4_minus1_content_padding() => Run(() =>
	{
		System.Windows.Themes.Generic.Register();
		var style = System.Windows.Themes.ThemeManager.FindDefaultStyle(typeof(CheckBox))!;
		object? Value(DependencyProperty p) => style.Setters.OfType<Setter>().Last(s => s.Property == p).Value;
		Assert.Equal(VerticalAlignment.Top, Value(Control.VerticalContentAlignmentProperty));
		Assert.Equal(HorizontalAlignment.Left, Value(Control.HorizontalContentAlignmentProperty));
		Assert.Equal(new Thickness(4, -1, 0, 0), Value(Control.PaddingProperty));
	});
}
