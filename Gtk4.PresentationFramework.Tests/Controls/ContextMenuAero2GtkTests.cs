using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Appearance;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// A ContextMenu looks and opens like WPF's Aero2 menu (measured from WPF): a square frame with the icon gutter, flat
/// rows, its top-left corner at the right-click point, and an element header hosted as itself.
/// </summary>
public class ContextMenuAero2GtkTests : WpfGtkTestBase
{
	static T Shown<T>(UIElement content, System.Func<T> body)
	{
		var win = new WpfWindow { Width = 400, Height = 300, Content = content };
		try
		{
			win.Show();
			GtkPump.Until(() => content.Widget.IsMapped);
			GtkPump.For(150);
			return body();
		}
		finally { win.Close(); }
	}

	static ContextMenu FilterMenu(out TextBox textBox, out MenuItem first)
	{
		var menu = new ContextMenu();
		first = new MenuItem { Header = "Clear all filters" };
		menu.Items.Add(first);
		textBox = new TextBox { Width = 140 };
		var panel = new WrapPanel();
		panel.Children.Add(textBox);
		panel.Children.Add(new Border { Width = 40, Height = 18, Background = System.Windows.Media.Brushes.Gray });
		menu.Items.Add(new MenuItem { Header = panel, StaysOpenOnClick = true });
		menu.Items.Add(new MenuItem { Header = "Select items" });
		return menu;
	}

	[Fact]
	public void A_right_click_opens_the_menu_at_the_mouse_point_without_an_arrow() => Run(() =>
	{
		var target = new Border { Width = 200, Height = 100, Background = System.Windows.Media.Brushes.White };
		var menu = FilterMenu(out _, out _);
		target.ContextMenu = menu;
		var (pointing, arrow, isOpen) = Shown(target, () =>
		{
			target.DispatchGtkButton(null, 3, new Point(37, 21), 1, pressed: true);
			target.DispatchGtkButton(null, 3, new Point(37, 21), 1, pressed: false);
			GtkPump.For(100);
			var result = (menu.GtkPopover!.PointingTo, menu.GtkPopover.HasArrow, menu.IsOpen);
			menu.IsOpen = false;
			return result;
		});
		Assert.True(isOpen);
		Assert.False(arrow);
		Assert.Equal((37, 21), (pointing.X, pointing.Y));
	});

	[Fact]
	public void An_element_header_is_hosted_as_itself_and_text_headers_are_left_aligned_rows() => Run(() =>
	{
		var menu = FilterMenu(out var textBox, out var first);
		var target = new Border { Width = 200, Height = 100, ContextMenu = menu };
		var (hosted, firstIsRow, xalign) = Shown(target, () =>
		{
			menu.Open(target.Widget);
			GtkPump.For(100);
			var inRow = false;
			for (var w = textBox.Widget.Parent; w != null; w = w.Parent)
				if (System.Array.IndexOf(w.CssClasses, ContextMenu.ItemClass) >= 0) inRow = true;
			var label = (Gtk.Label)first.Widget.FirstChild!;
			var result = (inRow, System.Array.IndexOf(first.Widget.CssClasses, ContextMenu.ItemClass) >= 0, label.Xalign);
			menu.IsOpen = false;
			return result;
		});
		Assert.True(hosted, "the TextBox is not inside its menu item row");
		Assert.True(firstIsRow);
		Assert.Equal(0f, xalign);
	});

	[Fact]
	public void The_menu_has_the_Aero2_frame_gutter_and_22_px_rows() => Run(() =>
	{
		var menu = FilterMenu(out _, out _);
		var target = new Border { Width = 200, Height = 100, ContextMenu = menu };
		var (frame, gutter, line, rows, width) = Shown(target, () =>
		{
			menu.Open(target.Widget, new Point(10, 10));
			GtkPump.For(200);
			var px = WidgetPixels.Capture(menu.GtkPopover!);
			// The frame starts where the shadow's extent ends; find its left edge on a row.
			int left = 0;
			while (left < px.Width && px.AlphaAt(left, 20) < 255) left++;
			int top = 0;
			while (top < px.Height && px.AlphaAt(left + 10, top) < 255) top++;
			int bottom = top + 1;
			while (bottom < px.Height && px.AlphaAt(left + 10, bottom) == 255) bottom++;
			int right = left + 1;
			while (right < px.Width && px.AlphaAt(right, top + 20) == 255) right++;
			var result = (px.At(left, top + 20), px.At(left + 10, top + 20), px.At(left + 31, top + 20),
				bottom - top - 2 - 4, right - left);
			menu.IsOpen = false;
			return result;
		});
		Assert.True(frame.R == 0x95 && frame.G == 0x95 && frame.B == 0x95, $"frame was {frame}");
		Assert.True(gutter.R == 0xF1 && gutter.G == 0xF1 && gutter.B == 0xF1, $"gutter was {gutter}");
		Assert.True(line.R == 0xE2 && line.G == 0xE3 && line.B == 0xE3, $"gutter line was {line}");
		// The WrapPanel row wraps on GTK before 4.22 (see GtkVersion.FlowBoxMeasuresOneLine): taller and narrower.
		if (GtkVersion.FlowBoxMeasuresOneLine)
		{
			Assert.Equal(3 * 22, rows);
			// WPF: 39 px from the frame to the content (here 140 + 40), 54 px from it to the frame end.
			Assert.Equal(39 + 140 + 40 + 54, width);
		}
		else
		{
			// Known one-child-per-line gap on GTK < 4.22 (values seen on 4.14); update when it is fixed.
			Assert.Equal(85, rows);
			Assert.Equal(233, width);
		}
	});

	[Fact]
	public void WrapPanel_children_touch_and_an_explicit_TextBox_Width_is_exact() => Run(() =>
	{
		var panel = new WrapPanel();
		var textBox = new TextBox { Width = 140 };
		var box = new Border { Width = 30, Height = 20 };
		panel.Children.Add(textBox);
		panel.Children.Add(box);
		var outer = new StackPanel { Orientation = Orientation.Horizontal };
		outer.Children.Add(panel);
		var (natural, panelHeight, rowHeight) = Shown(outer, () =>
		{
			// The measure covers the border box, as WPF's Width does (Gtk.Widget.Width is the content box).
			textBox.Widget.Measure(Gtk.Orientation.Horizontal, -1, out _, out int nat, out _, out _);
			textBox.Widget.Measure(Gtk.Orientation.Vertical, -1, out _, out int textHeight, out _, out _);
			panel.Widget.Measure(Gtk.Orientation.Vertical, -1, out _, out int height, out _, out _);
			return (nat, height, System.Math.Max(textHeight, 20));
		});
		Assert.Equal(140, natural);
		// No padding around the children: the line is as tall as its tallest child.
		if (GtkVersion.FlowBoxMeasuresOneLine)
			Assert.Equal(rowHeight, panelHeight);
		else
			Assert.True(panelHeight > rowHeight, $"expected one child per line, panel height {panelHeight}");
	});
}
