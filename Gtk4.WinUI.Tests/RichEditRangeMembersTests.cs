using System;
using System.Linq;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Windows.Storage.Streams;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>RichEditTextRange and the new members of ITextRange and RichEditTextDocument.</summary>
public class RichEditRangeMembersTests : GtkTestBase
{
	static RichEditBox Box(string text, double width = 300, double height = double.NaN)
	{
		var box = new RichEditBox { Width = width };
		if (!double.IsNaN(height))
			box.Height = height;
		box.Document.SetText(TextSetOptions.None, text);
		return box;
	}

	static Window Show(RichEditBox box)
	{
		var window = new Window { NoActivate = true, Content = box };
		window.Activate();
		Assert.True(Pump(() => box.Editor.Peer.Widget.IsMapped && box.Editor.Peer.Widget.Width > 0), "not laid out");
		TextSettle.Until(() => (box.Editor.Peer.Widget.Width, box.Editor.Peer.Widget.Height));
		return window;
	}

	void WithClipboard(Action body) => Run(() =>
	{
		var original = Wpf.Clipboard.Backend;
		Wpf.Clipboard.Backend = new Wpf.InMemoryClipboardBackend();
		try { body(); }
		finally { Wpf.Clipboard.Backend = original; }
	});

	[Fact]
	public void GetRange_and_GetClone_give_RichEditTextRange_that_know_their_story()
	{
		Run(() =>
		{
			var box = Box("hello world");
			var range = box.Document.GetRange(0, 5);
			Assert.IsType<RichEditTextRange>(range);
			var clone = range.GetClone();
			Assert.IsType<RichEditTextRange>(clone);
			Assert.NotSame(range, clone);
			Assert.True(range.IsEqual(clone));
			Assert.True(range.InStory(clone));
			Assert.True(range.InStory(box.Document.Selection));
			Assert.False(range.InStory(Box("other").Document.GetRange(0, 1)));
			Assert.True(((RichEditTextRange)range).Equals((RichEditTextRange)range));
			Assert.False(((RichEditTextRange)range).Equals((RichEditTextRange)clone));
		});
	}

	[Fact]
	public void GetIndex_numbers_the_unit_at_the_start_and_SetIndex_goes_to_a_numbered_unit()
	{
		Run(() =>
		{
			var box = Box("one two three");
			var range = box.Document.GetRange(4, 4);
			Assert.Equal(5, range.GetIndex(TextRangeUnit.Character));
			Assert.Equal(2, range.GetIndex(TextRangeUnit.Word));
			Assert.Equal(1, range.GetIndex(TextRangeUnit.Paragraph));
			Assert.Equal(0, range.GetIndex(TextRangeUnit.Object));
			range.SetIndex(TextRangeUnit.Word, 3, true);
			Assert.Equal((8, 13), (range.StartPosition, range.EndPosition));
			range.SetIndex(TextRangeUnit.Word, 1, false);
			Assert.Equal((0, 0), (range.StartPosition, range.EndPosition));
			range.SetIndex(TextRangeUnit.Word, -1, true);
			Assert.Equal((8, 13), (range.StartPosition, range.EndPosition));
			range.SetIndex(TextRangeUnit.Word, 9, true);
			Assert.Equal((8, 13), (range.StartPosition, range.EndPosition));
			range.SetIndex(TextRangeUnit.Character, 2, true);
			Assert.Equal((1, 2), (range.StartPosition, range.EndPosition));
		});
	}

	[Fact]
	public void GetCharacterUtf32_reads_the_character_at_an_offset_from_the_end_of_the_range()
	{
		Run(() =>
		{
			var box = Box("ab\ud83d\ude00c\nd");
			var range = box.Document.GetRange(0, 1);
			range.GetCharacterUtf32(out uint value, 0);
			Assert.Equal((uint)'b', value);
			range.GetCharacterUtf32(out value, -1);
			Assert.Equal((uint)'a', value);
			range.GetCharacterUtf32(out value, 1);
			Assert.Equal(0x1F600u, value);
			range.GetCharacterUtf32(out value, 4);
			Assert.Equal(13u, value);
			range.GetCharacterUtf32(out value, 99);
			Assert.Equal(0u, value);
			range.GetCharacterUtf32(out value, -5);
			Assert.Equal(0u, value);
		});
	}

	[Fact]
	public void Copy_Cut_and_Paste_go_through_the_clipboard_and_respect_read_only()
	{
		WithClipboard(() =>
		{
			var box = Box("hello world");
			var range = box.Document.GetRange(0, 6);
			Assert.False(range.CanPaste(0));
			range.Copy();
			Assert.Equal("hello ", Wpf.Clipboard.GetText());
			Assert.True(range.CanPaste(0));
			Assert.True(range.CanPaste(13));
			Assert.False(range.CanPaste(2));
			range.Cut();
			Assert.Equal("world", box.Editor.Text);
			var end = box.Document.GetRange(5, 5);
			end.Paste(0);
			Assert.Equal("worldhello ", box.Editor.Text);
			Assert.Equal((5, 11), (end.StartPosition, end.EndPosition));
			box.IsReadOnly = true;
			Assert.False(end.CanPaste(0));
			end.Paste(0);
			end.GetRange().Cut();
			Assert.Equal("worldhello ", box.Editor.Text);
			box.Document.GetRange(0, 0).Copy();
			Assert.Equal("hello ", Wpf.Clipboard.GetText());
		});
	}

	[Fact]
	public void The_stream_methods_move_the_text_of_the_range()
	{
		Run(() =>
		{
			var box = Box("one two three");
			var range = box.Document.GetRange(4, 7);
			using var stream = new InMemoryRandomAccessStream();
			range.GetTextViaStream(TextGetOptions.None, stream);
			stream.Seek(0);
			var other = box.Document.GetRange(0, 3);
			other.SetTextViaStream(TextSetOptions.None, stream);
			Assert.Equal("two two three", box.Editor.Text);
			Assert.Throws<ArgumentNullException>(() => other.SetTextViaStream(TextSetOptions.None, null!));
			Assert.Throws<ArgumentNullException>(() => other.GetTextViaStream(TextGetOptions.None, null!));
		});
	}

	[Fact]
	public void MatchSelection_makes_the_range_the_selection()
	{
		Run(() =>
		{
			var box = Box("one two three");
			box.Document.Selection.SetRange(4, 7);
			var range = box.Document.GetRange(0, 0);
			range.MatchSelection();
			Assert.Equal((4, 7), (range.StartPosition, range.EndPosition));
		});
	}

	[Fact]
	public void Points_and_rectangles_follow_the_characters_of_the_shown_box()
	{
		Run(() =>
		{
			var box = Box("Hello world");
			Assert.Equal(default, box.Document.GetRange(2, 2).GetRectOf());
			var window = Show(box);
			var doc = box.Document;
			var left = doc.GetRange(0, 1);
			left.GetRect(PointOptions.None, out var first, out int hit);
			Assert.Equal(0, hit);
			Assert.True(first.Width > 2 && first.Height > 5);
			var word = doc.GetRange(0, 5);
			word.GetRect(PointOptions.None, out var span, out _);
			Assert.True(span.Width > first.Width * 3);
			Assert.Equal(first.X, span.X, 1);
			var caret = doc.GetRange(3, 3);
			caret.GetRect(PointOptions.None, out var empty, out _);
			Assert.Equal(0, empty.Width);
			left.GetPoint(HorizontalCharacterAlignment.Left, VerticalCharacterAlignment.Top, PointOptions.Start, out var topLeft);
			left.GetPoint(HorizontalCharacterAlignment.Right, VerticalCharacterAlignment.Bottom, PointOptions.Start, out var bottomRight);
			left.GetPoint(HorizontalCharacterAlignment.Center, VerticalCharacterAlignment.Baseline, PointOptions.Start, out var middle);
			Assert.Equal(first.X, topLeft.X, 1);
			Assert.Equal(first.Y, topLeft.Y, 1);
			Assert.Equal(first.X + first.Width, bottomRight.X, 1);
			Assert.Equal(first.Y + first.Height, bottomRight.Y, 1);
			Assert.InRange(middle.X, topLeft.X, bottomRight.X);
			Assert.InRange(middle.Y, topLeft.Y, bottomRight.Y);
			// Start picks the start of the range; without it the end.
			word.GetPoint(HorizontalCharacterAlignment.Left, VerticalCharacterAlignment.Top, PointOptions.Start, out var start);
			word.GetPoint(HorizontalCharacterAlignment.Left, VerticalCharacterAlignment.Top, PointOptions.None, out var end);
			Assert.True(end.X > start.X + 10);
			window.Close();
		});
	}

	[Fact]
	public void SetPoint_and_GetRangeFromPoint_find_the_character_at_a_point()
	{
		Run(() =>
		{
			var box = Box("Hello world");
			var window = Show(box);
			var doc = box.Document;
			doc.GetRange(6, 7).GetRect(PointOptions.None, out var w, out _);
			var inside = new Point(w.X + 1, w.Y + w.Height / 2);
			var found = doc.GetRangeFromPoint(inside, PointOptions.None);
			Assert.Equal((6, 6), (found.StartPosition, found.EndPosition));
			Assert.IsType<RichEditTextRange>(found);
			var range = doc.GetRange(0, 0);
			range.SetPoint(inside, PointOptions.None, false);
			Assert.Equal((6, 6), (range.StartPosition, range.EndPosition));
			doc.GetRange(0, 2).GetRect(PointOptions.None, out var twoChars, out _);
			var extended = doc.GetRange(0, 2);
			extended.SetPoint(inside, PointOptions.None, true);
			Assert.Equal((0, 6), (extended.StartPosition, extended.EndPosition));
			var before = doc.GetRange(8, 10);
			before.SetPoint(new Point(w.X + 1, w.Y + w.Height / 2), PointOptions.None, true);
			Assert.Equal((6, 10), (before.StartPosition, before.EndPosition));
			var far = doc.GetRangeFromPoint(new Point(250, 5), PointOptions.None);
			Assert.Equal(11, far.StartPosition);
			window.Close();
		});
	}

	[Fact]
	public void ScrollIntoView_brings_a_character_of_a_long_text_into_the_box()
	{
		Run(() =>
		{
			var text = string.Join("\n", System.Linq.Enumerable.Range(0, 80).Select(i => "line " + i));
			var box = Box(text, 300, 120);
			var window = Show(box);
			var doc = box.Document;
			var last = doc.GetRange(text.Length - 2, text.Length - 1);
			last.GetRect(PointOptions.None, out var before, out _);
			Assert.True(before.Y > box.ActualHeight, "the last line should be below the box");
			last.ScrollIntoView(PointOptions.None);
			Pump(() =>
			{
				last.GetRect(PointOptions.None, out var now, out _);
				return now.Y < box.ActualHeight;
			});
			last.GetRect(PointOptions.None, out var after, out _);
			Assert.True(after.Y >= 0 && after.Y < box.ActualHeight, $"y={after.Y}");
			window.Close();
		});
	}

	[Fact]
	public void The_document_undoes_and_redoes_the_edits_of_its_ranges()
	{
		Run(() =>
		{
			var box = Box("hello");
			var doc = box.Document;
			doc.ClearUndoRedoHistory();
			Assert.False(doc.CanUndo());
			doc.GetRange(0, 1).Text = "J";
			Assert.Equal("Jello", box.Editor.Text);
			doc.GetRange(4, 5).Text = "y";
			Assert.True(doc.CanUndo());
			doc.Undo();
			Assert.Equal("Jello", box.Editor.Text);
			Assert.True(doc.CanRedo());
			doc.Undo();
			Assert.Equal("hello", box.Editor.Text);
			Assert.False(doc.CanUndo());
			doc.Redo();
			doc.Redo();
			Assert.Equal("Jelly", box.Editor.Text);
			Assert.False(doc.CanRedo());
			doc.ClearUndoRedoHistory();
			Assert.False(doc.CanUndo());
		});
	}

	[Fact]
	public void BeginUndoGroup_makes_the_edits_up_to_EndUndoGroup_one_step()
	{
		Run(() =>
		{
			var box = Box("abc");
			var doc = box.Document;
			doc.ClearUndoRedoHistory();
			doc.BeginUndoGroup();
			doc.GetRange(0, 1).Text = "x";
			doc.GetRange(1, 2).Text = "y";
			doc.GetRange(2, 3).Text = "z";
			doc.EndUndoGroup();
			Assert.Equal("xyz", box.Editor.Text);
			doc.Undo();
			Assert.Equal("abc", box.Editor.Text);
			Assert.False(doc.CanUndo());
		});
	}

	[Fact]
	public void UndoLimit_caps_the_history_and_zero_turns_it_off()
	{
		Run(() =>
		{
			var box = Box("a");
			var doc = box.Document;
			Assert.Equal(100u, doc.UndoLimit);
			doc.ClearUndoRedoHistory();
			doc.UndoLimit = 2;
			Assert.Equal(2u, doc.UndoLimit);
			for (int i = 0; i < 5; i++)
				doc.GetRange(0, 1).Text = i.ToString();
			doc.Undo();
			doc.Undo();
			Assert.False(doc.CanUndo());
			Assert.Equal("2", box.Editor.Text);
			doc.UndoLimit = 0;
			doc.GetRange(0, 1).Text = "x";
			Assert.False(doc.CanUndo());
		});
	}

	[Fact]
	public void CanCopy_and_CanPaste_follow_the_selection_the_clipboard_and_read_only()
	{
		WithClipboard(() =>
		{
			var box = Box("hello");
			var doc = box.Document;
			Assert.False(doc.CanCopy());
			doc.Selection.SetRange(0, 2);
			Assert.True(doc.CanCopy());
			Assert.False(doc.CanPaste());
			doc.Selection.Copy();
			Assert.True(doc.CanPaste());
			box.IsReadOnly = true;
			Assert.False(doc.CanPaste());
		});
	}

	[Fact]
	public void CaretType_Null_hides_the_caret_of_the_editor()
	{
		Run(() =>
		{
			var box = Box("hello");
			var peer = (WpfC.TextBox)box.Editor.Peer;
			Assert.Equal(CaretType.Normal, box.Document.CaretType);
			Assert.False(peer.CaretHidden);
			box.Document.CaretType = CaretType.Null;
			Assert.True(peer.CaretHidden);
			var window = Show(box);
			Assert.True(peer.CaretHidden);
			box.Document.CaretType = CaretType.Normal;
			Assert.False(peer.CaretHidden);
			window.Close();
		});
	}

	[Fact]
	public void The_display_options_are_kept_and_the_batch_count_balances()
	{
		Run(() =>
		{
			var doc = Box("x").Document;
			Assert.Equal(36f, doc.DefaultTabStop);
			doc.DefaultTabStop = 72f;
			Assert.Equal(72f, doc.DefaultTabStop);
			doc.AlignmentIncludesTrailingWhitespace = true;
			doc.IgnoreTrailingCharacterSpacing = true;
			Assert.True(doc.AlignmentIncludesTrailingWhitespace && doc.IgnoreTrailingCharacterSpacing);
			Assert.Equal(1, doc.BatchDisplayUpdates());
			Assert.Equal(2, doc.BatchDisplayUpdates());
			Assert.Equal(1, doc.ApplyDisplayUpdates());
			Assert.Equal(0, doc.ApplyDisplayUpdates());
			Assert.Equal(0, doc.ApplyDisplayUpdates());
		});
	}

	[Fact]
	public void The_new_enums_have_the_real_values()
	{
		Assert.Equal(new[] { 0, 1, 2 }, Array.ConvertAll((HorizontalCharacterAlignment[])Enum.GetValues(typeof(HorizontalCharacterAlignment)), v => (int)v));
		Assert.Equal(2, (int)VerticalCharacterAlignment.Bottom);
		Assert.Equal(32, (int)PointOptions.Start);
		Assert.Equal(65536, (int)PointOptions.NoHorizontalScroll);
		Assert.Equal(262144, (int)PointOptions.NoVerticalScroll);
		Assert.Equal(1024, (int)PointOptions.Transform);
	}
}

static class RangeTestExtensions
{
	public static ITextRange GetRange(this ITextRange range) => range;

	public static Rect GetRectOf(this ITextRange range)
	{
		range.GetRect(PointOptions.None, out var rect, out _);
		return rect;
	}
}
