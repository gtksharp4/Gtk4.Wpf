using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The plain-text ranges and selection of the RichEditBox document.</summary>
public class RichEditRangeTests : GtkTestBase
{
	static RichEditBox Box(string text)
	{
		var box = new RichEditBox();
		box.Document.SetText(TextSetOptions.None, text);
		return box;
	}

	[Fact]
	public void GetRange_reads_text_positions_and_lengths()
	{
		Run(() =>
		{
			var doc = Box("Hello world").Document;
			var range = doc.GetRange(6, 11);
			Assert.Equal("world", range.Text);
			Assert.Equal(6, range.StartPosition);
			Assert.Equal(11, range.EndPosition);
			Assert.Equal(5, range.Length);
			Assert.Equal(11, range.StoryLength);
			Assert.Equal('w', range.Character);
			Assert.Equal(11, doc.GetRange(0, 99).EndPosition);
			Assert.Equal(3, doc.GetRange(5, 3).StartPosition);
		});
	}

	[Fact]
	public void Paragraphs_read_with_CR_and_GetText_honours_the_options()
	{
		Run(() =>
		{
			var doc = Box("one\ntwo").Document;
			var all = doc.GetRange(0, 7);
			Assert.Equal("one\rtwo", all.Text);
			all.GetText(TextGetOptions.UseLf, out string lf);
			Assert.Equal("one\ntwo", lf);
			all.GetText(TextGetOptions.UseCrlf, out string crlf);
			Assert.Equal("one\r\ntwo", crlf);
			Assert.Equal('\r', doc.GetRange(3, 4).Character);
		});
	}

	[Fact]
	public void Setting_the_Text_replaces_the_range_in_the_box_and_leaves_the_range_around_it()
	{
		Run(() =>
		{
			var box = Box("Hello world");
			var range = box.Document.GetRange(6, 11);
			range.Text = "GTK";
			box.Document.GetText(TextGetOptions.None, out string text);
			Assert.Equal("Hello GTK", text);
			Assert.Equal(6, range.StartPosition);
			Assert.Equal(9, range.EndPosition);
			range.SetText(TextSetOptions.None, "a\rb");
			box.Document.GetText(TextGetOptions.UseLf, out text);
			Assert.Equal("Hello a\nb", text);
		});
	}

	[Fact]
	public void Move_collapses_and_steps_by_characters_words_and_paragraphs()
	{
		Run(() =>
		{
			var doc = Box("alpha beta\ngamma").Document;
			var range = doc.GetRange(2, 4);
			Assert.Equal(1, range.Move(TextRangeUnit.Character, 1));
			Assert.Equal((5, 5), (range.StartPosition, range.EndPosition));
			Assert.Equal(1, range.Move(TextRangeUnit.Word, 1));
			Assert.Equal(6, range.StartPosition);
			Assert.Equal(-1, range.Move(TextRangeUnit.Word, -1));
			Assert.Equal(0, range.StartPosition);
			Assert.Equal(1, range.Move(TextRangeUnit.Paragraph, 1));
			Assert.Equal(11, range.StartPosition);
			Assert.Equal(1, range.Move(TextRangeUnit.Paragraph, 5));
			Assert.Equal(16, range.StartPosition);
			Assert.Equal(0, range.Move(TextRangeUnit.CharacterFormat, 1));
		});
	}

	[Fact]
	public void MoveEnd_and_MoveStart_extend_and_cross()
	{
		Run(() =>
		{
			var doc = Box("alpha beta gamma").Document;
			var range = doc.GetRange(0, 0);
			Assert.Equal(2, range.MoveEnd(TextRangeUnit.Word, 2));
			Assert.Equal("alpha beta ", range.Text);
			Assert.Equal(-1, range.MoveEnd(TextRangeUnit.Word, -1));
			Assert.Equal("alpha ", range.Text);
			Assert.Equal(1, range.MoveStart(TextRangeUnit.Word, 1));
			Assert.Equal((6, 6), (range.StartPosition, range.EndPosition));
		});
	}

	[Fact]
	public void Expand_StartOf_and_EndOf_work_on_units()
	{
		Run(() =>
		{
			var doc = Box("one two\nthree").Document;
			var range = doc.GetRange(5, 5);
			Assert.Equal(3, range.Expand(TextRangeUnit.Word));
			Assert.Equal("two", range.Text);
			var p = doc.GetRange(9, 10);
			p.Expand(TextRangeUnit.Paragraph);
			Assert.Equal((8, 13), (p.StartPosition, p.EndPosition));
			var s = doc.GetRange(10, 10);
			s.StartOf(TextRangeUnit.Paragraph, false);
			Assert.Equal(8, s.StartPosition);
			s.EndOf(TextRangeUnit.Story, false);
			Assert.Equal(13, s.EndPosition);
			var e = doc.GetRange(2, 2);
			e.StartOf(TextRangeUnit.Story, true);
			Assert.Equal((0, 2), (e.StartPosition, e.EndPosition));
		});
	}

	[Fact]
	public void FindText_selects_the_next_match_with_case_and_word_options()
	{
		Run(() =>
		{
			var doc = Box("Cat catalog cat").Document;
			var range = doc.GetRange(0, 0);
			Assert.Equal(3, range.FindText("cat", 99, FindOptions.None));
			Assert.Equal((0, 3), (range.StartPosition, range.EndPosition));
			Assert.Equal(3, range.FindText("cat", 99, FindOptions.None));
			Assert.Equal(4, range.StartPosition);
			var word = doc.GetRange(0, 0);
			Assert.Equal(3, word.FindText("cat", 99, FindOptions.Case | FindOptions.Word));
			Assert.Equal(12, word.StartPosition);
			var none = doc.GetRange(0, 0);
			Assert.Equal(0, none.FindText("dog", 99, FindOptions.None));
			Assert.Equal((0, 0), (none.StartPosition, none.EndPosition));
			var back = doc.GetRange(15, 15);
			Assert.Equal(3, back.FindText("cat", -99, FindOptions.Case));
			Assert.Equal(12, back.StartPosition);
		});
	}

	[Fact]
	public void FindText_searches_from_the_start_of_a_range_forward_and_from_its_end_backward()
	{
		Run(() =>
		{
			var doc = Box("x ab cd x").Document;
			var all = doc.GetRange(0, 9);
			Assert.Equal(1, all.FindText("x", 9, FindOptions.None));
			Assert.Equal((0, 1), (all.StartPosition, all.EndPosition));
			var back = doc.GetRange(0, 9);
			Assert.Equal(1, back.FindText("x", -9, FindOptions.None));
			Assert.Equal((8, 9), (back.StartPosition, back.EndPosition));
		});
	}

	[Fact]
	public void FindText_skips_a_range_that_itself_matches()
	{
		Run(() =>
		{
			var doc = Box("x ab cd x").Document;
			var forward = doc.GetRange(0, 1);
			Assert.Equal(1, forward.FindText("x", 99, FindOptions.None));
			Assert.Equal(8, forward.StartPosition);
			var back = doc.GetRange(8, 9);
			Assert.Equal(1, back.FindText("x", -99, FindOptions.None));
			Assert.Equal(0, back.StartPosition);
		});
	}

	[Fact]
	public void FindText_with_count_zero_searches_inside_a_range_and_after_an_empty_one()
	{
		Run(() =>
		{
			var doc = Box("ab cd ab").Document;
			var inside = doc.GetRange(1, 5);
			Assert.Equal(0, inside.FindText("ab", 0, FindOptions.None));
			Assert.Equal((1, 5), (inside.StartPosition, inside.EndPosition));
			var inner = doc.GetRange(0, 5);
			Assert.Equal(2, inner.FindText("cd", 0, FindOptions.None));
			Assert.Equal(3, inner.StartPosition);
			var after = doc.GetRange(1, 1);
			Assert.Equal(2, after.FindText("ab", 0, FindOptions.None));
			Assert.Equal(6, after.StartPosition);
		});
	}

	[Fact]
	public void Delete_removes_units_or_the_range()
	{
		Run(() =>
		{
			var box = Box("one two three");
			var range = box.Document.GetRange(4, 4);
			Assert.Equal(1, range.Delete(TextRangeUnit.Word, 1));
			box.Document.GetText(TextGetOptions.None, out string text);
			Assert.Equal("one three", text);
			var span = box.Document.GetRange(0, 4);
			span.Delete(TextRangeUnit.Character, 1);
			box.Document.GetText(TextGetOptions.None, out text);
			Assert.Equal("three", text);
		});
	}

	[Fact]
	public void Clones_and_comparisons()
	{
		Run(() =>
		{
			var doc = Box("abcdef").Document;
			var a = doc.GetRange(1, 4);
			var b = a.GetClone();
			Assert.True(a.IsEqual(b));
			b.Collapse(true);
			Assert.False(a.IsEqual(b));
			Assert.True(b.InRange(a));
			Assert.False(a.InRange(b));
			Assert.True(a.InStory(b));
			b.SetRange(0, 6);
			Assert.True(a.InRange(b));
		});
	}

	[Fact]
	public void The_selection_is_the_boxs_selection_and_TypeText_replaces_it()
	{
		Run(() =>
		{
			var box = Box("Hello world");
			var selection = box.Document.Selection;
			Assert.Equal(SelectionType.InsertionPoint, selection.Type);
			selection.SetRange(6, 11);
			Assert.Equal(SelectionType.Normal, selection.Type);
			Assert.Equal("world", selection.Text);
			Assert.Equal("world", box.Editor.SelectedText);
			selection.TypeText("there");
			box.Document.GetText(TextGetOptions.None, out string text);
			Assert.Equal("Hello there", text);
			Assert.Equal(11, selection.StartPosition);
			Assert.Equal(11, selection.EndPosition);
			Assert.Same(selection, box.Document.Selection);
		});
	}

	[Fact]
	public void The_selection_moves_with_extend_and_collapses_without_it()
	{
		Run(() =>
		{
			var box = Box("one two");
			var selection = box.Document.Selection;
			selection.SetRange(0, 0);
			Assert.Equal(3, selection.MoveRight(TextRangeUnit.Character, 3, true));
			Assert.Equal("one", selection.Text);
			selection.MoveRight(TextRangeUnit.Character, 1, false);
			Assert.Equal((3, 3), (selection.StartPosition, selection.EndPosition));
			selection.HomeKey(TextRangeUnit.Line, false);
			Assert.Equal(0, selection.StartPosition);
			selection.EndKey(TextRangeUnit.Line, true);
			Assert.Equal("one two", selection.Text);
		});
	}

	[Fact]
	public void Math_mode_is_stored()
	{
		Run(() =>
		{
			var doc = new RichEditBox().Document;
			Assert.Equal(RichEditMathMode.NoMath, doc.GetMathMode());
			doc.SetMathMode(RichEditMathMode.MathOnly);
			Assert.Equal(RichEditMathMode.MathOnly, doc.GetMathMode());
		});
	}
}
