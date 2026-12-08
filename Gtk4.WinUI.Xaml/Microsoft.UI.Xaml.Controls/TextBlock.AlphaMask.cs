using Microsoft.UI.Composition;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public sealed partial class TextBlock
{
	/// <summary>
	/// A brush of the shape of the text (its glyphs and its underline, at the size of the last layout), of which a drop
	/// shadow or mask brush uses the alpha. It is a snapshot taken now, so a later change of the text does not reach
	/// it; a block that has no size yet or no text gives a brush that paints nothing. Fallback: elements embedded in
	/// the text (<c>InlineUIContainer</c>) are separate widgets and are not part of the shape.
	/// </summary>
	public CompositionBrush GetAlphaMask()
	{
		var peer = (WpfC.TextBlock)Peer;
		int width = (int)global::System.Math.Ceiling(peer.RenderSize.Width);
		int height = (int)global::System.Math.Ceiling(peer.RenderSize.Height);
		return AlphaMask.FromPaint(width, height, cr => peer.PaintAlphaMask(cr));
	}
}
