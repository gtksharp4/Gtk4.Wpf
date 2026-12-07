using System.Collections.Generic;
using Microsoft.UI.Xaml.Documents;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml.Controls;

public sealed partial class RichTextBlock
{
	TextHighlighterCollection? _highlighters;

	/// <summary>
	/// Highlighters that paint a background (and foreground) behind ranges of the text. A highlighter that is changed
	/// after it was added is applied again.
	/// </summary>
	public IList<TextHighlighter> TextHighlighters => _highlighters ??= new TextHighlighterCollection(Sync);

	/// <summary>
	/// Splits the runs of <paramref name="container"/> at the range boundaries and sets the brushes of the
	/// highlighted parts. <paramref name="offset"/> is the index of the first character of the container.
	/// </summary>
	int ApplyHighlighters(WpfD.Span container, int offset) =>
		new HighlightPainter(_highlighters ?? (IList<TextHighlighter>)new List<TextHighlighter>()).Apply(container, offset);
}
