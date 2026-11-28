using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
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

	// Shows the element in a 100-px column beside a star sibling and returns once it is laid out.
	static WpfWindow ShowInColumn(FrameworkElement element)
	{
		var grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
		grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
		var sibling = new Border { Background = Brushes.Red };
		grid.Children.Add(element);
		grid.Children.Add(sibling);
		Grid.SetColumn(sibling, 1);
		var window = new WpfWindow { Width = 500, Height = 200, Content = grid };
		window.Show();
		GtkState.Require(() => sibling.ActualWidth > 0 && element.ActualWidth > 0, "layout", element);
		GtkPump.For(150);
		return window;
	}

	[Fact]
	public void Changing_the_Margin_after_show_re_caps_an_Image() => Run(() =>
	{
		var image = new Image
		{
			Source = BitmapSource.Create(400, 20, 96, 96, PixelFormats.Bgr24, null, new byte[400 * 20 * 3], 400 * 3),
			Stretch = Stretch.None,
			HorizontalAlignment = HorizontalAlignment.Left,
		};
		var window = ShowInColumn(image);
		try
		{
			Assert.InRange(image.ActualWidth, 99, 101);
			image.Margin = new Thickness(0, 0, 30, 0);
			Assert.True(GtkPump.Until(() => image.ActualWidth < 71), $"width {image.ActualWidth}");
			Assert.InRange(image.ActualWidth, 69, 71);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Changing_the_Margin_after_show_re_caps_a_Shape() => Run(() =>
	{
		var shape = new Path
		{
			Data = new RectangleGeometry(new Rect(0, 0, 400, 20)), Stretch = Stretch.None, Fill = Brushes.Blue,
			HorizontalAlignment = HorizontalAlignment.Left,
		};
		var window = ShowInColumn(shape);
		try
		{
			Assert.InRange(shape.ActualWidth, 99, 101);
			shape.Margin = new Thickness(0, 0, 30, 0);
			Assert.True(GtkPump.Until(() => shape.ActualWidth < 71), $"width {shape.ActualWidth}");
			Assert.InRange(shape.ActualWidth, 69, 71);
		}
		finally { window.Close(); }
	});
}
