using System;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// WPF centres and right-aligns text at the unrounded (slot - width) * alignment and DirectWrite draws the glyphs
/// there; GTK places the layout at a whole pixel, so the label's snapshot is translated by the remainder.
/// </summary>
public class FractionalTextOriginTests : WpfGtkTestBase
{
	const string Text = "Go To Start";

	// Where the text is drawn: GTK's whole-pixel layout origin plus the snapshot translation.
	static (double Origin, double Width, int Slot) Place(double slot, HorizontalAlignment alignment)
	{
		var label = new Label { Content = Text, Width = slot, HorizontalContentAlignment = alignment, Padding = new Thickness(0) };
		var window = new Window { Content = new Grid { Children = { label } }, Width = 400, Height = 100 };
		window.Show();
		GtkPump.For(30);
		var gtk = (Gtk.Label)label.Widget.FirstChild!;
		gtk.GetLayoutOffsets(out int gtkOrigin, out _);
		var size = FractionalTextWidth.Size(gtk)!.Value;
		double origin = gtkOrigin + FractionalTextWidth.OriginShift(gtk);
		int width = gtk.Width;
		window.Close();
		return (origin, size.Width, width);
	}

	[Theory]
	[InlineData(101)]
	[InlineData(100)]
	public void Centred_text_is_at_the_fractional_half_of_the_slack(double slot) => Run(() =>
	{
		var (origin, width, allocated) = Place(slot, HorizontalAlignment.Center);
		Assert.Equal(slot, allocated);
		Assert.NotEqual(Math.Floor(width), width, 3); // the sample has a fractional width
		Assert.Equal((slot - width) / 2, origin, 3);
	});

	[Fact]
	public void Right_aligned_text_ends_at_the_slot_edge() => Run(() =>
	{
		var (origin, width, _) = Place(100, HorizontalAlignment.Right);
		Assert.Equal(100 - width, origin, 3);
	});

	[Fact]
	public void Left_aligned_text_stays_at_the_slot_start() => Run(() =>
	{
		var (origin, _, _) = Place(100, HorizontalAlignment.Left);
		Assert.Equal(0, origin, 3);
	});

	[Fact]
	public void Text_in_its_natural_slot_starts_at_the_slot_start() => Run(() =>
	{
		var label = new Label
		{
			Content = Text, HorizontalAlignment = HorizontalAlignment.Left,
			HorizontalContentAlignment = HorizontalAlignment.Center, Padding = new Thickness(0),
		};
		var window = new Window { Content = new StackPanel { Children = { label } }, Width = 400, Height = 100 };
		window.Show();
		GtkPump.For(30);
		var gtk = (Gtk.Label)label.Widget.FirstChild!;
		gtk.GetLayoutOffsets(out int gtkOrigin, out _);
		double origin = gtkOrigin + FractionalTextWidth.OriginShift(gtk);
		window.Close();
		Assert.Equal(0, origin, 3);
	});
}
