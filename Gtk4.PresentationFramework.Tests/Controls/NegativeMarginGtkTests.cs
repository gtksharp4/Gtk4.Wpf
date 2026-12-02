using System;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>Real GTK: a negative Margin outside Grid/Canvas places the child outside its slot, as WPF does.</summary>
public class NegativeMarginGtkTests : WpfGtkTestBase
{
	static Border Box(double height = 30, double width = double.NaN, Thickness margin = default) =>
		new Border { Height = height, Width = width, Margin = margin };

	static WpfWindow Show(FrameworkElement content, double width = 300, double height = 400)
	{
		var window = new WpfWindow { Width = width, Height = height, Content = content };
		window.Show();
		GtkState.Require(() => content.RenderSize.Width > 0 && content.RenderSize.Height > 0, "layout", content);
		GtkPump.For(150);
		return window;
	}

	static Graphene.Rect Bounds(UIElement element, UIElement relativeTo)
	{
		Assert.True(element.Widget.ComputeBounds(relativeTo.Widget, out var bounds));
		return bounds;
	}

	static void Equal(double expected, double actual) => Assert.InRange(actual, expected - 1, expected + 1);

	static int Natural(UIElement element, Gtk.Orientation orientation)
	{
		element.Widget.Measure(orientation, -1, out _, out int natural, out _, out _);
		return natural;
	}

	static StackPanel Stack(Orientation orientation = Orientation.Vertical) =>
		new StackPanel { Orientation = orientation, VerticalAlignment = VerticalAlignment.Top };

	[Fact]
	public void Vertical_StackPanel_child_overflows_its_slot_and_the_next_sibling_moves_up() => Run(() =>
	{
		var panel = Stack();
		var a = Box(margin: new Thickness(-12, -10, 0, 0));
		var b = Box();
		panel.Children.Add(a);
		panel.Children.Add(b);
		var window = Show(panel);
		try
		{
			var r = Bounds(a, panel);
			Equal(-12, r.X);
			Equal(-10, r.Y);
			Equal(20, Bounds(b, panel).Y);
			Equal(50, Natural(panel, Gtk.Orientation.Vertical));
			Equal(panel.ActualWidth + 12, a.ActualWidth);
			Assert.Equal(0, a.Widget.MarginTop);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Horizontal_StackPanel_negative_right_margin_pulls_the_sibling_in() => Run(() =>
	{
		var panel = Stack(Orientation.Horizontal);
		var a = Box(width: 40, margin: new Thickness(0, 0, -15, 0));
		var b = Box(width: 40);
		panel.Children.Add(a);
		panel.Children.Add(b);
		var window = Show(panel);
		try
		{
			Equal(25, Bounds(b, panel).X);
			Equal(65, Natural(panel, Gtk.Orientation.Horizontal));
		}
		finally { window.Close(); }
	});

	[Fact]
	public void DockPanel_and_WrapPanel_children_take_the_negative_margin() => Run(() =>
	{
		var dock = new DockPanel { VerticalAlignment = VerticalAlignment.Top };
		var top = Box(margin: new Thickness(0, -10, 0, 0));
		DockPanel.SetDock(top, Dock.Top);
		var rest = Box();
		dock.Children.Add(top);
		dock.Children.Add(rest);
		var window = Show(dock);
		try
		{
			Equal(-10, Bounds(top, dock).Y);
			Equal(20, Bounds(rest, dock).Y);
		}
		finally { window.Close(); }

		var wrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Top };
		var w = Box(width: 40, margin: new Thickness(-6, 0, 0, 0));
		wrap.Children.Add(w);
		window = Show(wrap);
		try
		{
			Equal(40, Bounds(w, wrap).Width);
			Assert.True(Bounds(w, wrap).X < 0);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Border_and_ContentControl_children_take_the_negative_margin() => Run(() =>
	{
		var inner = new Border { Height = 30, Margin = new Thickness(-8, -5, 0, 0) };
		var host = new Border { Child = inner, BorderThickness = new Thickness(20),
			BorderBrush = System.Windows.Media.Brushes.Black, VerticalAlignment = VerticalAlignment.Top };
		var window = Show(host);
		try
		{
			var before = Bounds(inner, host);
			inner.Margin = default;
			GtkPump.For(150);
			var r = Bounds(inner, host);
			Equal(r.X - 8, before.X);
			Equal(r.Y - 5, before.Y);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Explicit_Height_keeps_the_slot_WPF_gives_and_renders_the_full_size() => Run(() =>
	{
		var panel = Stack();
		var a = Box(height: 30, margin: new Thickness(0, -10, 0, 0));
		var b = Box();
		panel.Children.Add(a);
		panel.Children.Add(b);
		var window = Show(panel);
		try
		{
			Equal(-10, Bounds(a, panel).Y);
			Equal(30, a.ActualHeight);
			Equal(20, Bounds(b, panel).Y);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Margin_changes_after_show_and_a_reparent_into_Grid_clear_or_update_the_css() => Run(() =>
	{
		var panel = Stack();
		var a = Box(margin: new Thickness(0, -10, 0, 0));
		var b = Box();
		panel.Children.Add(a);
		panel.Children.Add(b);
		var window = Show(panel);
		try
		{
			a.Margin = new Thickness(0, 10, 0, 0);
			GtkPump.For(150);
			Equal(10, Bounds(a, panel).Y);
			Equal(40, Bounds(b, panel).Y);
			a.Margin = new Thickness(0, -10, 0, 0);
			GtkPump.For(150);
			Equal(-10, Bounds(a, panel).Y);
			Equal(20, Bounds(b, panel).Y);
			a.Margin = default;
			GtkPump.For(150);
			Equal(0, Bounds(a, panel).Y);
			Equal(30, Bounds(b, panel).Y);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Right_to_left_mirrors_the_negative_horizontal_margin() => Run(() =>
	{
		var panel = Stack();
		panel.FlowDirection = FlowDirection.RightToLeft;
		var a = Box(margin: new Thickness(-12, 0, 0, 0));
		panel.Children.Add(a);
		var window = Show(panel);
		try
		{
			// RTL: Left is the visual right side, so the 12 px extend past the right edge and X stays 0.
			Equal(0, Bounds(a, panel).X);
			Equal(panel.ActualWidth + 12, a.ActualWidth);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Fixed_width_child_with_a_negative_left_margin_renders_at_its_width_outside_the_slot() => Run(() =>
	{
		var panel = Stack();
		var a = new Border { Height = 30, Width = 100, Margin = new Thickness(-20, 0, 0, 0),
			HorizontalAlignment = HorizontalAlignment.Left };
		panel.Children.Add(a);
		var window = Show(panel);
		try
		{
			Equal(-20, Bounds(a, panel).X);
			Equal(100, a.ActualWidth);
		}
		finally { window.Close(); }
	});
}
