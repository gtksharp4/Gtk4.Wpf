using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Documents;
using WpfD = System.Windows.Documents;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Splits the runs of a peer span at the boundaries of the ranges of text highlighters and sets the brushes of the
/// highlighted parts. Indexes count the characters of the runs, one for each line break and one between two paragraphs;
/// where highlighters overlap, the one later in the list wins.
/// </summary>
sealed class HighlightPainter
{
	readonly IList<TextHighlighter> _highlighters;

	public HighlightPainter(IList<TextHighlighter> highlighters)
	{
		_highlighters = highlighters;
	}

	/// <summary>
	/// Paints the container; <paramref name="offset"/> is the index of its first character and the result the index
	/// after its last.
	/// </summary>
	public int Apply(WpfD.Span container, int offset)
	{
		if (_highlighters.Count == 0)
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
		foreach (var highlighter in _highlighters)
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
		_highlighters.LastOrDefault(h => h.Ranges.Any(r => index >= r.StartIndex && index < r.StartIndex + r.Length));

	static void Paint(WpfD.Run run, TextHighlighter? highlighter)
	{
		if (highlighter?.Background != null)
			run.Background = highlighter.Background.ToWpf();
		if (highlighter?.Foreground != null)
			run.Foreground = highlighter.Foreground.ToWpf();
	}

	// Copies only the values the source sets itself, so the parts keep inheriting the block's font and brush.
	static void CopyStyle(WpfD.Run from, WpfD.Run to)
	{
		var locals = from.GetLocalValueEnumerator();
		while (locals.MoveNext())
		{
			var entry = locals.Current;
			if (!ReferenceEquals(entry.Property, WpfD.Run.TextProperty))
				to.SetValue(entry.Property, entry.Value);
		}
		to.TextDecorations = from.TextDecorations;
		to.PangoSpanExtras = from.PangoSpanExtras;
		if (from.ExplicitFlowDirection is global::System.Windows.FlowDirection flow)
			to.FlowDirection = flow;
	}
}
