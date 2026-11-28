using System.Linq;

namespace System.Windows.Documents;

public sealed partial class TextPointer
{
	/// <summary>
	/// Inserts <paramref name="element"/> at this position (WPF has this as an internal member that callers reach by
	/// reflection): an inline goes where <see cref="Run(string, TextPointer)"/> would put a run; a block goes between the
	/// blocks of the container here, splitting the paragraph when the position is inside one.
	/// </summary>
	/// <exception cref="InvalidOperationException">The position cannot hold the element.</exception>
	internal void InsertTextElement(TextElement element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		if (element is Inline inline)
		{
			TextTreeEdit.InsertInline(_doc, Offset, inline);
			return;
		}
		if (!(element is Block block))
			throw new InvalidOperationException("Only an Inline or a Block can be inserted.");
		var paragraph = Paragraph;
		if (paragraph != null)
		{
			InsertParagraphBreak();
			paragraph.SiblingBlocks!.InsertAfter(paragraph, block);
			return;
		}
		var blocks = Parent switch
		{
			FlowDocument d => d.Blocks,
			Section s => s.Blocks,
			ListItem i => i.Blocks,
			TableCell c => c.Blocks,
			AnchoredBlock a => a.Blocks,
			_ => null,
		} ?? throw new InvalidOperationException("The position is not in a container of blocks.");
		var next = blocks.FirstOrDefault(b => TextTreeEdit.StartOffset(_doc.Symbols, b) >= Offset);
		if (next == null)
			blocks.Add(block);
		else
			blocks.InsertBefore(next, block);
	}
}
