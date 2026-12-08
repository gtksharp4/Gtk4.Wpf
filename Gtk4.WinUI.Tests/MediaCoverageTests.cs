using System;
using System.IO;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Media.Media3D;
using Microsoft.UI.Xaml.Shapes;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Xunit;
using Color = global::Windows.UI.Color;
using Point = global::Windows.Foundation.Point;
using Rect = global::Windows.Foundation.Rect;
using Size = global::Windows.Foundation.Size;
using IoPath = System.IO.Path;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Path figures and segments, geometry groups, image brushes, path icons, projections, render targets and SVG sources,
/// drawn on real GTK widgets and read back from the rendered pixels.
/// </summary>
public class MediaCoverageTests : GtkTestBase
{
	const string Ns = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
		+ "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";

	static readonly Color Red = Color.FromArgb(255, 255, 0, 0);
	static readonly Color Green = Color.FromArgb(255, 0, 255, 0);
	static readonly Color Blue = Color.FromArgb(255, 0, 0, 255);

	sealed class Scene : IDisposable
	{
		public Window Window = null!;
		public FrameworkElement Element = null!;

		public void Dispose() => Window.Close();

		public WidgetPixels Capture() => WidgetPixels.Capture(Window.Peer.Widget);

		public (int X, int Y) Origin()
		{
			Assert.True(Element.Peer.Widget.ComputeBounds(Window.Peer.Widget, out var bounds), "no bounds");
			return ((int)Math.Round(bounds.X), (int)Math.Round(bounds.Y));
		}

		/// <summary>Repeats the capture until <paramref name="ok"/> holds for it (the frame follows the change).</summary>
		public WidgetPixels Until(Func<Scene, WidgetPixels, bool> ok, string what)
		{
			WidgetPixels? last = null;
			Assert.True(Pump(() =>
			{
				last = Capture();
				return ok(this, last);
			}), what);
			return last!;
		}

		/// <summary>The colour at a point of the element.</summary>
		public (byte A, byte R, byte G, byte B) At(WidgetPixels pixels, int x, int y)
		{
			var (ox, oy) = Origin();
			int px = ox + x, py = oy + y;
			if (px < 0 || py < 0 || px >= pixels.Width || py >= pixels.Height)
				return (0, 0, 0, 0);
			return pixels.At(px, py);
		}
	}

	static Scene Show(FrameworkElement element, double width, double height)
	{
		element.Width = width;
		element.Height = height;
		element.HorizontalAlignment = HorizontalAlignment.Left;
		element.VerticalAlignment = VerticalAlignment.Top;
		var scene = new Scene { Element = element, Window = new Window { NoActivate = true, Content = element } };
		scene.Window.Activate();
		Assert.True(Pump(() => element.Peer.Widget.IsMapped && element.Peer.Widget.Width > 0), "not laid out");
		return scene;
	}

	static bool Is(Color expected, (byte A, byte R, byte G, byte B) c, int tolerance = 12) =>
		c.A > 200 && Math.Abs(expected.R - c.R) <= tolerance && Math.Abs(expected.G - c.G) <= tolerance
		&& Math.Abs(expected.B - c.B) <= tolerance;

	static void AssertIs(Color expected, (byte A, byte R, byte G, byte B) c, string what) =>
		Assert.True(Is(expected, c), $"{what}: expected ({expected.R},{expected.G},{expected.B}) but was "
			+ $"({c.R},{c.G},{c.B}) alpha {c.A}");

	static void AssertIsNot(Color unexpected, (byte A, byte R, byte G, byte B) c, string what) =>
		Assert.False(Is(unexpected, c), $"{what}: was ({c.R},{c.G},{c.B}) alpha {c.A}");

	static InMemoryRandomAccessStream PngOf(byte[] bgra, uint width, uint height)
	{
		var stream = new InMemoryRandomAccessStream();
		var encoder = BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream).GetAwaiter().GetResult();
		encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, width, height, 96, 96, bgra);
		encoder.FlushAsync().GetAwaiter().GetResult();
		return stream;
	}

	static InMemoryRandomAccessStream Png(Color color, uint width, uint height) => PngOf(
		Enumerable.Range(0, (int)(width * height)).SelectMany(_ => new[] { color.B, color.G, color.R, color.A }).ToArray(),
		width, height);

	static BitmapImage Image(Color color, uint width, uint height)
	{
		var image = new BitmapImage();
		image.SetSource(Png(color, width, height));
		return image;
	}

	static PathFigure Triangle(double size)
	{
		var figure = new PathFigure { StartPoint = new Point(0, 0), IsClosed = true };
		figure.Segments.Add(new LineSegment { Point = new Point(size, 0) });
		figure.Segments.Add(new LineSegment { Point = new Point(size / 2, size) });
		return figure;
	}

	static Path PathOf(Geometry geometry, Color fill) =>
		new Path { Data = geometry, Fill = new SolidColorBrush(fill) };

	static PathGeometry GeometryOf(params PathFigure[] figures)
	{
		var geometry = new PathGeometry();
		foreach (var figure in figures)
			geometry.Figures.Add(figure);
		return geometry;
	}

	// ---- path figures -------------------------------------------------------------------------------------------

	[Fact]
	public void A_path_of_line_segments_fills_the_triangle()
	{
		Run(() =>
		{
			using var scene = Show(PathOf(GeometryOf(Triangle(100)), Red), 100, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 50, 20)), "the triangle was not drawn");
			AssertIs(Red, scene.At(pixels, 50, 20), "inside");
			AssertIsNot(Red, scene.At(pixels, 5, 90), "below the left edge");
			AssertIsNot(Red, scene.At(pixels, 95, 90), "below the right edge");
		});
	}

	[Fact]
	public void An_arc_segment_draws_the_half_disc_on_the_side_its_sweep_direction_names()
	{
		Run(() =>
		{
			PathGeometry HalfDisc(SweepDirection direction)
			{
				var figure = new PathFigure { StartPoint = new Point(0, 50), IsClosed = true };
				figure.Segments.Add(new ArcSegment
				{
					Point = new Point(100, 50), Size = new Size(50, 50), SweepDirection = direction,
				});
				return GeometryOf(figure);
			}

			var path = PathOf(HalfDisc(SweepDirection.Clockwise), Red);
			using var scene = Show(path, 100, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 50, 20)), "the clockwise arc was not drawn");
			AssertIs(Red, scene.At(pixels, 50, 20), "clockwise, above the chord");
			AssertIsNot(Red, scene.At(pixels, 50, 80), "clockwise, below the chord");

			path.Data = HalfDisc(SweepDirection.Counterclockwise);
			pixels = scene.Until((s, p) => Is(Red, s.At(p, 50, 80)), "the counterclockwise arc was not drawn");
			AssertIs(Red, scene.At(pixels, 50, 80), "counterclockwise, below the chord");
			AssertIsNot(Red, scene.At(pixels, 50, 20), "counterclockwise, above the chord");
		});
	}

	[Fact]
	public void A_large_arc_flag_picks_the_longer_arc()
	{
		PathGeometry Arc(bool large)
		{
			var figure = new PathFigure { StartPoint = new Point(20, 50), IsClosed = true };
			figure.Segments.Add(new ArcSegment
			{
				Point = new Point(80, 50), Size = new Size(40, 40), IsLargeArc = large,
				SweepDirection = SweepDirection.Clockwise,
			});
			return GeometryOf(figure);
		}

		// The small arc bulges about 10 px above the chord; the large one more than 40.
		var small = Arc(false).Bounds;
		var large = Arc(true).Bounds;
		Assert.True(large.Height > small.Height + 20, $"small {small.Height}, large {large.Height}");
	}

	[Fact]
	public void Bezier_and_quadratic_segments_reach_their_end_points_and_polys_expand()
	{
		var bezier = new PathFigure { StartPoint = new Point(0, 0) };
		bezier.Segments.Add(new BezierSegment { Point1 = new Point(0, 40), Point2 = new Point(60, 40), Point3 = new Point(60, 0) });
		var bounds = GeometryOf(bezier).Bounds;
		Assert.Equal(0, bounds.X, 1);
		Assert.Equal(60, bounds.Width, 1);
		Assert.True(bounds.Height > 20 && bounds.Height <= 40, "the curve peaks between its end and its control points");

		var quadratic = new PathFigure { StartPoint = new Point(0, 0) };
		quadratic.Segments.Add(new QuadraticBezierSegment { Point1 = new Point(30, 60), Point2 = new Point(60, 0) });
		bounds = GeometryOf(quadratic).Bounds;
		Assert.Equal(60, bounds.Width, 1);
		Assert.Equal(30, bounds.Height, 1);

		var polyLine = new PathFigure { StartPoint = new Point(0, 0) };
		var line = new PolyLineSegment();
		line.Points.Add(new Point(10, 0));
		line.Points.Add(new Point(10, 20));
		line.Points.Add(new Point(40, 20));
		polyLine.Segments.Add(line);
		bounds = GeometryOf(polyLine).Bounds;
		Assert.Equal(40, bounds.Width, 1);
		Assert.Equal(20, bounds.Height, 1);

		var polyBezier = new PathFigure { StartPoint = new Point(0, 0) };
		var curves = new PolyBezierSegment();
		foreach (var p in new[] { new Point(0, 10), new Point(10, 10), new Point(10, 0), new Point(10, -10), new Point(20, -10), new Point(20, 0) })
			curves.Points.Add(p);
		polyBezier.Segments.Add(curves);
		bounds = GeometryOf(polyBezier).Bounds;
		Assert.Equal(20, bounds.Width, 1);
		Assert.True(bounds.Height > 5, "two curves, one above and one below the start");

		var polyQuadratic = new PathFigure { StartPoint = new Point(0, 0) };
		var quadratics = new PolyQuadraticBezierSegment();
		foreach (var p in new[] { new Point(10, 20), new Point(20, 0), new Point(30, -20), new Point(40, 0) })
			quadratics.Points.Add(p);
		polyQuadratic.Segments.Add(quadratics);
		bounds = GeometryOf(polyQuadratic).Bounds;
		Assert.Equal(40, bounds.Width, 1);
		Assert.Equal(20, bounds.Height, 1);
	}

	[Fact]
	public void Editing_a_segment_of_a_displayed_path_redraws_it()
	{
		Run(() =>
		{
			var figure = new PathFigure { StartPoint = new Point(0, 0), IsClosed = true };
			figure.Segments.Add(new LineSegment { Point = new Point(40, 0) });
			figure.Segments.Add(new LineSegment { Point = new Point(40, 40) });
			using var scene = Show(PathOf(GeometryOf(figure), Red), 100, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 30, 10)), "the triangle was not drawn");
			AssertIsNot(Red, scene.At(pixels, 10, 30), "below the diagonal");
			AssertIsNot(Red, scene.At(pixels, 80, 20), "right of the shape");

			((LineSegment)figure.Segments[0]).Point = new Point(100, 0);
			((LineSegment)figure.Segments[1]).Point = new Point(100, 40);
			pixels = scene.Until((s, p) => Is(Red, s.At(p, 80, 20)), "the edit did not reach the screen");
			AssertIs(Red, scene.At(pixels, 80, 20), "after widening");

			figure.Segments.Add(new LineSegment { Point = new Point(0, 40) });
			scene.Until((s, p) => Is(Red, s.At(p, 10, 30)), "a new segment did not reach the screen");
		});
	}

	[Fact]
	public void The_mini_language_fills_Figures_and_FillRule()
	{
		var path = (Path)XamlReader.Load("<Path " + Ns + " Data=\"F1 M 0,0 L 30,0 30,20 Z M 5,5 L 9,5 9,9 Z\"/>");
		var geometry = Assert.IsType<PathGeometry>(path.Data);
		Assert.Equal(2, geometry.Figures.Count);
		Assert.Equal(FillRule.Nonzero, geometry.FillRule);
		Assert.Equal(new Point(0, 0), geometry.Figures[0].StartPoint);
		Assert.True(geometry.Figures[0].IsClosed);
		Assert.Equal(2, geometry.Figures[0].Segments.Count);
		Assert.Equal(new Point(30, 0), ((LineSegment)geometry.Figures[0].Segments[0]).Point);
	}

	[Fact]
	public void Path_figures_written_as_property_elements_in_XAML_draw()
	{
		Run(() =>
		{
			var path = (Path)XamlReader.Load("<Path " + Ns + " Fill=\"#FF0000\"><Path.Data><PathGeometry FillRule=\"Nonzero\">"
				+ "<PathGeometry.Figures><PathFigure StartPoint=\"0,50\" IsClosed=\"True\"><PathFigure.Segments>"
				+ "<ArcSegment Point=\"100,50\" Size=\"50,50\" SweepDirection=\"Clockwise\"/>"
				+ "</PathFigure.Segments></PathFigure></PathGeometry.Figures></PathGeometry></Path.Data></Path>");
			var geometry = Assert.IsType<PathGeometry>(path.Data);
			Assert.Equal(FillRule.Nonzero, geometry.FillRule);
			var arc = Assert.IsType<ArcSegment>(Assert.Single(Assert.Single(geometry.Figures).Segments));
			Assert.Equal(SweepDirection.Clockwise, arc.SweepDirection);
			Assert.Equal(new Size(50, 50), arc.Size);
			using var scene = Show(path, 100, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 50, 20)), "the arc was not drawn");
			AssertIsNot(Red, scene.At(pixels, 50, 80), "below the chord");
		});
	}

	[Fact]
	public void A_figure_can_be_written_with_its_segments_as_the_content()
	{
		var path = (Path)XamlReader.Load("<Path " + Ns + "><Path.Data><PathGeometry>"
			+ "<PathFigure StartPoint=\"1,2\"><LineSegment Point=\"5,6\"/><PolyLineSegment Points=\"1,1 2,2\"/></PathFigure>"
			+ "</PathGeometry></Path.Data></Path>");
		var figure = Assert.Single(((PathGeometry)path.Data).Figures);
		Assert.Equal(2, figure.Segments.Count);
		Assert.Equal(2, ((PolyLineSegment)figure.Segments[1]).Points.Count);
	}

	[Fact]
	public void A_geometry_group_combines_children_and_follows_the_fill_rule()
	{
		Run(() =>
		{
			GeometryGroup Group(FillRule rule)
			{
				var group = new GeometryGroup { FillRule = rule };
				group.Children.Add(new RectangleGeometry { Rect = new Rect(0, 0, 60, 60) });
				group.Children.Add(new RectangleGeometry { Rect = new Rect(30, 30, 60, 60) });
				return group;
			}

			var path = PathOf(Group(FillRule.EvenOdd), Red);
			using var scene = Show(path, 100, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 10, 10)), "the group was not drawn");
			AssertIs(Red, scene.At(pixels, 80, 80), "second child");
			AssertIsNot(Red, scene.At(pixels, 45, 45), "overlap is a hole with even-odd");
			AssertIsNot(Red, scene.At(pixels, 80, 10), "outside both");

			path.Data = Group(FillRule.Nonzero);
			scene.Until((s, p) => Is(Red, s.At(p, 45, 45)), "nonzero did not fill the overlap");
			Assert.Equal(2, ((GeometryGroup)path.Data).Children.Count);
		});
	}

	[Fact]
	public void A_geometry_transform_moves_the_shape()
	{
		Run(() =>
		{
			var ellipse = new EllipseGeometry { Center = new Point(20, 20), RadiusX = 15, RadiusY = 15 };
			var path = PathOf(ellipse, Red);
			using var scene = Show(path, 100, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 20, 20)), "the ellipse was not drawn");
			AssertIsNot(Red, scene.At(pixels, 70, 70), "away from the ellipse");
			var transform = new TranslateTransform { X = 50, Y = 50 };
			ellipse.Transform = transform;
			pixels = scene.Until((s, p) => Is(Red, s.At(p, 70, 70)), "the transform did not move the ellipse");
			AssertIsNot(Red, scene.At(pixels, 20, 20), "the old place");
			transform.X = 0;
			transform.Y = 0;
			scene.Until((s, p) => Is(Red, s.At(p, 20, 20)), "editing the transform did not move it back");
		});
	}

	[Fact]
	public void Geometry_exposes_Empty_the_flattening_tolerance_and_transformed_bounds()
	{
		Assert.NotNull(Geometry.Empty);
		Assert.Equal(0.25, Geometry.StandardFlatteningTolerance);
		var rect = new RectangleGeometry { Rect = new Rect(0, 0, 10, 20) };
		Assert.Equal(10, rect.Bounds.Width, 3);
		rect.Transform = new ScaleTransform { ScaleX = 3, ScaleY = 1 };
		Assert.Equal(30, rect.Bounds.Width, 3);
	}

	[Fact]
	public void The_path_collections_are_lists_that_reject_null()
	{
		var figures = new PathFigureCollection { new PathFigure() };
		Assert.Single(figures);
		Assert.Throws<ArgumentNullException>(() => figures.Add(null!));
		var segments = new PathSegmentCollection { new LineSegment(), new ArcSegment() };
		Assert.Equal(1, segments.IndexOf(segments[1]));
		segments.RemoveAt(0);
		Assert.Single(segments);
		var geometries = new GeometryCollection { new EllipseGeometry() };
		Assert.Contains(geometries[0], geometries);
		var brushes = new BrushCollection { new SolidColorBrush(Red), new SolidColorBrush(Blue) };
		Assert.Equal(2, brushes.Count);
		brushes.Clear();
		Assert.Empty(brushes);
	}

	// ---- image brushes ------------------------------------------------------------------------------------------

	static Border Filled(ImageBrush brush) => new Border { Background = brush };

	[Fact]
	public void An_ImageBrush_on_a_Border_places_the_image_by_Stretch()
	{
		Run(() =>
		{
			// A 40x20 red image on a 100x100 border.
			var brush = new ImageBrush { ImageSource = Image(Red, 40, 20), Stretch = Stretch.Fill };
			using var scene = Show(Filled(brush), 100, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 50, 50)), "the image was not drawn");
			AssertIs(Red, scene.At(pixels, 5, 5), "fill, top left");
			AssertIs(Red, scene.At(pixels, 95, 95), "fill, bottom right");

			brush.Stretch = Stretch.Uniform;
			pixels = scene.Until((s, p) => Is(Red, s.At(p, 50, 50)) && !Is(Red, s.At(p, 50, 10)), "uniform did not leave the top band empty");
			AssertIs(Red, scene.At(pixels, 50, 50), "uniform, centre");
			AssertIsNot(Red, scene.At(pixels, 50, 90), "uniform, bottom band");

			brush.Stretch = Stretch.UniformToFill;
			pixels = scene.Until((s, p) => Is(Red, s.At(p, 50, 10)), "uniform-to-fill did not cover the border");
			AssertIs(Red, scene.At(pixels, 50, 95), "uniform-to-fill, bottom");

			brush.Stretch = Stretch.None;
			pixels = scene.Until((s, p) => Is(Red, s.At(p, 50, 50)) && !Is(Red, s.At(p, 5, 5)), "none did not leave the corner empty");
			AssertIs(Red, scene.At(pixels, 50, 50), "none, centre (a 40x20 image)");
			AssertIsNot(Red, scene.At(pixels, 20, 50), "none, left of the image");
		});
	}

	[Fact]
	public void The_alignment_of_an_ImageBrush_moves_an_image_that_does_not_fill_the_area()
	{
		Run(() =>
		{
			var brush = new ImageBrush
			{
				ImageSource = Image(Green, 20, 20), Stretch = Stretch.None,
				AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top,
			};
			using var scene = Show(Filled(brush), 100, 100);
			// Until the frame is settled: a frame drawn before the image size is known can paint the whole area.
			var pixels = scene.Until((s, p) => Is(Green, s.At(p, 10, 10)) && !Is(Green, s.At(p, 60, 60))
				&& !Is(Green, s.At(p, 90, 90)), "the image was not drawn top left only");
			AssertIsNot(Green, scene.At(pixels, 60, 60), "top left: centre");
			AssertIsNot(Green, scene.At(pixels, 90, 90), "top left: far corner");

			brush.AlignmentX = AlignmentX.Right;
			brush.AlignmentY = AlignmentY.Bottom;
			pixels = scene.Until((s, p) => Is(Green, s.At(p, 90, 90)) && !Is(Green, s.At(p, 10, 10)),
				"the image did not move to the bottom right only");
			AssertIsNot(Green, scene.At(pixels, 10, 10), "bottom right: near corner");

			brush.AlignmentX = AlignmentX.Right;
			brush.AlignmentY = AlignmentY.Top;
			pixels = scene.Until((s, p) => Is(Green, s.At(p, 90, 10)) && !Is(Green, s.At(p, 10, 90)),
				"the image did not move to the top right only");
			AssertIsNot(Green, scene.At(pixels, 10, 90), "top right: opposite corner");
		});
	}

	[Fact]
	public void The_alignment_of_a_UniformToFill_brush_names_the_visible_part()
	{
		Run(() =>
		{
			// 40x20 image, red left half and blue right half, scaled to 200x100 inside a 100x100 border: 100 px show.
			var bgra = new byte[40 * 20 * 4];
			for (int y = 0; y < 20; y++)
				for (int x = 0; x < 40; x++)
				{
					var c = x < 20 ? Red : Blue;
					int i = (y * 40 + x) * 4;
					bgra[i] = c.B; bgra[i + 1] = c.G; bgra[i + 2] = c.R; bgra[i + 3] = 255;
				}
			var image = new BitmapImage();
			image.SetSource(PngOf(bgra, 40, 20));
			var brush = new ImageBrush
			{
				ImageSource = image, Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Left,
			};
			using var scene = Show(Filled(brush), 100, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 50, 50)), "left alignment did not show the red half");
			AssertIs(Red, scene.At(pixels, 90, 50), "left alignment keeps the left 100 px (red)");

			brush.AlignmentX = AlignmentX.Right;
			pixels = scene.Until((s, p) => Is(Blue, s.At(p, 50, 50)), "right alignment did not show the blue half");
			AssertIs(Blue, scene.At(pixels, 10, 50), "right alignment keeps the right 100 px (blue)");
		});
	}

	[Fact]
	public void An_ImageBrush_fills_a_shape_and_follows_a_replaced_source()
	{
		Run(() =>
		{
			var brush = new ImageBrush { ImageSource = Image(Green, 10, 10) };
			var rectangle = new Rectangle { Fill = brush };
			using var scene = Show(rectangle, 60, 40);
			var pixels = scene.Until((s, p) => Is(Green, s.At(p, 30, 20)), "the rectangle was not filled with the image");
			AssertIs(Green, scene.At(pixels, 3, 3), "corner");

			brush.ImageSource = Image(Blue, 10, 10);
			scene.Until((s, p) => Is(Blue, s.At(p, 30, 20)), "the new source did not reach the shape");

			var ellipse = new Ellipse { Fill = new ImageBrush { ImageSource = Image(Red, 10, 10) } };
			using var round = Show(ellipse, 60, 60);
			pixels = round.Until((s, p) => Is(Red, s.At(p, 30, 30)), "the ellipse was not filled with the image");
			AssertIsNot(Red, round.At(pixels, 2, 2), "outside the ellipse");
		});
	}

	static string PngFile()
	{
		string file = IoPath.Combine(IoPath.GetTempPath(), "cov5-" + Guid.NewGuid() + ".png");
		var stream = Png(Red, 4, 4);
		var bytes = new byte[stream.Size];
		stream.Seek(0);
		stream.AsStream().ReadExactly(bytes, 0, bytes.Length);
		File.WriteAllBytes(file, bytes);
		return file;
	}

	[Fact]
	public void An_ImageBrush_reports_ImageOpened_and_ImageFailed_of_its_source()
	{
		Run(() =>
		{
			string file = PngFile();
			try
			{
				var brush = new ImageBrush();
				int opened = 0, failed = 0;
				brush.ImageOpened += (s, e) => opened++;
				brush.ImageFailed += (s, e) => failed++;
				brush.ImageSource = new BitmapImage(new Uri(file));
				Assert.True(Pump(() => opened == 1), "ImageOpened did not arrive");
				Assert.Equal(0, failed);
				brush.ImageSource = new BitmapImage(new Uri(IoPath.Combine(IoPath.GetTempPath(), "no-such-" + Guid.NewGuid() + ".png")));
				Assert.True(Pump(() => failed == 1), "ImageFailed did not arrive");
			}
			finally
			{
				File.Delete(file);
			}
		});
	}

	[Fact]
	public void An_ImageBrush_can_be_written_in_XAML_with_stretch_and_alignment()
	{
		var border = (Border)XamlReader.Load("<Border " + Ns + "><Border.Background>"
			+ "<ImageBrush Stretch=\"UniformToFill\" AlignmentX=\"Right\" AlignmentY=\"Bottom\"/></Border.Background></Border>");
		var brush = Assert.IsType<ImageBrush>(border.Background);
		Assert.Equal(Stretch.UniformToFill, brush.Stretch);
		Assert.Equal(AlignmentX.Right, brush.AlignmentX);
		Assert.Equal(AlignmentY.Bottom, brush.AlignmentY);
		Assert.Equal(Stretch.Fill, new ImageBrush().Stretch);
		Assert.Equal(AlignmentX.Center, new ImageBrush().AlignmentX);
	}

	// ---- PathIcon -----------------------------------------------------------------------------------------------

	[Fact]
	public void A_PathIcon_draws_its_geometry_in_the_Foreground()
	{
		Run(() =>
		{
			var square = new RectangleGeometry { Rect = new Rect(0, 0, 10, 10) };
			var icon = new PathIcon { Data = square, Foreground = new SolidColorBrush(Red) };
			using var scene = Show(icon, 40, 40);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 20, 20)), "the icon was not drawn");
			AssertIs(Red, scene.At(pixels, 3, 3), "stretched to the icon size");

			icon.Foreground = new SolidColorBrush(Blue);
			scene.Until((s, p) => Is(Blue, s.At(p, 20, 20)), "the Foreground did not reach the icon");
		});
	}

	[Fact]
	public void A_PathIconSource_makes_a_PathIcon_where_an_IconSource_is_accepted()
	{
		Run(() =>
		{
			var data = new EllipseGeometry { RadiusX = 5, RadiusY = 5 };
			var item = new TabViewItem { IconSource = new PathIconSource { Data = data } };
			var icon = Assert.IsType<PathIcon>(item.TabViewTemplateSettings.IconElement);
			Assert.Same(data, icon.Data);
			var bar = new InfoBar { IconSource = new PathIconSource { Data = data } };
			Assert.IsType<PathIcon>(bar.TemplateSettings.IconElement);
		});
	}

	[Fact]
	public void A_PathIcon_can_be_written_with_the_path_mini_language()
	{
		Run(() =>
		{
			var icon = (PathIcon)XamlReader.Load("<PathIcon " + Ns + " Data=\"M 0,0 L 10,0 10,10 0,10 Z\" Foreground=\"Red\"/>");
			var geometry = Assert.IsType<PathGeometry>(icon.Data);
			Assert.Single(geometry.Figures);
		});
	}

	// ---- projections --------------------------------------------------------------------------------------------

	/// <summary>The first and last column of the row that are <paramref name="color"/>, relative to the element.</summary>
	static (int Left, int Right) Extent(Scene scene, WidgetPixels pixels, Color color, int row)
	{
		int left = -1, right = -1;
		for (int x = -40; x < 300; x++)
		{
			if (!Is(color, scene.At(pixels, x, row)))
				continue;
			if (left < 0) left = x;
			right = x;
		}
		return (left, right);
	}

	[Fact]
	public void A_PlaneProjection_with_RotationY_narrows_the_element()
	{
		Run(() =>
		{
			var element = new Border { Background = new SolidColorBrush(Red) };
			using var scene = Show(element, 200, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 100, 50)), "the border was not drawn");
			var (left0, right0) = Extent(scene, pixels, Red, 50);
			int flat = right0 - left0 + 1;
			Assert.InRange(flat, 198, 202);

			element.Projection = new PlaneProjection { RotationY = 60 };
			pixels = scene.Until((s, p) =>
			{
				var (l, r) = Extent(s, p, Red, 50);
				return l >= 0 && r - l + 1 < flat * 0.8;
			}, "the projection did not narrow the element");
			var (left, right) = Extent(scene, pixels, Red, 50);
			Assert.InRange(right - left + 1, flat * 0.25, flat * 0.8);

			element.Projection = null!;
			scene.Until((s, p) =>
			{
				var (l, r) = Extent(s, p, Red, 50);
				return r - l + 1 >= 198;
			}, "removing the projection did not restore the width");
		});
	}

	[Fact]
	public void A_Matrix3DProjection_scales_the_element_from_its_top_left_corner()
	{
		Run(() =>
		{
			var element = new Border { Background = new SolidColorBrush(Red) };
			using var scene = Show(element, 200, 100);
			scene.Until((s, p) => Is(Red, s.At(p, 100, 50)), "the border was not drawn");
			element.Projection = new Matrix3DProjection
			{
				ProjectionMatrix = new Matrix3D(0.5, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1),
			};
			var pixels = scene.Until((s, p) =>
			{
				var (l, r) = Extent(s, p, Red, 50);
				return l >= 0 && r - l + 1 < 120;
			}, "the matrix did not narrow the element");
			var (left, right) = Extent(scene, pixels, Red, 50);
			Assert.InRange(right - left + 1, 90, 110);
			Assert.InRange(left, -3, 3);
		});
	}

	[Fact]
	public void A_projection_follows_later_edits_and_composes_with_RenderTransform()
	{
		Run(() =>
		{
			var projection = new PlaneProjection();
			var element = new Border { Background = new SolidColorBrush(Red), Projection = projection };
			using var scene = Show(element, 200, 100);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 100, 50)), "the border was not drawn");
			var (l0, r0) = Extent(scene, pixels, Red, 50);
			Assert.InRange(r0 - l0 + 1, 198, 202);

			projection.RotationY = 70;
			scene.Until((s, p) =>
			{
				var (l, r) = Extent(s, p, Red, 50);
				return l >= 0 && r - l + 1 < 150;
			}, "editing the projection did not redraw the element");

			// Keep the projection and add a render transform: the narrowed element keeps its width and moves.
			projection.RotationY = 60;
			var (_, oy) = scene.Origin();
			var before = scene.Until((s, p) =>
			{
				var (l, r) = WindowExtent(p, Red, oy + 50);
				return l >= 0 && r - l + 1 is > 90 and < 110;
			}, "the projection did not settle at the narrowed width");
			var (leftBefore, rightBefore) = WindowExtent(before, Red, oy + 50);
			element.RenderTransform = new TranslateTransform { X = 30 };
			var after = scene.Until((s, p) => WindowExtent(p, Red, oy + 50).Left >= leftBefore + 8,
				"the render transform did not move the projected element");
			var (leftAfter, rightAfter) = WindowExtent(after, Red, oy + 50);
			Assert.InRange(rightAfter - leftAfter, rightBefore - leftBefore - 6, rightBefore - leftBefore + 6);
			// The projection applies after the render transform, so its X scale (cos 60 = 0.5) shrinks the 30 px move.
			Assert.InRange(leftAfter - leftBefore, 9, 21);
		});
	}

	/// <summary>The first and last column of the row that are <paramref name="color"/>, in window coordinates.</summary>
	static (int Left, int Right) WindowExtent(WidgetPixels pixels, Color color, int row)
	{
		int left = -1, right = -1;
		for (int x = 0; x < pixels.Width; x++)
		{
			if (!Is(color, pixels.At(x, row)))
				continue;
			if (left < 0) left = x;
			right = x;
		}
		return (left, right);
	}

	[Fact]
	public void A_PlaneProjection_with_two_rotations_keeps_its_colour_and_is_narrowed()
	{
		Run(() =>
		{
			var element = new Border { Background = new SolidColorBrush(Red) };
			using var scene = Show(element, 200, 100);
			scene.Until((s, p) => Is(Red, s.At(p, 100, 50)), "the border was not drawn");
			element.Projection = new PlaneProjection { RotationX = 30, RotationY = 30 };
			var (_, oy) = scene.Origin();
			var pixels = scene.Until((s, p) =>
			{
				var (l, r) = WindowExtent(p, Red, oy + 50);
				return l >= 0 && r - l + 1 < 190;
			}, "the two rotations did not narrow the element, or it is not red");
			var (left, right) = WindowExtent(pixels, Red, oy + 50);
			Assert.InRange(right - left + 1, 120, 190);
			// A placeholder fill (the colour GTK draws for a matrix it cannot render) would leave no red here.
			Assert.True(Is(Red, pixels.At((left + right) / 2, oy + 50)), "the element lost its colour");
		});
	}

	[Fact]
	public void The_ProjectionMatrix_property_follows_the_plane_edits()
	{
		var plane = new PlaneProjection();
		Assert.Equal(plane.ProjectionMatrix, (Matrix3D)plane.GetValue(PlaneProjection.ProjectionMatrixProperty));
		plane.RotationY = 60;
		var matrix = (Matrix3D)plane.GetValue(PlaneProjection.ProjectionMatrixProperty);
		Assert.Equal(0.5, matrix.M11, 6);
		Assert.Equal(plane.ProjectionMatrix, matrix);
	}
	[Fact]
	public void PlaneProjection_has_the_documented_defaults_and_computes_its_matrix()
	{
		var plane = new PlaneProjection();
		Assert.Equal(0.5, plane.CenterOfRotationX);
		Assert.Equal(0.5, plane.CenterOfRotationY);
		Assert.Equal(0, plane.CenterOfRotationZ);
		Assert.Equal(0, plane.RotationY);
		Assert.Equal(1, plane.ProjectionMatrix.M11, 6);
		plane.GlobalOffsetX = 12;
		Assert.Equal(12, plane.ProjectionMatrix.OffsetX, 6);
		plane = new PlaneProjection { RotationY = 60 };
		Assert.Equal(0.5, plane.ProjectionMatrix.M11, 6);
		Assert.NotEqual(0, plane.ProjectionMatrix.M14);
		Assert.Null(new Border().Projection);
		Assert.Null(new Border().CacheMode);
	}

	[Fact]
	public void CacheMode_is_a_stored_hint_that_does_not_change_the_drawing()
	{
		Run(() =>
		{
			var element = new Border { Background = new SolidColorBrush(Red), CacheMode = new BitmapCache() };
			using var scene = Show(element, 100, 100);
			scene.Until((s, p) => Is(Red, s.At(p, 50, 50)), "the cached border was not drawn");
			Assert.IsType<BitmapCache>(element.CacheMode);
		});
	}

	[Fact]
	public void Projections_can_be_written_in_XAML()
	{
		var border = (Border)XamlReader.Load("<Border " + Ns + "><Border.Projection><PlaneProjection RotationY=\"30\" "
			+ "CenterOfRotationX=\"0\" GlobalOffsetZ=\"5\"/></Border.Projection><Border.CacheMode><BitmapCache/></Border.CacheMode></Border>");
		var plane = Assert.IsType<PlaneProjection>(border.Projection);
		Assert.Equal(30, plane.RotationY);
		Assert.Equal(0, plane.CenterOfRotationX);
		Assert.Equal(5, plane.GlobalOffsetZ);
		Assert.IsType<BitmapCache>(border.CacheMode);
	}

	// ---- RenderTargetBitmap -------------------------------------------------------------------------------------

	[Fact]
	public void RenderTargetBitmap_captures_an_element_and_can_be_drawn_again()
	{
		Run(() =>
		{
			var element = new Border { Background = new SolidColorBrush(Red) };
			using var scene = Show(element, 80, 40);
			scene.Until((s, p) => Is(Red, s.At(p, 40, 20)), "the border was not drawn");

			var target = new RenderTargetBitmap();
			Assert.Equal(0, target.PixelWidth);
			var action = target.RenderAsync(element);
			Assert.Equal(global::Windows.Foundation.AsyncStatus.Completed, action.Status);
			Assert.Equal(80, target.PixelWidth);
			Assert.Equal(40, target.PixelHeight);
			var buffer = target.GetPixelsAsync().GetAwaiter().GetResult();
			Assert.Equal(80u * 40 * 4, buffer.Length);
			var bytes = buffer.ToArray();
			int centre = (20 * 80 + 40) * 4;
			Assert.True(bytes[centre + 2] > 240 && bytes[centre + 1] < 10 && bytes[centre] < 10 && bytes[centre + 3] == 255,
				$"BGRA at the centre: {bytes[centre]},{bytes[centre + 1]},{bytes[centre + 2]},{bytes[centre + 3]}");

			target.RenderAsync(element, 40, 20).GetAwaiter().GetResult();
			Assert.Equal(40, target.PixelWidth);
			Assert.Equal(20, target.PixelHeight);
			Assert.Equal(40u * 20 * 4, target.GetPixelsAsync().GetAwaiter().GetResult().Length);

			// The bitmap is an image source: another element shows what was rendered.
			var copy = new Microsoft.UI.Xaml.Controls.Image { Source = target, Stretch = Stretch.Fill };
			using var other = Show(copy, 80, 40);
			var pixels = other.Until((s, p) => Is(Red, s.At(p, 40, 20)), "the render target was not drawn as an image");
			AssertIs(Red, other.At(pixels, 5, 5), "corner of the copy");
		});
	}

	[Fact]
	public void RenderAsync_with_one_zero_dimension_keeps_the_aspect_ratio()
	{
		Run(() =>
		{
			var element = new Border { Background = new SolidColorBrush(Red) };
			using var scene = Show(element, 80, 40);
			scene.Until((s, p) => Is(Red, s.At(p, 40, 20)), "the border was not drawn");
			var target = new RenderTargetBitmap();
			target.RenderAsync(element, 40, 0).GetAwaiter().GetResult();
			Assert.Equal(40, target.PixelWidth);
			Assert.Equal(20, target.PixelHeight);
			target.RenderAsync(element, 0, 10).GetAwaiter().GetResult();
			Assert.Equal(20, target.PixelWidth);
			Assert.Equal(10, target.PixelHeight);
		});
	}

	[Fact]
	public void BitmapImage_DownloadProgress_reaches_a_handler_added_after_the_source_was_set()
	{
		Run(() =>
		{
			var image = new BitmapImage();
			image.SetSource(Png(Red, 4, 4));
			var progress = new System.Collections.Generic.List<int>();
			image.DownloadProgress += (s, e) => progress.Add(e.Progress);
			Assert.True(Pump(() => progress.Count > 0), "DownloadProgress was not raised");
			Assert.Equal(new[] { 100 }, progress);
		});
	}

	[Fact]
	public void A_long_lived_geometry_and_projection_do_not_keep_their_owners_alive()
	{
		Run(() =>
		{
			var geometry = GeometryOf(Triangle(10));
			var projection = new PlaneProjection();
			var weak = Build(geometry, projection);
			for (int i = 0; i < 5 && weak[0].IsAlive | weak[1].IsAlive; i++)
			{
				GC.Collect();
				GC.WaitForPendingFinalizers();
			}
			Assert.False(weak[0].IsAlive, "the Path stayed alive");
			Assert.False(weak[1].IsAlive, "the projected element stayed alive");
			GC.KeepAlive(geometry);
			GC.KeepAlive(projection);
		});

		[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
		static WeakReference[] Build(Geometry geometry, Projection projection) => new[]
		{
			new WeakReference(new Path { Data = geometry }),
			new WeakReference(new Border { Projection = projection }),
		};
	}

	[Fact]
	public void RenderTargetBitmap_rejects_an_element_that_is_not_shown_and_a_read_before_a_render()
	{
		Run(() =>
		{
			var target = new RenderTargetBitmap();
			Assert.Throws<ArgumentNullException>(() => target.RenderAsync(null!));
			Assert.Throws<ArgumentException>(() => target.RenderAsync(new Border { Width = 10, Height = 10 }));
			Assert.Throws<ArgumentOutOfRangeException>(() => target.RenderAsync(new Border(), -1, 5));
			Assert.ThrowsAny<Exception>(() => target.GetPixelsAsync().GetAwaiter().GetResult());
		});
	}

	// ---- SvgImageSource -----------------------------------------------------------------------------------------

	const string RedSquareSvg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"20\" height=\"10\" viewBox=\"0 0 20 10\">"
		+ "<rect width=\"20\" height=\"10\" fill=\"#ff0000\"/></svg>";

	static InMemoryRandomAccessStream Text(string text)
	{
		var stream = new InMemoryRandomAccessStream();
		var bytes = Encoding.UTF8.GetBytes(text);
		stream.AsStream().Write(bytes, 0, bytes.Length);
		return stream;
	}

	[Fact]
	public void An_SvgImageSource_rejects_a_document_that_is_not_SVG()
	{
		Run(() =>
		{
			var source = new SvgImageSource();
			SvgImageSourceLoadStatus? failure = null;
			source.OpenFailed += (s, e) => failure = e.Status;
			var status = source.SetSourceAsync(Text("this is not xml")).GetAwaiter().GetResult();
			Assert.Equal(SvgImageSourceLoadStatus.InvalidFormat, status);
			Assert.True(Pump(() => failure != null), "OpenFailed did not arrive");
			Assert.Equal(SvgImageSourceLoadStatus.InvalidFormat, failure);
			Assert.Equal(SvgImageSourceLoadStatus.InvalidFormat,
				source.SetSourceAsync(Text("<html/>")).GetAwaiter().GetResult());
		});
	}

	[Fact]
	public void An_SvgImageSource_with_a_missing_file_reports_OpenFailed()
	{
		Run(() =>
		{
			SvgImageSourceLoadStatus? failure = null;
			var source = new SvgImageSource();
			source.OpenFailed += (s, e) => failure = e.Status;
			source.UriSource = new Uri(IoPath.Combine(IoPath.GetTempPath(), "no-such-" + Guid.NewGuid() + ".svg"));
			Assert.True(Pump(() => failure != null), "OpenFailed did not arrive");
			Assert.Equal(SvgImageSourceLoadStatus.Other, failure);
		});
	}

	[Fact]
	public void An_SvgImageSource_draws_the_document_or_fails_with_Other_where_the_runtime_cannot()
	{
		Run(() =>
		{
			var source = new SvgImageSource();
			int opened = 0;
			SvgImageSourceLoadStatus? failure = null;
			source.Opened += (s, e) => opened++;
			source.OpenFailed += (s, e) => failure = e.Status;
			var status = source.SetSourceAsync(Text(RedSquareSvg)).GetAwaiter().GetResult();
			if (!SvgRasterizer.IsAvailable)
			{
				Assert.Equal(SvgImageSourceLoadStatus.Other, status);
				Assert.True(Pump(() => failure != null), "OpenFailed did not arrive");
				Assert.Equal(SvgImageSourceLoadStatus.Other, failure);
				return;
			}
			Assert.Equal(SvgImageSourceLoadStatus.Success, status);
			Assert.True(Pump(() => opened == 1), "Opened did not arrive");
			var image = new Microsoft.UI.Xaml.Controls.Image { Source = source, Stretch = Stretch.Fill };
			using var scene = Show(image, 20, 10);
			var pixels = scene.Until((s, p) => Is(Red, s.At(p, 10, 5)), "the SVG was not drawn");
			AssertIs(Red, scene.At(pixels, 2, 2), "corner");
		});
	}

	[Fact]
	public void The_rasterize_size_of_an_SvgImageSource_sets_the_bitmap_size_and_keeps_the_aspect_ratio()
	{
		Run(() =>
		{
			if (!SvgRasterizer.IsAvailable)
				return;
			var source = new SvgImageSource { RasterizePixelWidth = 80 };
			source.SetSourceAsync(Text(RedSquareSvg)).GetAwaiter().GetResult();
			var peer = source.PeerSource as System.Windows.Media.Imaging.BitmapSource;
			Assert.NotNull(peer);
			Assert.Equal(80, peer!.PixelWidth);
			Assert.Equal(40, peer.PixelHeight);
			source.RasterizePixelHeight = 20;
			peer = (System.Windows.Media.Imaging.BitmapSource)source.PeerSource!;
			Assert.Equal(80, peer.PixelWidth);
			Assert.Equal(20, peer.PixelHeight);
		});
	}

	// ---- BitmapImage additions ----------------------------------------------------------------------------------

	[Fact]
	public void BitmapImage_reports_DownloadProgress_once_and_stores_its_decode_options()
	{
		Run(() =>
		{
			var image = new BitmapImage();
			Assert.Equal(BitmapCreateOptions.None, image.CreateOptions);
			Assert.Equal(DecodePixelType.Physical, image.DecodePixelType);
			image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
			image.DecodePixelType = DecodePixelType.Logical;
			Assert.Equal(BitmapCreateOptions.IgnoreImageCache, image.CreateOptions);
			Assert.Equal(DecodePixelType.Logical, image.DecodePixelType);
			var progress = new System.Collections.Generic.List<int>();
			image.DownloadProgress += (s, e) => progress.Add(e.Progress);
			image.SetSource(Png(Red, 4, 4));
			Assert.Equal(new[] { 100 }, progress);
		});
	}
}
