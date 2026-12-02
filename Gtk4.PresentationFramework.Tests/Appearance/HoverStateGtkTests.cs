using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>
/// WPF's hover and pressed looks: the Aero2 Button faces (also on a button with no local Background, which had none)
/// and the DataGrid column header gradients. The GTK pseudo-class is set by hand where a real pointer is unavailable.
/// </summary>
public class HoverStateGtkTests : WpfGtkTestBase
{
	static Window Host(FrameworkElement el)
	{
		el.IsHitTestVisible = false;
		var win = new Window { Content = el, Width = 300, Height = 200 };
		win.Show();
		Assert.True(GtkPump.Until(() => el.Widget.IsMapped && el.Widget.Width > 0), "control never allocated");
		return win;
	}

	static (int R, int G, int B) FaceWith(FrameworkElement el, Gtk.StateFlags flags)
	{
		var win = Host(el);
		el.Widget.SetStateFlags(flags, false);
		GtkPump.For(250);
		var face = WidgetPixels.Capture(el.Widget).At(6, 20);
		win.Close();
		return face;
	}

	static bool Near((int R, int G, int B) c, int r, int g, int b) =>
		Math.Abs(c.R - r) <= 3 && Math.Abs(c.G - g) <= 3 && Math.Abs(c.B - b) <= 3;

	[Fact]
	public void Default_button_hover_shows_the_aero2_mouse_over_face() => Run(() =>
	{
		var face = FaceWith(new Button { Content = "x", Height = 40 }, Gtk.StateFlags.Prelight);
		Assert.True(Near(face, 0xBE, 0xE6, 0xFD), face.ToString());
	});

	[Fact]
	public void Default_button_pressed_shows_the_aero2_pressed_face() => Run(() =>
	{
		var face = FaceWith(new Button { Content = "x", Height = 40 }, Gtk.StateFlags.Active);
		Assert.True(Near(face, 0xC4, 0xE5, 0xF6), face.ToString());
	});

	[Fact]
	public void Default_button_at_rest_keeps_the_theme_face() => Run(() =>
	{
		var face = FaceWith(new Button { Content = "x", Height = 40 }, Gtk.StateFlags.Normal);
		Assert.False(Near(face, 0xBE, 0xE6, 0xFD), face.ToString());
	});

	[Fact]
	public void Default_toggle_and_repeat_buttons_hover_too() => Run(() =>
	{
		var toggle = FaceWith(new ToggleButton { Content = "x", Height = 40 }, Gtk.StateFlags.Prelight);
		var repeat = FaceWith(new RepeatButton { Content = "x", Height = 40 }, Gtk.StateFlags.Prelight);
		Assert.True(Near(toggle, 0xBE, 0xE6, 0xFD), toggle.ToString());
		Assert.True(Near(repeat, 0xBE, 0xE6, 0xFD), repeat.ToString());
	});

	[Fact]
	public void Button_with_an_application_template_keeps_its_own_look_on_hover() => Run(() =>
	{
		var template = new ControlTemplate
		{
			Factory = () => new Border { Background = Brushes.Red, Height = 40, Width = 100 },
		};
		var face = FaceWith(new Button { Template = template }, Gtk.StateFlags.Prelight);
		Assert.True(face.R > 200 && face.G < 60, face.ToString());
	});

	[Fact]
	public void Button_with_a_theme_template_gets_no_aero2_state_class() => Run(() =>
	{
		var b = new Button { Template = new ControlTemplate { Factory = () => new Border(), IsThemeTemplate = true } };
		_ = b.Widget;
		Assert.False(b.Widget.HasCssClass("wpf-aero-button"));
		b.ClearValue(Control.TemplateProperty);
		Assert.True(b.Widget.HasCssClass("wpf-aero-button"));
	});

	[Fact]
	public void IsMouseOver_triggers_of_a_button_style_fire() => Run(() =>
	{
		var style = new Style(typeof(Button));
		var trigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
		trigger.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Red));
		style.Triggers.Add(trigger);
		var b = new Button { Content = "x", Style = style };
		var win = Host(b);
		b.SimulateMouseEnterForTest();
		Assert.True(b.IsMouseOver);
		Assert.Equal(Colors.Red, ((SolidColorBrush)b.Background!).Color);
		b.SimulateMouseLeaveForTest();
		Assert.False(b.IsMouseOver);
		Assert.NotEqual(Colors.Red, (b.Background as SolidColorBrush)?.Color);
		win.Close();
	});

	[Fact]
	public void Button_motion_controller_is_attached_for_IsMouseOver() => Run(() =>
	{
		var b = new Button();
		var model = b.Widget.ObserveControllers();
		bool found = false;
		for (uint i = 0; i < model.NItems; i++)
			found |= model.GetObject(i) is Gtk.EventControllerMotion;
		Assert.True(found);
	});

	// ── DataGrid column headers ──────────────────────────────────────────────────

	static DataGrid Grid(bool sorted)
	{
		var grid = new DataGrid { AutoGenerateColumns = false, Width = 300, Height = 150, CanUserAddRows = false };
		var col = new DataGridTextColumn { Header = "Name", Binding = new System.Windows.Data.Binding("Name") };
		grid.Columns.Add(col);
		grid.ItemsSource = new[] { new Row("a"), new Row("b") };
		if (sorted) col.SortDirection = ListSortDirection.Ascending;
		return grid;
	}

	sealed record Row(string Name);

	static Gtk.Widget FindHeader(Gtk.Widget root)
	{
		Gtk.Widget? found = null;
		void Walk(Gtk.Widget w)
		{
			if (found == null && w.HasCssClass(DataGrid.HeaderClass) && !w.HasCssClass(DataGrid.HeaderFillerClass))
				found = w;
			for (var c = w.FirstChild; c != null; c = c.NextSibling) Walk(c);
		}
		Walk(root);
		return found ?? throw new InvalidOperationException("no column header");
	}

	[Fact]
	public void Chrome_css_has_hover_and_pressed_rules_for_headers_without_parse_errors() => Run(() =>
	{
		var grid = Grid(false);
		_ = grid.Widget;
		Assert.Contains(".wpf-datagrid-header:not(.wpf-datagrid-header-filler):hover", grid.ChromeCss);
		Assert.Contains(".wpf-datagrid-header:not(.wpf-datagrid-header-filler):active", grid.ChromeCss);
		Assert.Contains(".wpf-datagrid-header.wpf-datagrid-header-sorted:hover", grid.ChromeCss);
		Assert.True(grid.ChromeCss.IndexOf(":active", StringComparison.Ordinal)
			> grid.ChromeCss.IndexOf(":hover", StringComparison.Ordinal));
	});

	[Fact]
	public void Header_at_rest_is_the_white_gradient() => Run(() =>
	{
		var grid = Grid(false);
		var win = Host(grid);
		GtkPump.For(250);
		var header = FindHeader(grid.Widget);
		var c = WidgetPixels.Capture(header).At(header.Width / 2, 2);
		win.Close();
		Assert.InRange(c.R, 0xF8, 0xFF);
	});

	[Fact]
	public void Header_hover_and_pressed_turn_blue() => Run(() =>
	{
		var grid = Grid(false);
		var win = Host(grid);
		GtkPump.For(250);
		var header = FindHeader(grid.Widget);
		header.SetStateFlags(Gtk.StateFlags.Prelight, false);
		GtkPump.For(250);
		var hover = WidgetPixels.Capture(header).At(header.Width / 2, 2);
		header.SetStateFlags(Gtk.StateFlags.Prelight | Gtk.StateFlags.Active, false);
		GtkPump.For(250);
		var pressed = WidgetPixels.Capture(header).At(header.Width / 2, 2);
		win.Close();
		Assert.True(Near(hover, 0xEB, 0xF4, 0xFC), hover.ToString());
		Assert.True(Near(pressed, 0xDA, 0xEC, 0xFC), pressed.ToString());
	});

	[Fact]
	public void Sorted_header_hover_is_darker_than_the_sorted_header_at_rest() => Run(() =>
	{
		var grid = Grid(true);
		var win = Host(grid);
		GtkPump.For(250);
		var header = FindHeader(grid.Widget);
		var rest = WidgetPixels.Capture(header).At(header.Width / 2, 2);
		header.SetStateFlags(Gtk.StateFlags.Prelight, false);
		GtkPump.For(250);
		var hover = WidgetPixels.Capture(header).At(header.Width / 2, 2);
		win.Close();
		Assert.True(Near(rest, 0xF2, 0xF9, 0xFC), rest.ToString());
		Assert.True(Near(hover, 0xE4, 0xF3, 0xFB), hover.ToString());
	});

	[Fact]
	public void Header_filler_has_no_hover_look() => Run(() =>
	{
		var grid = Grid(false);
		var win = Host(grid);
		GtkPump.For(250);
		Gtk.Widget? filler = null;
		void Walk(Gtk.Widget w)
		{
			if (filler == null && w.HasCssClass(DataGrid.HeaderFillerClass)) filler = w;
			for (var c = w.FirstChild; c != null; c = c.NextSibling) Walk(c);
		}
		Walk(grid.Widget);
		Assert.NotNull(filler);
		filler!.SetStateFlags(Gtk.StateFlags.Prelight, false);
		GtkPump.For(250);
		var c = WidgetPixels.Capture(filler).At(filler.Width / 2, 2);
		win.Close();
		Assert.False(Near(c, 0xEB, 0xF4, 0xFC), c.ToString());
	});
}
