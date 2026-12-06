using Windows.Foundation;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

public partial class Geometry
{
	/// <summary>
	/// The tight bounds of the drawn shape (curves and arcs included, transform applied): the engine flattens the
	/// shape and takes the extent of the lines, so the control points of a curve do not widen the box.
	/// </summary>
	internal static Rect TightBounds(WpfMedia.Geometry peer)
	{
		try
		{
			double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
			void Include(global::System.Windows.Point p)
			{
				if (p.X < minX) minX = p.X;
				if (p.Y < minY) minY = p.Y;
				if (p.X > maxX) maxX = p.X;
				if (p.Y > maxY) maxY = p.Y;
			}
			foreach (var figure in peer.GetFlattenedPathGeometry().Figures)
			{
				Include(figure.StartPoint);
				foreach (var segment in figure.Segments)
				{
					if (segment is WpfMedia.LineSegment line) Include(line.Point);
				}
			}
			if (minX <= maxX && minY <= maxY)
				return new Rect(minX, minY, maxX - minX, maxY - minY);
		}
		catch (global::System.DllNotFoundException)
		{
		}
		var b = peer.Bounds;
		return b.IsEmpty ? new Rect(0, 0, 0, 0) : new Rect(b.X, b.Y, b.Width, b.Height);
	}
}
