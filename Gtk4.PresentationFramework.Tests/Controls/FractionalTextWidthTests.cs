using System;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>WPF measures text by its fractional advance width; GTK's ceil would add up to a pixel per label.</summary>
public class FractionalTextWidthTests : WpfGtkTestBase
{
	static readonly string[] Samples =
	{
		"City", "Zip", "Country", "Address", "Company", "Contract date", "Attach", "Remove", "Category",
		"Attachment", "Customers", "Hello world", "iiiiiiiiii", "WWWWWWWWWW", "forename", "surname", "gender",
		"email", "phone", "memo",
	};

	[Fact]
	public void TextBlock_natural_width_is_the_fractional_width_rounded_to_nearest() => Run(() =>
	{
		SegoeUi.Require();
		bool sawFractionBelowHalf = false;
		foreach (var text in Samples)
		{
			var block = new TextBlock { Text = text };
			var window = new Window { Content = block };
			window.Show();
			GtkPump.For(30);
			var label = (Gtk.Label)block.Widget;
			label.Layout.GetExtents(out _, out var logical);
			double fractional = logical.Width / 1024.0;
			label.Measure(Gtk.Orientation.Horizontal, -1, out _, out int natural, out _, out _);
			window.Close();

			Assert.Equal(Math.Round(fractional, MidpointRounding.AwayFromZero), natural);
			if (fractional - Math.Floor(fractional) is > 0.001 and < 0.5) sawFractionBelowHalf = true;
		}
		Assert.True(sawFractionBelowHalf, "the samples must include a width whose fraction is below .5");
	});

	[Fact]
	public void Wrapping_TextBlock_is_not_narrowed_below_its_ceiled_width() => Run(() =>
	{
		var block = new TextBlock { Text = "City", TextWrapping = TextWrapping.Wrap };
		var window = new Window { Content = block };
		window.Show();
		GtkPump.For(30);
		var label = (Gtk.Label)block.Widget;
		label.Layout.GetPixelSize(out int ceiled, out _);
		label.Measure(Gtk.Orientation.Horizontal, -1, out _, out int natural, out _, out _);
		window.Close();
		Assert.Equal(ceiled, natural);
	});
}
