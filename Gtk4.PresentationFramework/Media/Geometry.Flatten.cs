using System.Collections.Generic;

namespace System.Windows.Media;

/// <summary>How a flattening tolerance is interpreted.</summary>
public enum ToleranceType
{
	/// <summary>In device-independent units.</summary>
	Absolute,

	/// <summary>Relative to the size of the geometry's bounds.</summary>
	Relative,
}

public abstract partial class Geometry
{
	/// <summary>The default flattening tolerance, in device-independent units.</summary>
	public static double StandardFlatteningTolerance => 0.25;

	/// <summary>
	/// A <see cref="PathGeometry"/> of straight lines approximating this geometry (transform applied).
	/// </summary>
	public PathGeometry GetFlattenedPathGeometry() =>
		GetFlattenedPathGeometry(StandardFlatteningTolerance, ToleranceType.Absolute);

	/// <summary>
	/// A <see cref="PathGeometry"/> of straight lines within <paramref name="tolerance"/> of this geometry.
	/// </summary>
	public PathGeometry GetFlattenedPathGeometry(double tolerance, ToleranceType type)
	{
		if (!(tolerance > 0) || double.IsInfinity(tolerance)) tolerance = StandardFlatteningTolerance;
		if (type == ToleranceType.Relative)
		{
			var b = GetTransformedBounds();
			tolerance = Math.Max(tolerance * Math.Max(b.Width, b.Height), 1e-6);
		}
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, 1, 1);
		using var cr = new Cairo.Context(surface);
		cr.Tolerance = tolerance;
		BuildTransformedPath(cr);
		var rule = this is PathGeometry pg ? pg.FillRule : Shapes.FillRule.EvenOdd;
		using var path = cr.CopyPathFlat();
		var result = CairoPathReader.ToPathGeometry(path);
		result.FillRule = rule;
		return result;
	}
}

static class CairoPathReader
{
	// cairo_path_t data: a header (type, length in elements including itself) followed by length - 1 points.
	internal static PathGeometry ToPathGeometry(Cairo.Path path)
	{
		var figures = new List<PathFigure>();
		PathFigure? figure = null;
		var data = path.Data;
		for (int i = 0; i < path.NumData; i += Math.Max(1, data[i].Header.Length))
		{
			switch (data[i].Header.Type)
			{
				case Cairo.PathDataType.MoveTo:
					figure = new PathFigure { StartPoint = new Point(data[i + 1].Point.X, data[i + 1].Point.Y) };
					figures.Add(figure);
					break;
				case Cairo.PathDataType.LineTo:
					figure?.Segments.Add(new LineSegment(new Point(data[i + 1].Point.X, data[i + 1].Point.Y)));
					break;
				case Cairo.PathDataType.CurveTo:
					figure?.Segments.Add(new BezierSegment(
						new Point(data[i + 1].Point.X, data[i + 1].Point.Y),
						new Point(data[i + 2].Point.X, data[i + 2].Point.Y),
						new Point(data[i + 3].Point.X, data[i + 3].Point.Y)));
					break;
				case Cairo.PathDataType.ClosePath:
					if (figure != null) figure.IsClosed = true;
					break;
			}
		}
		return new PathGeometry(figures);
	}
}
