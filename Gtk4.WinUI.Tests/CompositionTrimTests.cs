using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.UI.Composition;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>TrimStart, TrimEnd and TrimOffset of a composition geometry trim the stroke of a shape.</summary>
public class CompositionTrimTests : GtkTestBase
{
	readonly Compositor _c = new Compositor();

	static (int A, int R) PixelAt(Visual root, int width, int height, int x, int y)
	{
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, width, height);
		using (var cr = new Cairo.Context(surface))
			CompositionRenderer.Paint(root, cr, width, height);
		surface.Flush();
		var data = new byte[4];
		Marshal.Copy(surface.DataPtr + y * surface.Stride + x * 4, data, 0, 4);
		return (data[3], data[2]);
	}

	/// <summary>A horizontal stroke 10 thick from x = 0 to x = 100 at y = 10, in a visual of 100 by 20.</summary>
	(ShapeVisual Visual, CompositionLineGeometry Line) Stroke()
	{
		var shapes = _c.CreateShapeVisual();
		shapes.Size = new Vector2(100, 20);
		var line = _c.CreateLineGeometry();
		line.Start = new Vector2(0, 10);
		line.End = new Vector2(100, 10);
		var shape = _c.CreateSpriteShape(line);
		shape.StrokeBrush = _c.CreateColorBrush(Color.FromArgb(255, 255, 0, 0));
		shape.StrokeThickness = 10;
		shapes.Shapes.Add(shape);
		return (shapes, line);
	}

	[Fact]
	public void Trim_start_and_end_keep_that_part_of_the_stroke()
	{
		Run(() =>
		{
			var (visual, line) = Stroke();
			Assert.True(PixelAt(visual, 100, 20, 10, 10).A > 250, "untrimmed");
			Assert.True(PixelAt(visual, 100, 20, 90, 10).A > 250, "untrimmed");
			line.TrimStart = 0.25f;
			line.TrimEnd = 0.75f;
			Assert.True(PixelAt(visual, 100, 20, 10, 10).A < 5, "before the start");
			Assert.True(PixelAt(visual, 100, 20, 50, 10).A > 250, "inside");
			Assert.True(PixelAt(visual, 100, 20, 90, 10).A < 5, "after the end");
		});
	}

	[Fact]
	public void Trim_offset_slides_the_window_and_wraps_past_the_end()
	{
		Run(() =>
		{
			var (visual, line) = Stroke();
			line.TrimStart = 0;
			line.TrimEnd = 0.3f;
			line.TrimOffset = 0.5f;
			Assert.True(PixelAt(visual, 100, 20, 10, 10).A < 5, "the head is clear");
			Assert.True(PixelAt(visual, 100, 20, 65, 10).A > 250, "the window starts at one half");
			Assert.True(PixelAt(visual, 100, 20, 90, 10).A < 5, "and is 0.3 long");
			line.TrimOffset = 0.85f;
			Assert.True(PixelAt(visual, 100, 20, 95, 10).A > 250, "the window reaches the end");
			Assert.True(PixelAt(visual, 100, 20, 10, 10).A > 250, "and wraps to the start");
			Assert.True(PixelAt(visual, 100, 20, 50, 10).A < 5, "the middle is clear");
		});
	}

	[Fact]
	public void An_empty_window_draws_no_stroke_and_the_fill_is_not_trimmed()
	{
		Run(() =>
		{
			var shapes = _c.CreateShapeVisual();
			shapes.Size = new Vector2(40, 40);
			var rectangle = _c.CreateRectangleGeometry();
			rectangle.Size = new Vector2(40, 40);
			var shape = _c.CreateSpriteShape(rectangle);
			shape.FillBrush = _c.CreateColorBrush(Color.FromArgb(255, 0, 0, 255));
			shape.StrokeBrush = _c.CreateColorBrush(Color.FromArgb(255, 255, 0, 0));
			shape.StrokeThickness = 6;
			shapes.Shapes.Add(shape);
			Assert.True(PixelAt(shapes, 40, 40, 20, 1).R > 128, "the stroke (red) on the top edge");
			rectangle.TrimStart = 0.5f;
			rectangle.TrimEnd = 0.5f;
			Assert.True(PixelAt(shapes, 40, 40, 20, 20).A > 250, "the fill stays");
			Assert.True(PixelAt(shapes, 40, 40, 20, 1).R < 128, "the stroke is gone (only the blue fill shows)");
		});
	}
}
