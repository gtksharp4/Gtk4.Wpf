using System;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>Real GTK: Margin shows on screen for the children of every panel and host other than Grid.</summary>
public class PanelMarginGtkTests : WpfGtkTestBase
{
	static Border Box(double height = 30, double width = double.NaN, Thickness margin = default) =>
		new Border { Height = height, Width = width, Margin = margin };

	// Assert widths against the content's ActualWidth, not the window's: under Xvfb with no window manager the
	// client-side decorations take ~10 px, so a 300 px window has a ~290 px content area.
	static WpfWindow Show(FrameworkElement content, double width = 300, double height = 400)
	{
		var window = new WpfWindow { Width = width, Height = height, Content = content };
		window.Show();
		GtkState.Require(() => content.RenderSize.Width > 0 && content.RenderSize.Height > 0, "layout", content);
		GtkPump.For(150);
		return window;
	}

	static bool TryBounds(UIElement element, UIElement relativeTo, out Graphene.Rect bounds)
		=> element.Widget.ComputeBounds(relativeTo.Widget, out bounds);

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
	public void Vertical_StackPanel_child_is_inset_by_its_margin_and_counts_in_the_natural_height() => Run(() =>
	{
		var panel = Stack();
		var a = Box(margin: new Thickness(20));
		var b = Box();
		panel.Children.Add(a);
		panel.Children.Add(b);
		var window = Show(panel);
		try
		{
			var r = Bounds(a, panel);
			Equal(20, r.X);
			Equal(20, r.Y);
			Equal(panel.ActualWidth - 40, a.ActualWidth);
			Equal(30, a.ActualHeight);
			Equal(20 + 30 + 20, Bounds(b, panel).Y);
			Equal(30 + 40 + 30, Natural(panel, Gtk.Orientation.Vertical));
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Horizontal_StackPanel_applies_an_asymmetric_margin() => Run(() =>
	{
		var panel = Stack(Orientation.Horizontal);
		var a = Box(width: 50, margin: new Thickness(5, 10, 15, 20));
		var b = Box(width: 40);
		panel.Children.Add(a);
		panel.Children.Add(b);
		var window = Show(panel);
		try
		{
			var r = Bounds(a, panel);
			Equal(5, r.X);
			Equal(10, r.Y);
			Equal(5 + 50 + 15, Bounds(b, panel).X);
			Equal(30 + 30, Natural(panel, Gtk.Orientation.Vertical));
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Alignment_and_explicit_width_apply_inside_the_margin_box() => Run(() =>
	{
		var panel = Stack();
		var right = Box(width: 50, margin: new Thickness(20));
		right.HorizontalAlignment = HorizontalAlignment.Right;
		var sized = Box(width: 100, margin: new Thickness(20));
		var left = Box(width: 50, margin: new Thickness(20));
		left.HorizontalAlignment = HorizontalAlignment.Left;
		panel.Children.Add(right);
		panel.Children.Add(sized);
		panel.Children.Add(left);
		var window = Show(panel);
		try
		{
			var r = Bounds(right, panel);
			Equal(panel.ActualWidth - 20, r.X + r.Width);
			Equal(20 + (panel.ActualWidth - 40 - 100) / 2, Bounds(sized, panel).X);
			Equal(20, Bounds(left, panel).X);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void DockPanel_children_are_inset_by_their_margins() => Run(() =>
	{
		var dock = new DockPanel { VerticalAlignment = VerticalAlignment.Stretch };
		var top = Box(margin: new Thickness(10));
		DockPanel.SetDock(top, Dock.Top);
		var fill = new Border { Margin = new Thickness(10) };
		dock.Children.Add(top);
		dock.Children.Add(fill);
		var window = Show(dock);
		try
		{
			var t = Bounds(top, dock);
			Equal(10, t.X);
			Equal(10, t.Y);
			Equal(dock.ActualWidth - 20, t.Width);
			var f = Bounds(fill, dock);
			Equal(10, f.X);
			Equal(10 + 30 + 10 + 10, f.Y);
			Equal(dock.ActualWidth - 20, f.Width);
			Equal(dock.ActualWidth - 10, f.X + f.Width);
			Equal(dock.ActualHeight - 10, f.Y + f.Height);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void WrapPanel_and_UniformGrid_children_are_inset_in_their_slot() => Run(() =>
	{
		var wrap = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
		var w1 = Box(width: 40, margin: new Thickness(8));
		wrap.Children.Add(w1);
		var grid = new System.Windows.Controls.Primitives.UniformGrid
		{
			Columns = 1, Rows = 1, HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
		};
		var u1 = Box(width: 40, margin: new Thickness(8));
		grid.Children.Add(u1);
		var stack = Stack();
		stack.Children.Add(wrap);
		stack.Children.Add(grid);
		var window = Show(stack);
		try
		{
			// The FlowBoxChild wrapper has its own theme padding, so measure against it and the child itself.
			Assert.True(w1.Widget.Parent!.ComputeBounds(w1.Widget.Parent, out _));
			Assert.True(w1.Widget.ComputeBounds(w1.Widget.Parent, out var w));
			Equal(8, w.X);
			Equal(8, w.Y);
			Equal(40 + 16, Natural(w1, Gtk.Orientation.Horizontal));
			Equal(30 + 16, Natural(w1, Gtk.Orientation.Vertical));
			Assert.True(Natural(wrap, Gtk.Orientation.Horizontal) >= 56);
			Assert.True(Natural(wrap, Gtk.Orientation.Vertical) >= 46);
			var u = Bounds(u1, grid);
			Equal(8, u.X);
			Equal(8, u.Y);
			Equal(40 + 16, Natural(grid, Gtk.Orientation.Horizontal));
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Canvas_child_is_placed_at_left_top_plus_margin_including_negative_margins() => Run(() =>
	{
		var canvas = new Canvas { Width = 200, Height = 200, HorizontalAlignment = HorizontalAlignment.Left };
		var a = Box(width: 20, margin: new Thickness(10, 5, 0, 0));
		Canvas.SetLeft(a, 30);
		Canvas.SetTop(a, 40);
		var b = Box(width: 20, margin: new Thickness(-10));
		Canvas.SetLeft(b, 30);
		Canvas.SetTop(b, 40);
		canvas.Children.Add(a);
		canvas.Children.Add(b);
		var window = Show(canvas);
		try
		{
			Equal(40, Bounds(a, canvas).X);
			Equal(45, Bounds(a, canvas).Y);
			Equal(20, Bounds(b, canvas).X);
			Equal(30, Bounds(b, canvas).Y);
			a.Margin = new Thickness(0);
			Assert.True(GtkPump.Until(() => TryBounds(a, canvas, out var nb) && Math.Abs(nb.X - 30) <= 1));
			Equal(30, Bounds(a, canvas).X);
			Equal(40, Bounds(a, canvas).Y);
			Assert.Equal(0, a.Widget.MarginStart);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Border_child_is_offset_by_the_margin() => Run(() =>
	{
		var inner = new Border { Margin = new Thickness(20) };
		var host = new Border { Child = inner };
		var window = Show(host);
		try
		{
			Equal(20, Bounds(inner, host).X);
			Equal(20, Bounds(inner, host).Y);
			Assert.InRange(inner.ActualWidth, host.ActualWidth - 44, host.ActualWidth - 40);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Margin_changed_after_show_relayouts() => Run(() =>
	{
		var panel = Stack();
		var a = Box(margin: new Thickness(5));
		panel.Children.Add(a);
		var window = Show(panel);
		try
		{
			Equal(5, Bounds(a, panel).X);
			a.Margin = new Thickness(30, 12, 0, 0);
			Assert.True(GtkPump.Until(() => TryBounds(a, panel, out var nb) && Math.Abs(nb.X - 30) <= 1));
			Equal(12, Bounds(a, panel).Y);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Grid_children_keep_zero_gtk_margins_and_follow_reparenting() => Run(() =>
	{
		var grid = new Grid { VerticalAlignment = VerticalAlignment.Top };
		var stack = Stack();
		var a = Box(margin: new Thickness(10));
		grid.Children.Add(a);
		var host = new StackPanel();
		host.Children.Add(grid);
		host.Children.Add(stack);
		var window = Show(host);
		try
		{
			Assert.Equal(0, a.Widget.MarginStart);
			grid.Children.Remove(a);
			stack.Children.Add(a);
			Assert.Equal(10, a.Widget.MarginStart);
			Assert.Equal(10, a.Widget.MarginBottom);
			stack.Children.Remove(a);
			grid.Children.Add(a);
			Assert.Equal(0, a.Widget.MarginStart);
			Assert.Equal(0, a.Widget.MarginBottom);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void TextBlock_label_carries_padding_plus_margin_and_caps_at_slot_minus_margin() => Run(() =>
	{
		var panel = Stack();
		var t = new TextBlock { Text = "Hello", Padding = new Thickness(5), Margin = new Thickness(10) };
		panel.Children.Add(t);
		var window = Show(panel);
		try
		{
			Equal(15, Bounds(t, panel).X);
			Assert.Equal(15, t.Widget.MarginStart);
		}
		finally { window.Close(); }

		var narrow = new StackPanel
		{
			Width = 100, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left,
		};
		var longText = new TextBlock
		{
			Text = "A considerably longer text that is far wider than one hundred pixels in any default font",
			Margin = new Thickness(0, 0, 30, 0),
		};
		narrow.Children.Add(longText);
		var window2 = Show(narrow);
		try { Equal(70, longText.ActualWidth); }
		finally { window2.Close(); }
	});

	[Fact]
	public void Negative_margin_in_a_box_panel_is_not_a_GTK_margin_and_places_the_child_outside_the_slot() => Run(() =>
	{
		var panel = Stack();
		var a = Box(margin: new Thickness(-10));
		panel.Children.Add(a);
		panel.Measure(new Size(300, 400));
		var before = a.DesiredSize;
		var window = Show(panel);
		try
		{
			Assert.Equal(0, a.Widget.MarginStart);
			Assert.Equal(0, a.Widget.MarginTop);
			Assert.Equal(0, a.Widget.MarginBottom);
			Equal(-10, Bounds(a, panel).X);
			Equal(-10, Bounds(a, panel).Y);
			Assert.Equal(before, a.DesiredSize);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void ContentControl_content_is_offset_by_its_margin() => Run(() =>
	{
		var inner = new Border { Margin = new Thickness(20) };
		var button = new Button { Content = inner, HorizontalAlignment = HorizontalAlignment.Left };
		var host = Stack();
		host.Children.Add(new Border { Height = 10 });
		host.Children.Add(button);
		var window = Show(host);
		try
		{
			Assert.True(inner.HasBackingWidget);
			Assert.Equal(20, inner.Widget.MarginStart);
			Assert.Equal(20, inner.Widget.MarginBottom);
			var r = Bounds(inner, button);
			Assert.True(r.X >= 19.5, "content is inset by the margin");
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Window_content_is_offset_by_its_margin() => Run(() =>
	{
		var inner = new Border { Margin = new Thickness(20) };
		var window = new WpfWindow { Width = 300, Height = 400, Content = inner };
		window.Show();
		try
		{
			GtkState.Require(() => inner.RenderSize.Width > 0, "layout", inner);
			GtkPump.For(150);
			Assert.Equal(20, inner.Widget.MarginStart);
			Assert.Equal(20, inner.Widget.MarginTop);
			Assert.True(GtkPump.Until(() => TryBounds(inner, inner, out _)));
			var host = inner.Widget.Parent;
			Assert.NotNull(host);
			Assert.True(inner.Widget.ComputeBounds(host, out var r));
			Equal(20, r.X);
			Equal(20, r.Y);
			Assert.True(host.ComputeBounds(host, out var hr));
			Equal(hr.Width - 40, inner.ActualWidth);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void TextBlock_with_inline_host_caps_at_slot_minus_margin_minus_padding() => Run(() =>
	{
		var narrow = new StackPanel
		{
			Width = 100, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left,
		};
		var t = new TextBlock
		{
			Padding = new Thickness(5), Margin = new Thickness(0, 0, 30, 0),
			TextWrapping = TextWrapping.NoWrap,
		};
		t.Inlines.Add(new System.Windows.Documents.Run(
			"A considerably longer text that is far wider than one hundred pixels in any default font"));
		t.Inlines.Add(new System.Windows.Documents.InlineUIContainer(new Border { Width = 5, Height = 5 }));
		narrow.Children.Add(t);
		var window = Show(narrow);
		try
		{
			Assert.True(Natural(t, Gtk.Orientation.Horizontal) <= 100);
		}
		finally { window.Close(); }
	});
}
