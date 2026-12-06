using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Windows.ApplicationModel.DataTransfer;
using Xunit;
using Wpf = System.Windows;

namespace Gtk4.WinUI.Tests;

/// <summary>TextPointer, the content pointers of the text controls and elements, and the selection model.</summary>
public class TextPointerTests : GtkTestBase
{
	static TextBlock Block()
	{
		// "ab", a line break, then a span holding "cd" in a bold run: 5 characters.
		var block = new TextBlock();
		block.Inlines.Add(new Run { Text = "ab" });
		block.Inlines.Add(new LineBreak());
		var span = new Span();
		span.Inlines.Add(new Bold { Inlines = { new Run { Text = "cd" } } });
		block.Inlines.Add(span);
		return block;
	}

	[Fact]
	public void ContentStart_and_ContentEnd_count_the_characters_of_the_text()
	{
		Run(() =>
		{
			var block = Block();
			Assert.Equal(0, block.ContentStart.Offset);
			Assert.Equal(5, block.ContentEnd.Offset);
			Assert.Equal(LogicalDirection.Forward, block.ContentStart.LogicalDirection);
			Assert.Equal(LogicalDirection.Backward, block.ContentEnd.LogicalDirection);
			Assert.Same(block, block.ContentStart.VisualParent);
			Assert.Same(block.Inlines[0], block.ContentStart.Parent);
		});
	}

	[Fact]
	public void Parent_is_the_innermost_element_holding_the_position()
	{
		Run(() =>
		{
			var block = Block();
			var ab = (Run)block.Inlines[0];
			var span = (Span)block.Inlines[2];
			var bold = (Bold)span.Inlines[0];
			var cd = (Run)bold.Inlines[0];
			var middle = block.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward);
			Assert.Same(ab, middle.Parent);
			Assert.Same(cd, block.ContentStart.GetPositionAtOffset(4, LogicalDirection.Forward).Parent);
			// Backward holds the element that ends at the position.
			Assert.Same(ab, block.ContentStart.GetPositionAtOffset(2, LogicalDirection.Backward).Parent);
			Assert.Same(block.Inlines[0], block.ContentStart.Parent);
		});
	}

	[Fact]
	public void GetPositionAtOffset_moves_and_is_null_outside_the_text()
	{
		Run(() =>
		{
			var block = Block();
			var at2 = block.ContentStart.GetPositionAtOffset(2, LogicalDirection.Backward);
			Assert.Equal(2, at2.Offset);
			Assert.Equal(LogicalDirection.Backward, at2.LogicalDirection);
			Assert.Equal(5, at2.GetPositionAtOffset(3, LogicalDirection.Forward).Offset);
			Assert.Equal(0, at2.GetPositionAtOffset(-2, LogicalDirection.Forward).Offset);
			Assert.Null(at2.GetPositionAtOffset(4, LogicalDirection.Forward));
			Assert.Null(at2.GetPositionAtOffset(-3, LogicalDirection.Forward));
		});
	}

	[Fact]
	public void A_RichTextBlock_counts_one_character_between_paragraphs()
	{
		Run(() =>
		{
			var rich = new RichTextBlock();
			var first = new Paragraph();
			first.Inlines.Add(new Run { Text = "abc" });
			var second = new Paragraph();
			second.Inlines.Add(new Run { Text = "de" });
			rich.Blocks.Add(first);
			rich.Blocks.Add(second);
			Assert.Equal(6, rich.ContentEnd.Offset);
			Assert.Equal(0, first.ContentStart.Offset);
			Assert.Equal(3, first.ContentEnd.Offset);
			Assert.Equal(4, second.ContentStart.Offset);
			Assert.Same(second.Inlines[0], rich.ContentStart.GetPositionAtOffset(5, LogicalDirection.Forward).Parent);
			Assert.Same(rich, rich.ContentStart.GetPositionAtOffset(3, LogicalDirection.Forward).Parent);
		});
	}

	[Fact]
	public void The_element_pointers_belong_to_the_text_control_that_holds_the_element()
	{
		Run(() =>
		{
			var block = Block();
			var span = (Span)block.Inlines[2];
			Assert.Equal(3, span.ElementStart.Offset);
			Assert.Equal(5, span.ElementEnd.Offset);
			Assert.Equal(span.ElementStart.Offset, span.ContentStart.Offset);
			Assert.Same(block, span.ElementStart.VisualParent);
			var nested = (Run)((Bold)span.Inlines[0]).Inlines[0];
			Assert.Equal(3, nested.ContentStart.Offset);
			Assert.Equal(5, nested.ContentEnd.Offset);

			var loose = new Run { Text = "x" };
			Assert.Null(loose.ContentStart);
			Assert.Null(loose.ElementEnd);
		});
	}

	[Fact]
	public void A_run_moved_to_another_block_follows_it()
	{
		Run(() =>
		{
			var block = new TextBlock();
			var run = new Run { Text = "abc" };
			block.Inlines.Add(run);
			Assert.Same(block, run.ElementStart.VisualParent);
			block.Inlines.Clear();
			Assert.Null(run.ElementStart);
		});
	}

	[Fact]
	public void Select_and_SelectAll_set_the_selected_text_and_raise_SelectionChanged()
	{
		Run(() =>
		{
			var block = Block();
			int changes = 0;
			block.SelectionChanged += (s, e) => changes++;
			Assert.Equal(string.Empty, block.SelectedText);
			Assert.Null(block.SelectionStart);
			Assert.Null(block.SelectionEnd);

			block.Select(block.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward),
				block.ContentStart.GetPositionAtOffset(4, LogicalDirection.Forward));
			Assert.Equal("b\nc", block.SelectedText);
			Assert.Equal(1, block.SelectionStart!.Offset);
			Assert.Equal(4, block.SelectionEnd!.Offset);
			Assert.Equal(1, changes);

			// The same range again is no change; the reverse order selects the same range.
			block.Select(block.SelectionEnd, block.SelectionStart);
			Assert.Equal(1, changes);

			block.SelectAll();
			Assert.Equal("ab\ncd", block.SelectedText);
			Assert.Equal(2, changes);

			// An empty range is no selection.
			block.Select(block.ContentStart, block.ContentStart);
			Assert.Equal(string.Empty, block.SelectedText);
			Assert.Null(block.SelectionStart);
			Assert.Equal(3, changes);
		});
	}

	[Fact]
	public void Select_rejects_null_and_pointers_of_another_control()
	{
		Run(() =>
		{
			var block = Block();
			var other = Block();
			Assert.Throws<ArgumentNullException>(() => block.Select(null!, block.ContentEnd));
			Assert.Throws<ArgumentException>(() => block.Select(other.ContentStart, other.ContentEnd));
		});
	}

	[Fact]
	public void Changing_the_text_drops_the_selection()
	{
		Run(() =>
		{
			var block = new TextBlock { Text = "hello" };
			int changes = 0;
			block.SelectionChanged += (s, e) => changes++;
			block.SelectAll();
			Assert.Equal("hello", block.SelectedText);
			block.Text = "world";
			Assert.Equal(string.Empty, block.SelectedText);
			Assert.Null(block.SelectionStart);
			Assert.Equal(2, changes);
		});
	}

	[Fact]
	public void The_RichTextBlock_selection_covers_paragraphs()
	{
		Run(() =>
		{
			var rich = new RichTextBlock();
			var first = new Paragraph();
			first.Inlines.Add(new Run { Text = "abc" });
			var second = new Paragraph();
			second.Inlines.Add(new Run { Text = "de" });
			rich.Blocks.Add(first);
			rich.Blocks.Add(second);
			int changes = 0;
			rich.SelectionChanged += (s, e) => changes++;
			rich.Select(first.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward), second.ContentEnd);
			Assert.Equal("bc\nde", rich.SelectedText);
			Assert.Equal(1, changes);
			rich.SelectAll();
			Assert.Equal("abc\nde", rich.SelectedText);
			Assert.Equal(2, changes);
		});
	}

	[Fact]
	public void CopySelectionToClipboard_puts_the_selected_text_on_the_clipboard()
	{
		Run(() =>
		{
			var original = Wpf.Clipboard.Backend;
			Wpf.Clipboard.Backend = new Wpf.InMemoryClipboardBackend();
			try
			{
				var block = new TextBlock { Text = "copy me" };
				block.CopySelectionToClipboard();
				Assert.Empty(Clipboard.GetContent().AvailableFormats);
				block.Select(block.ContentStart, block.ContentStart.GetPositionAtOffset(4, LogicalDirection.Forward));
				block.CopySelectionToClipboard();
				Assert.Equal("copy", Clipboard.GetContent().GetTextAsync().Get());
			}
			finally
			{
				Wpf.Clipboard.Backend = original;
			}
		});
	}

	[Fact]
	public void GetCharacterRect_places_each_character_in_the_laid_out_text()
	{
		Run(() =>
		{
			var block = new TextBlock { Text = "abcdef" };
			using var harness = new LayoutHarness(block, 200, 40);
			var a = block.ContentStart.GetCharacterRect(LogicalDirection.Forward);
			var f = block.ContentStart.GetPositionAtOffset(5, LogicalDirection.Forward)
				.GetCharacterRect(LogicalDirection.Forward);
			var end = block.ContentEnd.GetCharacterRect(LogicalDirection.Forward);
			Assert.True(a.Width > 0 && a.Height > 0);
			Assert.True(f.X > a.X);
			Assert.Equal(a.Y, f.Y, 1);
			// The end of the text is an empty rectangle right of the last character.
			Assert.Equal(0, end.Width);
			Assert.Equal(f.X + f.Width, end.X, 1);
			// Backward from an offset is the character before it.
			var before = block.ContentStart.GetPositionAtOffset(5, LogicalDirection.Backward)
				.GetCharacterRect(LogicalDirection.Backward);
			Assert.Equal(block.ContentStart.GetPositionAtOffset(4, LogicalDirection.Forward)
				.GetCharacterRect(LogicalDirection.Forward).X, before.X, 1);
			// Before the first character going backward: empty, at the start.
			var start = block.ContentStart.GetCharacterRect(LogicalDirection.Backward);
			Assert.Equal(0, start.Width);
			Assert.Equal(a.X, start.X, 1);
		});
	}

	[Fact]
	public void GetCharacterRect_follows_the_line_of_a_wrapped_character()
	{
		Run(() =>
		{
			var block = new TextBlock { Text = "one\ntwo", TextWrapping = TextWrapping.Wrap };
			using var harness = new LayoutHarness(block, 200, 80);
			var first = block.ContentStart.GetCharacterRect(LogicalDirection.Forward);
			var second = block.ContentStart.GetPositionAtOffset(4, LogicalDirection.Forward)
				.GetCharacterRect(LogicalDirection.Forward);
			Assert.True(second.Y > first.Y);
			Assert.Equal(first.X, second.X, 1);
		});
	}

	[Fact]
	public void GetPositionFromPoint_finds_the_character_under_a_point()
	{
		Run(() =>
		{
			var rich = new RichTextBlock();
			var paragraph = new Paragraph();
			paragraph.Inlines.Add(new Run { Text = "abcdef" });
			rich.Blocks.Add(paragraph);
			using var harness = new LayoutHarness(rich, 240, 60);
			var rect = rich.ContentStart.GetPositionAtOffset(3, LogicalDirection.Forward)
				.GetCharacterRect(LogicalDirection.Forward);
			var pointer = rich.GetPositionFromPoint(new global::Windows.Foundation.Point(
				rect.X + rect.Width * 0.25, rect.Y + rect.Height / 2));
			Assert.Equal(3, pointer.Offset);
			var beyond = rich.GetPositionFromPoint(new global::Windows.Foundation.Point(230, 5));
			Assert.Equal(6, beyond.Offset);
		});
	}
}
