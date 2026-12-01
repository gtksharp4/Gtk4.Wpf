using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;
using static Gtk4.PresentationFramework.Tests.WindowAdornerLayerTests;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>WPF lays a TextBlock's lines out from the top of its box, whatever its height.</summary>
public class TextBlockVerticalPlacementTests : WpfGtkTestBase
{
	[Theory]
	[InlineData(VerticalAlignment.Top)]
	[InlineData(VerticalAlignment.Stretch)]
	public void TextBlock_with_a_taller_height_draws_its_text_at_the_top(VerticalAlignment va) => Run(() =>
	{
		var tb = new TextBlock { Text = "Header", Height = 52, Width = 200, VerticalAlignment = va,
			TextAlignment = TextAlignment.Center, FontSize = 22 };
		var stack = new StackPanel();
		stack.Children.Add(tb);
		var win = new WpfWindow { Width = 400, Height = 300, Content = stack };
		try
		{
			ShowAndLayout(win, tb);
			var label = (Gtk.Label)tb.Widget;
			label.GetLayoutOffsets(out _, out int dy);
			Assert.Equal(0, dy);
		}
		finally { win.Close(); }
	});
}
