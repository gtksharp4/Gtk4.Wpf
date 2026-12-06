using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Documents;

/// <summary>
/// The characters of a <c>TextBlock</c> or <c>RichTextBlock</c> and the character range of each text element in them.
/// A run counts its text, a line break and an <see cref="InlineUIContainer"/> one character each (the layout shows a
/// placeholder for a container), and two paragraphs are separated by one character, as the engine lays the text out.
/// The element tags of the real text tree are not counted.
/// </summary>
sealed class TextTree
{
	readonly StringBuilder _text = new StringBuilder();
	readonly List<(TextElement Element, int Start, int End)> _elements = new List<(TextElement, int, int)>();

	TextTree()
	{
	}

	public string Text => _text.ToString();

	public int Length => _text.Length;

	public static TextTree Build(FrameworkElement host)
	{
		var tree = new TextTree();
		switch (host)
		{
			case TextBlock block:
				foreach (var inline in block.Inlines)
					tree.Walk(inline);
				break;
			case RichTextBlock rich:
				bool first = true;
				foreach (var item in rich.Blocks)
				{
					if (item is not Paragraph paragraph)
						continue;
					if (!first)
						tree._text.Append('\n');
					first = false;
					int start = tree._text.Length;
					foreach (var inline in paragraph.Inlines)
						tree.Walk(inline);
					tree._elements.Add((paragraph, start, tree._text.Length));
				}
				break;
		}
		return tree;
	}

	void Walk(Inline inline)
	{
		int start = _text.Length;
		switch (inline)
		{
			case Run run:
				_text.Append(run.Text);
				break;
			case LineBreak:
				_text.Append('\n');
				break;
			case InlineUIContainer:
				_text.Append('\uFFFC');
				break;
			case Span span:
				foreach (var child in span.Inlines)
					Walk(child);
				break;
		}
		_elements.Add((inline, start, _text.Length));
	}

	/// <summary>The character range of <paramref name="element"/>, or false when it is not in the text.</summary>
	public bool TryGetRange(TextElement element, out int start, out int end)
	{
		foreach (var item in _elements)
		{
			if (!ReferenceEquals(item.Element, element))
				continue;
			start = item.Start;
			end = item.End;
			return true;
		}
		start = end = 0;
		return false;
	}

	/// <summary>The innermost element that holds the position, else <paramref name="host"/>.</summary>
	public DependencyObject ParentAt(FrameworkElement host, int offset, LogicalDirection direction)
	{
		TextElement? best = null;
		int bestLength = int.MaxValue;
		foreach (var item in _elements)
		{
			bool holds = direction == LogicalDirection.Forward
				? item.Start <= offset && offset < item.End
				: item.Start < offset && offset <= item.End;
			if (holds && item.End - item.Start < bestLength)
			{
				best = item.Element;
				bestLength = item.End - item.Start;
			}
		}
		return best ?? (DependencyObject)host;
	}

	/// <summary>The text control an element sits in, found through the owner callbacks of the inline collections.</summary>
	public static FrameworkElement? HostOf(TextElement element)
	{
		switch (element)
		{
			case Inline inline:
				return inline.Owner?.Target switch
				{
					TextBlock block => block,
					Paragraph paragraph => HostOf(paragraph),
					_ => null,
				};
			case Paragraph paragraph:
				return paragraph.Host?.Target as RichTextBlock;
			default:
				return null;
		}
	}
}
