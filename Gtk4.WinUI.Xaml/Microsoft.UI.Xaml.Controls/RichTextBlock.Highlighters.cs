using System.Collections.Generic;
using System.Linq;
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
	int ApplyHighlighters(WpfD.Span container, int offset)
	{
		if (_highlighters == null || _highlighters.Count == 0)
			return offset + CountChars(container);
		return Highlight(container, offset);
	}

	int Highlight(WpfD.Span container, int offset)
	{
		var children = container.Inlines.ToList();
		container.Inlines.Clear();
		foreach (var child in children)
		{
			switch (child)
			{
				case WpfD.Run run:
					offset = SplitRun(container, run, offset);
					break;
				case WpfD.Span span:
					container.Inlines.Add(span);
					offset = Highlight(span, offset);
					break;
				default:
					container.Inlines.Add(child);
					offset++;
					break;
			}
		}
		return offset;
	}

	static int CountChars(WpfD.Span container)
	{
		int count = 0;
		foreach (var child in container.Inlines)
			count += child is WpfD.Run run ? run.Text.Length : child is WpfD.Span span ? CountChars(span) : 1;
		return count;
	}

	int SplitRun(WpfD.Span container, WpfD.Run run, int offset)
	{
		string text = run.Text;
		var cuts = new SortedSet<int> { 0, text.Length };
		foreach (var highlighter in _highlighters!)
			foreach (var range in highlighter.Ranges)
			{
				cuts.Add(global::System.Math.Clamp(range.StartIndex - offset, 0, text.Length));
				cuts.Add(global::System.Math.Clamp(range.StartIndex + range.Length - offset, 0, text.Length));
			}
		var points = cuts.ToList();
		if (points.Count == 2)
		{
			Paint(run, Covering(offset));
			container.Inlines.Add(run);
			return offset + text.Length;
		}
		for (int i = 0; i + 1 < points.Count; i++)
		{
			int start = points[i], end = points[i + 1];
			if (end <= start)
				continue;
			var part = new WpfD.Run(text.Substring(start, end - start));
			CopyStyle(run, part);
			Paint(part, Covering(offset + start));
			container.Inlines.Add(part);
		}
		return offset + text.Length;
	}

	TextHighlighter? Covering(int index) =>
		_highlighters!.LastOrDefault(h => h.Ranges.Any(r => index >= r.StartIndex && index < r.StartIndex + r.Length));

	static void Paint(WpfD.Run run, TextHighlighter? highlighter)
	{
		if (highlighter?.Background != null)
			run.Background = highlighter.Background.ToWpf();
		if (highlighter?.Foreground != null)
			run.Foreground = highlighter.Foreground.ToWpf();
	}

	static void CopyStyle(WpfD.Run from, WpfD.Run to)
	{
		to.FontFamily = from.FontFamily;
		to.FontSize = from.FontSize;
		to.FontStyle = from.FontStyle;
		to.FontWeight = from.FontWeight;
		to.Foreground = from.Foreground;
		to.Background = from.Background;
		to.TextDecorations = from.TextDecorations;
	}
}
