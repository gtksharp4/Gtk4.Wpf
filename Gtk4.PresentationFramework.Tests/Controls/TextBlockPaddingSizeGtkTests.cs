using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// Real GTK: a TextBlock's Padding lies inside its Width/Height, as in WPF. GTK carries the padding as label margins,
/// outside the size request, so a row of fixed-width padded cells must not drift by the padding per cell.
/// </summary>
public class TextBlockPaddingSizeGtkTests : WpfGtkTestBase
{
	static void Equal(double expected, double actual) => Assert.InRange(actual, expected - 1, expected + 1);

	static (WpfWindow Window, StackPanel Row, Border After) Row(TextBlock cell)
	{
		var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
		var after = new Border { Width = 10, Height = 10 };
		row.Children.Add(cell);
		row.Children.Add(after);
		var window = new WpfWindow { Width = 300, Height = 200, Content = row };
		window.Show();
		GtkState.Require(() => after.Widget.IsMapped && row.RenderSize.Width > 0, "layout", row);
		GtkPump.For(150);
		return (window, row, after);
	}

	static double X(UIElement element, UIElement relativeTo)
	{
		Assert.True(element.Widget.ComputeBounds(relativeTo.Widget, out var bounds));
		return bounds.X;
	}

	[Fact]
	public void Padding_is_inside_an_explicit_Width() => Run(() =>
	{
		var (window, row, after) = Row(new TextBlock { Text = "1", Width = 60, Padding = new Thickness(6, 0, 6, 0) });
		try { Equal(60, X(after, row)); }
		finally { window.Close(); }
	});

	[Fact]
	public void Margin_stays_outside_an_explicit_Width_with_Padding() => Run(() =>
	{
		var cell = new TextBlock { Text = "1", Width = 60, Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(4, 0, 4, 0) };
		var (window, row, after) = Row(cell);
		try { Equal(68, X(after, row)); }
		finally { window.Close(); }
	});

	[Fact]
	public void A_Padding_change_keeps_the_Width() => Run(() =>
	{
		var cell = new TextBlock { Text = "1", Width = 60 };
		var (window, row, after) = Row(cell);
		try
		{
			cell.Padding = new Thickness(10, 0, 10, 0);
			GtkPump.For(150);
			Equal(60, X(after, row));
		}
		finally { window.Close(); }
	});

	[Fact]
	public void A_TextBlock_child_of_a_Border_is_not_inset_by_the_frame_label_theme_rule() => Run(() =>
	{
		// The Border's widget is a Gtk.Frame, whose theme insets a title label; the child label must not get that.
		var text = new TextBlock { Text = "company" };
		var border = new Border { Child = text, BorderThickness = new Thickness(0, 0, 1, 1), BorderBrush = Brushes.Gray };
		var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
		row.Children.Add(border);
		var window = new WpfWindow { Width = 300, Height = 200, Content = row };
		window.Show();
		try
		{
			GtkState.Require(() => text.Widget.IsMapped && text.Widget.Width > 0, "layout", row);
			GtkPump.For(150);
			Assert.True(text.Widget.ComputeBounds(border.Widget, out var bounds));
			Equal(0, bounds.X);
			Equal(0, bounds.Y);
			Equal(text.Widget.Width + 1, border.Widget.Width);
		}
		finally { window.Close(); }
	});
}
