using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>A Margin change re-caps a TextBlock held to a fixed Grid column.</summary>
public class SlotCapMarginTests : WpfGtkTestBase
{
	const string Long = "A very long line of text that does not wrap and is wider than one hundred pixels by far";

	[Fact]
	public void Changing_the_Margin_after_show_re_caps_the_TextBlock() => Run(() =>
	{
		var text = new TextBlock { Text = Long };
		var grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
		grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		var sibling = new Border { Background = Brushes.Red };
		grid.Children.Add(text);
		grid.Children.Add(sibling);
		Grid.SetColumn(sibling, 1);
		var window = new WpfWindow { Width = 500, Height = 200, Content = grid };
		try
		{
			window.Show();
			GtkState.Require(() => sibling.ActualWidth > 0 && text.ActualWidth > 0, "layout", text);
			GtkPump.For(150);
			Assert.InRange(text.ActualWidth, 99, 101);

			text.Margin = new Thickness(0, 0, 30, 0);
			Assert.True(GtkPump.Until(() => text.ActualWidth < 71), $"width {text.ActualWidth}");
			Assert.InRange(text.ActualWidth, 69, 71);
		}
		finally { window.Close(); }
	});
}
