using System.Collections.Generic;

namespace System.Windows.Documents;

public partial class FlowDocument
{
	/// <summary>Every <see cref="Hyperlink"/> in the document, in document order.</summary>
	internal List<Hyperlink> AllHyperlinks()
	{
		var found = new List<Hyperlink>();
		CollectBlocks(Blocks, found);
		return found;
	}

	static void CollectBlocks(IEnumerable<Block> blocks, List<Hyperlink> into)
	{
		foreach (var block in blocks)
		{
			switch (block)
			{
				case Paragraph p: CollectInlines(p.Inlines, into); break;
				case Section s: CollectBlocks(s.Blocks, into); break;
				case List l:
					foreach (var item in l.ListItems) CollectBlocks(item.Blocks, into);
					break;
				case Table t:
					foreach (var group in t.RowGroups)
						foreach (var row in group.Rows)
							foreach (var cell in row.Cells) CollectBlocks(cell.Blocks, into);
					break;
			}
		}
	}

	static void CollectInlines(IEnumerable<Inline> inlines, List<Hyperlink> into)
	{
		foreach (var inline in inlines)
		{
			if (inline is Hyperlink link) into.Add(link);
			if (inline is Span span) CollectInlines(span.Inlines, into);
			else if (inline is AnchoredBlock anchored) CollectBlocks(anchored.Blocks, into);
		}
	}

	/// <summary>Finds the link a drawn href belongs to: Href, then SyntheticHref, then the URI as written.</summary>
	internal Hyperlink? FindHyperlink(string? href)
	{
		if (href == null) return null;
		var links = AllHyperlinks();
		return links.Find(l => l.Href == href)
			?? links.Find(l => l.SyntheticHref == href)
			?? links.Find(l => l.NavigateUri?.OriginalString == href);
	}
}
