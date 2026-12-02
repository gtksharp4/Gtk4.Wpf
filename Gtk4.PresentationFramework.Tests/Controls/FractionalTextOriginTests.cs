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
		SegoeUi.Require();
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

	[Theory]
	[InlineData(HorizontalAlignment.Center)]
	[InlineData(HorizontalAlignment.Right)]
	public void Text_in_an_aligned_presenter_is_at_the_fractional_origin_from_the_parent_slot(HorizontalAlignment alignment)
		=> Run(() =>
	{
		SegoeUi.Require();
		var presenter = new ContentPresenter { Content = Text, HorizontalAlignment = alignment };
		var border = new Border
		{
			Width = 75, BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Left,
			Child = presenter,
		};
		var window = new Window { Content = new Grid { Children = { border } }, Width = 400, Height = 100 };
		window.Show();
		GtkPump.For(30);
		var gtk = (Gtk.Label)presenter.Widget.FirstChild!;
		gtk.GetLayoutOffsets(out int gtkOrigin, out _);
		Assert.True(gtk.TranslateCoordinates(border.Widget, 0, 0, out double labelX, out _));
		double width = FractionalTextWidth.Size(gtk)!.Value.Width;
		double origin = labelX + gtkOrigin + FractionalTextWidth.OriginShift(gtk);
		window.Close();
		Assert.NotEqual(Math.Floor(width), width, 3);
		// The frame reports its content box (75 less the border), where the child is positioned.
		double expected = alignment == HorizontalAlignment.Center ? (73 - width) / 2 : 73 - width;
		Assert.Equal(expected, origin, 2);
	});
}
