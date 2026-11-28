using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Media;

public class GeometryFlattenTests : WpfGtkTestBase
{
	static PathGeometry Curve()
	{
		var figure = new PathFigure { StartPoint = new Point(0, 0) };
		figure.Segments.Add(new BezierSegment(new Point(0, 100), new Point(100, 100), new Point(100, 0)));
		return new PathGeometry(new[] { figure });
	}

	[Fact]
	public void Flattening_a_curve_gives_only_line_segments_with_the_same_bounds() => Run(() =>
	{
		var flat = Curve().GetFlattenedPathGeometry();
		var segments = flat.Figures.SelectMany(f => f.Segments).ToList();
		Assert.True(segments.Count > 4);
		Assert.All(segments, s => Assert.IsType<LineSegment>(s));
		Assert.Equal(new Point(0, 0), flat.Figures[0].StartPoint);
		Assert.Equal(100, ((LineSegment)segments[^1]).Point.X, 6);
		Assert.Equal(0, ((LineSegment)segments[^1]).Point.Y, 6);
	});

	[Fact]
	public void A_tighter_tolerance_gives_more_segments() => Run(() =>
	{
		int coarse = Curve().GetFlattenedPathGeometry(5, ToleranceType.Absolute).Figures[0].Segments.Count;
		int fine = Curve().GetFlattenedPathGeometry(0.01, ToleranceType.Absolute).Figures[0].Segments.Count;
		Assert.True(fine > coarse, $"{fine} > {coarse}");
	});

	[Fact]
	public void The_geometry_transform_is_baked_into_the_flattened_points() => Run(() =>
	{
		var line = new LineGeometry(new Point(0, 0), new Point(10, 0)) { Transform = new TranslateTransform(5, 7) };
		var flat = line.GetFlattenedPathGeometry();
		Assert.Equal(new Point(5, 7), flat.Figures[0].StartPoint);
		Assert.Equal(new Point(15, 7), ((LineSegment)flat.Figures[0].Segments[0]).Point);
	});

	[Fact]
	public void FormattedText_BuildGeometry_outlines_the_text_at_the_origin() => Run(() =>
	{
		var text = new FormattedText("Hi", CultureInfo.GetCultureInfo("en-US"), FlowDirection.LeftToRight,
			new Typeface("Sans"), 40, Brushes.Red, 1.0);
		var geometry = (PathGeometry)text.BuildGeometry(new Point(100, 50));
		Assert.NotEmpty(geometry.Figures);
		var bounds = geometry.Bounds;
		Assert.True(bounds.Left >= 99 && bounds.Top >= 49, bounds.ToString());
		Assert.True(bounds.Width > 10 && bounds.Height > 10, bounds.ToString());
	});

	[Fact]
	public void MatrixAnimationUsingPath_moves_and_rotates_a_MatrixTransform_along_the_path() => Run(() =>
	{
		var figure = new PathFigure { StartPoint = new Point(0, 0) };
		figure.Segments.Add(new LineSegment(new Point(0, 100)));
		var animation = new MatrixAnimationUsingPath
		{
			PathGeometry = new PathGeometry(new[] { figure }),
			DoesRotateWithTangent = true,
			Duration = new Duration(System.TimeSpan.FromSeconds(1)),
		};
		var transform = new MatrixTransform();

		transform.BeginAnimation(MatrixTransform.MatrixProperty, animation);
		AnimationScheduler.TickAllForTest(System.TimeSpan.FromSeconds(0.5));

		var m = transform.Matrix;
		Assert.Equal(0, m.OffsetX, 6);
		Assert.Equal(50, m.OffsetY, 6);
		// A path pointing down is a 90 degree rotation.
		Assert.Equal(0, m.M11, 6);
		Assert.Equal(1, m.M12, 6);
		Assert.Equal(typeof(Matrix), animation.TargetPropertyType);
	});

	[Fact]
	public void MatrixAnimationUsingPath_offset_accumulates_over_repeats_when_IsOffsetCumulative() => Run(() =>
	{
		var figure = new PathFigure { StartPoint = new Point(0, 0) };
		figure.Segments.Add(new LineSegment(new Point(0, 100)));
		var animation = new MatrixAnimationUsingPath
		{
			PathGeometry = new PathGeometry(new[] { figure }),
			IsOffsetCumulative = true,
			Duration = new Duration(System.TimeSpan.FromSeconds(1)),
			RepeatBehavior = new RepeatBehavior(3),
		};
		var transform = new MatrixTransform();

		transform.BeginAnimation(MatrixTransform.MatrixProperty, animation);
		AnimationScheduler.TickAllForTest(System.TimeSpan.FromSeconds(1.5));

		// Second iteration, halfway: one completed iteration adds the path's 100 units.
		Assert.Equal(150, transform.Matrix.OffsetY, 6);
	});

	[Fact]
	public void MatrixTransform_Matrix_is_a_dependency_property() => Run(() =>
	{
		var transform = new MatrixTransform(new Matrix(1, 0, 0, 1, 3, 4));
		Assert.Equal(3, ((Matrix)transform.GetValue(MatrixTransform.MatrixProperty)!).OffsetX);
		transform.SetValue(MatrixTransform.MatrixProperty, new Matrix(1, 0, 0, 1, 9, 8));
		Assert.Equal(9, transform.Value.OffsetX);
		Assert.Equal(Matrix.Identity, new MatrixTransform().Matrix);
	});

	[Fact]
	public void A_BitmapImage_is_never_downloading() => Run(() =>
	{
		var bitmap = new BitmapImage();
		Assert.False(bitmap.IsDownloading);
		bitmap.DownloadCompleted += (s, e) => { };
	});

	[Fact]
	public void A_BitmapImage_converts_to_its_URI_string() => Run(() =>
	{
		Assert.Equal("images/a.scale-100.png",
			new BitmapImage(new System.Uri("images/a.scale-100.png", System.UriKind.Relative)).ToString());
		Assert.Equal("file:///tmp/a b.png",
			new BitmapImage(new System.Uri("file:///tmp/a%20b.png")).ToString());
	});

	[Fact]
	public void A_Matrix_attribute_value_converts_through_the_property_type() => Run(() =>
	{
		var matrix = (Matrix)System.Windows.Markup.XamlValueConverter.Convert(
			typeof(MatrixTransform), MatrixTransform.MatrixProperty, "1,0,0,1,10,12")!;
		Assert.Equal(10, matrix.OffsetX);
		Assert.Equal(12, matrix.OffsetY);
	});
}
