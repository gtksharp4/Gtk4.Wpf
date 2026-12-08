using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Shapes;

public partial class Shape
{
	/// <summary>
	/// The transform that maps the geometry of the shape into its area: the <see cref="Stretch"/> scale and offset
	/// (a <see cref="MatrixTransform"/>; the identity for <c>Stretch.None</c>, and for the shapes that size their own
	/// rectangle, <c>Rectangle</c> and <c>Ellipse</c>). It follows the last layout of the shape.
	/// </summary>
	public Transform GeometryTransform
	{
		get
		{
			var peer = (global::System.Windows.Shapes.Shape)Peer;
			peer.UpdateStretchMatrix(peer.RenderSize);
			var m = peer.StretchMatrix;
			return new MatrixTransform { Matrix = new Matrix(m.M11, m.M12, m.M21, m.M22, m.OffsetX, m.OffsetY) };
		}
	}

	/// <summary>
	/// A brush of what the shape draws (fill and stroke at the size of its last layout), of which a drop shadow or
	/// mask brush uses the alpha. It is a snapshot taken now, so a later change of the shape does not reach it; a
	/// shape that has no size yet gives a brush that paints nothing. A shape larger than 4096 pixels is drawn scaled down.
	/// </summary>
	public CompositionBrush GetAlphaMask()
	{
		var peer = (global::System.Windows.Shapes.Shape)Peer;
		int width = (int)global::System.Math.Ceiling(peer.RenderSize.Width);
		int height = (int)global::System.Math.Ceiling(peer.RenderSize.Height);
		return AlphaMask.FromPaint(width, height, cr => peer.PaintTo(cr, width, height));
	}
}
