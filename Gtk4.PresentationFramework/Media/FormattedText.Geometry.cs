namespace System.Windows.Media;

public sealed partial class FormattedText
{
	/// <summary>
	/// The outline of the text as a <see cref="PathGeometry"/> (nonzero fill), its top-left at
	/// <paramref name="origin"/>, built from Cairo's toy text API like the measurement. An empty geometry when the
	/// text has no outline or Cairo is unavailable.
	/// </summary>
	public Geometry BuildGeometry(Point origin)
	{
		try
		{
			using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, 1, 1);
			using var cr = new Cairo.Context(surface);
			FormattedTextMetrics.Select(cr, this);
			cr.MoveTo(origin.X, origin.Y + cr.FontExtents.Ascent);
			cr.TextPath(Text);
			using var path = cr.CopyPath();
			var geometry = CairoPathReader.ToPathGeometry(path);
			geometry.FillRule = Shapes.FillRule.Nonzero;
			return geometry;
		}
		catch (DllNotFoundException)
		{
			return new PathGeometry();
		}
	}
}
