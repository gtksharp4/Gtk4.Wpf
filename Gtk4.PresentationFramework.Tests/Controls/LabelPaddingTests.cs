using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// WPF's Label theme style: Padding 5, HorizontalContentAlignment Left, VerticalContentAlignment Top. The text
/// sits at the top padding of a tall Label instead of being centred.
/// </summary>
public class LabelPaddingTests : WpfGtkTestBase
{
	static Gtk.Label TextOf(Label label) => (Gtk.Label)label.AccessibleTarget;

	public LabelPaddingTests() => System.Windows.Themes.Generic.Reset();

	[Fact]
	public void Default_Padding_is_5_and_the_text_is_inset_by_it() => Run(() =>
	{
		var label = new Label { Content = "Cid" };
		_ = label.Widget;
		Assert.Equal(new Thickness(5), label.Padding);
		var text = TextOf(label);
		Assert.Equal(5, text.MarginStart);
		Assert.Equal(5, text.MarginEnd);
		Assert.Equal(5, text.MarginTop);
		Assert.Equal(5, text.MarginBottom);
	});

	[Fact]
	public void An_implicit_style_without_Padding_keeps_5() => Run(() =>
	{
		var style = new Style(typeof(Label));
		style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Right));
		style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 100.0));
		var panel = new StackPanel();
		panel.Resources.Add(typeof(Label), style);
		var label = new Label { Content = "Cid" };
		panel.Children.Add(label);
		_ = label.Widget;
		Assert.Equal(new Thickness(5), label.Padding);
		Assert.Equal(5, TextOf(label).MarginStart);
	});

	[Fact]
	public void An_explicit_Padding_of_0_wins() => Run(() =>
	{
		var label = new Label { Content = "Cid", Padding = new Thickness(0) };
		_ = label.Widget;
		var text = TextOf(label);
		Assert.Equal(0, text.MarginStart);
		Assert.Equal(0, text.MarginTop);
		label.Padding = new Thickness(3, 4, 5, 6);
		Assert.Equal(3, text.MarginStart);
		Assert.Equal(4, text.MarginTop);
	});

	[Fact]
	public void A_tall_Label_puts_its_text_at_the_top_padding_not_centred() => Run(() =>
	{
		var label = new Label { Content = "Title", Height = 45 };
		var panel = new StackPanel();
		panel.Children.Add(label);
		var win = new WpfWindow { Width = 400, Height = 200, Content = panel };
		try
		{
			win.Show();
			Assert.True(GtkPump.Until(() => label.Widget.IsMapped && label.ActualHeight > 0), "never laid out");
			GtkPump.Until(() => false, 200);
			var text = TextOf(label);
			Assert.Equal(Gtk.Align.Start, text.Valign);
			Assert.True(text.ComputeBounds(label.Widget, out var b));
			Assert.Equal(5, b.Y, 1);
			Assert.Equal(5, b.X, 1);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Desired_height_is_the_text_plus_the_padding() => Run(() =>
	{
		var padded = new Label { Content = "Cid" };
		var flat = new Label { Content = "Cid", Padding = new Thickness(0) };
		static (int w, int h) Natural(Label l)
		{
			l.Widget.Measure(Gtk.Orientation.Horizontal, -1, out _, out int w, out _, out _);
			l.Widget.Measure(Gtk.Orientation.Vertical, -1, out _, out int h, out _, out _);
			return (w, h);
		}
		var (pw, ph) = Natural(padded);
		var (fw, fh) = Natural(flat);
		Assert.Equal(fh + 10, ph);
		Assert.Equal(fw + 10, pw);
	});
}
