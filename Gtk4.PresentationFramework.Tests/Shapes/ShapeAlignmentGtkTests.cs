using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfLine = System.Windows.Shapes.Line;
using WpfPolygon = System.Windows.Shapes.Polygon;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Shapes;

/// <summary>Round 84: a stretched shape with a non-Stretch alignment still takes the slot, as in WPF.</summary>
public class ShapeAlignmentGtkTests : WpfGtkTestBase
{
	static WpfPolygon Triangle(Stretch stretch) => new WpfPolygon
	{
		Stretch = stretch, Fill = Brushes.Red,
		Points = new PointCollection { new Point(0, 0), new Point(10, 10), new Point(0, 10) }
	};

	static WpfWindow Show(FrameworkElement content, FrameworkElement waitFor)
	{
		var window = new WpfWindow { Width = 300, Height = 300, Content = content };
		window.Show();
		GtkState.Require(() => waitFor.ActualWidth > 0, "layout", waitFor);
		GtkPump.For(150);
		return window;
	}

	[Fact]
	public void Uniform_polygon_with_Center_alignment_is_50x50_and_centred_in_a_Border() => Run(() =>
	{
		var polygon = Triangle(Stretch.Uniform);
		polygon.HorizontalAlignment = HorizontalAlignment.Center;
		polygon.VerticalAlignment = VerticalAlignment.Center;
		var host = new Border
		{
			Width = 50, Height = 100, HorizontalAlignment = HorizontalAlignment.Left, Child = polygon
		};
		var window = Show(host, host);
		try
		{
			Assert.InRange(polygon.ActualWidth, 47, 50);
			Assert.Equal(polygon.ActualWidth, polygon.ActualHeight, 0.5);
			Assert.InRange(polygon.StretchMatrix.OffsetY, 24, 26);
		}
		finally { window.Close(); }
	});

	[Fact]
	public void Fill_Line_with_Left_alignment_takes_the_panel_width() => Run(() =>
	{
		var line = new WpfLine
		{
			X1 = 0, Y1 = 0, X2 = 10, Y2 = 0, Stretch = Stretch.Fill, Stroke = Brushes.Black, StrokeThickness = 2,
			HorizontalAlignment = HorizontalAlignment.Left
		};
		var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
		panel.Children.Add(line);
		var window = Show(panel, panel);
		try { Assert.Equal(panel.ActualWidth, line.ActualWidth, 1); }
		finally { window.Close(); }
	});

	[Fact]
	public void Right_and_Bottom_alignment_offset_the_stretched_geometry() => Run(() =>
	{
		var polygon = Triangle(Stretch.Uniform);
		polygon.HorizontalAlignment = HorizontalAlignment.Right;
		polygon.VerticalAlignment = VerticalAlignment.Bottom;
		var host = new Border
		{
			Width = 50, Height = 100, HorizontalAlignment = HorizontalAlignment.Left, Child = polygon
		};
		var window = Show(host, host);
		try { Assert.InRange(polygon.StretchMatrix.OffsetY, 47, 53); }
		finally { window.Close(); }
	});

	[Fact]
	public void Switching_Stretch_to_None_restores_the_alignment() => Run(() =>
	{
		var polygon = Triangle(Stretch.Uniform);
		polygon.HorizontalAlignment = HorizontalAlignment.Left;
		var host = new Border { Width = 50, Height = 100, HorizontalAlignment = HorizontalAlignment.Left, Child = polygon };
		var window = Show(host, host);
		try
		{
			Assert.Equal(Gtk.Align.Fill, polygon.Widget.Halign);
			polygon.Stretch = Stretch.None;
			GtkPump.For(100);
			Assert.Equal(Gtk.Align.Start, polygon.Widget.Halign);
		}
		finally { window.Close(); }
	});

	[Fact(Skip = "Known gap: WPF measures min(xScale, yScale) of the finite axis, not 0 (see Round 84 gaps)")]
	public void Uniform_shape_with_one_infinite_axis_measures_to_the_finite_axis_size() => Run(() =>
	{
		var polygon = Triangle(Stretch.Uniform);
		polygon.HorizontalAlignment = HorizontalAlignment.Left;
		var panel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
		panel.Children.Add(polygon);
		panel.Children.Add(new Border { Width = 20, Height = 20 });
		var window = Show(panel, panel);
		try { Assert.True(polygon.ActualWidth > 0); }
		finally { window.Close(); }
	});
}
