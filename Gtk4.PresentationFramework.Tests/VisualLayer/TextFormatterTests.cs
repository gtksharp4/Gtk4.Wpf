#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.VisualLayer;

/// <summary>TextFormatter / TextLine: runs pulled from a TextSource, wrapped at the paragraph width, drawn as text.</summary>
public class TextFormatterTests : WpfGtkTestBase
{
	sealed class RunProperties : TextRunProperties
	{
		public override Typeface Typeface { get; } = new Typeface("Sans");
		public override double FontRenderingEmSize => 16;
		public override double FontHintingEmSize => 16;
		public TextDecorationCollection Decorations;
		public override TextDecorationCollection TextDecorations => Decorations;
		public override Brush ForegroundBrush => Brushes.Black;
		public override Brush BackgroundBrush => null;
		public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;
		public override TextEffectCollection TextEffects => null;
	}

	sealed class ParagraphProperties : TextParagraphProperties
	{
		public TextAlignment Alignment = TextAlignment.Left;
		public TextWrapping Wrapping = TextWrapping.Wrap;
		public double FirstLineIndent;
		public double Height;
		public TextRunProperties Run = new RunProperties();
		public override FlowDirection FlowDirection => FlowDirection.LeftToRight;
		public override TextAlignment TextAlignment => Alignment;
		public override double LineHeight => Height;
		public override bool FirstLineInParagraph => true;
		public override TextRunProperties DefaultTextRunProperties => Run;
		public override TextWrapping TextWrapping => Wrapping;
		public override TextMarkerProperties TextMarkerProperties => null;
		public override double Indent => FirstLineIndent;
	}

	/// <summary>Hands out the given strings as consecutive runs, then an end of paragraph.</summary>
	sealed class PartsSource : TextSource
	{
		readonly string[] _parts;
		readonly TextRunProperties _props;
		public readonly List<int> Requested = new();

		public PartsSource(params string[] parts) : this(null, parts) { }

		public PartsSource(TextDecorationCollection decorations, params string[] parts)
		{
			_parts = parts;
			_props = new RunProperties { Decorations = decorations };
		}

		public int TextLength => _parts.Sum(p => p.Length);

		public override TextRun GetTextRun(int index)
		{
			Requested.Add(index);
			int start = 0;
			foreach (string part in _parts)
			{
				if (index < start + part.Length)
					return new TextCharacters(part, index - start, part.Length - (index - start), _props);
				start += part.Length;
			}
			return new TextEndOfParagraph(1);
		}

		public override TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int limit) =>
			new(limit, new CultureSpecificCharacterBufferRange(CultureInfo.InvariantCulture,
				new CharacterBufferRange(string.Concat(_parts), 0, limit)));

		public override int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int index) => index;
	}

	static List<TextLine> FormatAll(PartsSource source, double width, ParagraphProperties props = null)
	{
		props ??= new ParagraphProperties();
		var formatter = TextFormatter.Create();
		var lines = new List<TextLine>();
		int position = 0;
		while (position < source.TextLength)
		{
			var line = formatter.FormatLine(source, position, width, props, null);
			lines.Add(line);
			position += line.Length;
		}
		return lines;
	}

	static double WordWidth(string word) =>
		TextFormatter.Create().FormatLine(new PartsSource(word), 0, double.PositiveInfinity, new ParagraphProperties(), null).Width;

	[Fact]
	public void Runs_are_pulled_from_the_source_in_order_and_make_up_one_line()
	{
		var source = new PartsSource("Hello ", "brave ", "world");
		var line = TextFormatter.Create().FormatLine(source, 0, 1000, new ParagraphProperties(), null);

		Assert.Equal(new[] { 0, 6, 12, 17 }, source.Requested.Distinct().ToArray());
		Assert.Equal(17 + 1, line.Length);
		var spans = line.GetTextRunSpans();
		Assert.Equal(new[] { 6, 6, 5, 1 }, spans.Select(s => s.Length).ToArray());
		Assert.IsType<TextEndOfParagraph>(spans.Last().Value);
		Assert.All(spans.Take(3), s => Assert.IsType<TextCharacters>(s.Value));
	}

	[Fact]
	public void A_line_never_exceeds_the_paragraph_width_and_the_lines_cover_the_text()
	{
		var source = new PartsSource(string.Join(" ", Enumerable.Repeat("lorem ipsum dolor", 12)));
		double width = WordWidth("lorem ipsum dolor") * 1.5;
		var lines = FormatAll(source, width);

		Assert.True(lines.Count > 3, $"expected several lines, got {lines.Count}");
		Assert.All(lines, l => Assert.True(l.Width <= width + 0.01, $"line width {l.Width} exceeds {width}"));
		Assert.All(lines.Take(lines.Count - 1), l => Assert.True(l.Width > width / 3));
		Assert.Equal(source.TextLength + 1, lines.Sum(l => l.Length));
	}

	[Fact]
	public void A_narrower_paragraph_breaks_into_more_lines()
	{
		var source = new PartsSource(string.Join(" ", Enumerable.Repeat("word", 12)));
		double one = WordWidth("word");
		Assert.Equal(12, FormatAll(source, one * 1.3).Count);
		Assert.True(FormatAll(source, one * 3.4).Count is > 3 and < 12);
		Assert.Single(FormatAll(source, 100 * one));
	}

	[Fact]
	public void Lines_break_at_word_boundaries_and_keep_trailing_spaces_out_of_the_width()
	{
		var source = new PartsSource("word word word");
		var lines = FormatAll(source, WordWidth("word") * 1.5);

		Assert.Equal(3, lines.Count);
		Assert.Equal(5, lines[0].Length);
		Assert.Equal(1, lines[0].TrailingWhitespaceLength);
		Assert.True(lines[0].WidthIncludingTrailingWhitespace > lines[0].Width);
		Assert.Equal(WordWidth("word"), lines[0].Width, 3);
	}

	[Fact]
	public void A_hard_newline_ends_the_line_and_is_counted_in_its_length()
	{
		var source = new PartsSource("ab\r\ncd");
		var formatter = TextFormatter.Create();
		var first = formatter.FormatLine(source, 0, 1000, new ParagraphProperties(), null);
		Assert.Equal(4, first.Length);
		Assert.Equal(2, first.NewlineLength);
		var second = formatter.FormatLine(source, first.Length, 1000, new ParagraphProperties(), null);
		Assert.Equal(3, second.Length);
		Assert.Equal(0, second.NewlineLength);
	}

	[Fact]
	public void The_end_of_paragraph_run_is_part_of_the_last_line_and_ends_no_break()
	{
		var line = TextFormatter.Create().FormatLine(new PartsSource("ab"), 0, 1000, new ParagraphProperties(), null);
		Assert.Equal(3, line.Length);
		Assert.Null(line.GetTextLineBreak());
		Assert.False(line.HasOverflowed);
	}

	[Fact]
	public void A_line_with_only_an_end_of_paragraph_has_the_height_of_the_default_run()
	{
		var source = new PartsSource();
		var line = TextFormatter.Create().FormatLine(source, 0, 1000, new ParagraphProperties(), null);
		Assert.Equal(1, line.Length);
		Assert.Equal(0, line.Width);
		Assert.True(line.Height > 8);
		Assert.True(line.Baseline > 0 && line.Baseline < line.Height);
	}

	[Fact]
	public void Wrap_cuts_a_word_wider_than_the_paragraph_and_WrapWithOverflow_keeps_it_whole()
	{
		var source = new PartsSource("abcdefghijklmnop");
		double narrow = WordWidth("abcdefg");

		var cut = FormatAll(source, narrow, new ParagraphProperties { Wrapping = TextWrapping.Wrap });
		Assert.True(cut.Count >= 2);
		Assert.All(cut, l => Assert.True(l.Width <= narrow + 0.01));

		var overflow = FormatAll(source, narrow, new ParagraphProperties { Wrapping = TextWrapping.WrapWithOverflow });
		Assert.Single(overflow);
		Assert.True(overflow[0].HasOverflowed);
		Assert.True(overflow[0].Width > narrow);
	}

	[Fact]
	public void NoWrap_keeps_everything_up_to_the_newline_on_one_line()
	{
		var source = new PartsSource(string.Join(" ", Enumerable.Repeat("word", 10)));
		var lines = FormatAll(source, WordWidth("word"), new ParagraphProperties { Wrapping = TextWrapping.NoWrap });
		Assert.Single(lines);
	}

	[Fact]
	public void Alignment_positions_the_line_in_the_paragraph()
	{
		var source = new PartsSource("word");
		double width = 400, w = WordWidth("word");
		double Start(TextAlignment a) => FormatAll(source, width, new ParagraphProperties { Alignment = a })[0].Start;

		Assert.Equal(0, Start(TextAlignment.Left));
		Assert.Equal(width - w, Start(TextAlignment.Right), 3);
		Assert.Equal((width - w) / 2, Start(TextAlignment.Center), 3);
	}

	[Fact]
	public void Justify_stretches_a_wrapped_line_to_the_paragraph_width()
	{
		var source = new PartsSource(string.Join(" ", Enumerable.Repeat("word", 8)));
		double width = WordWidth("word") * 3.6;
		var lines = FormatAll(source, width, new ParagraphProperties { Alignment = TextAlignment.Justify });
		Assert.True(lines.Count > 1);
		Assert.Equal(width, lines[0].Width, 3);
	}

	[Fact]
	public void The_first_line_indent_moves_the_line_and_narrows_the_room()
	{
		var source = new PartsSource("word");
		var line = FormatAll(source, 400, new ParagraphProperties { FirstLineIndent = 30 })[0];
		Assert.Equal(30, line.Start, 3);
	}

	[Fact]
	public void An_explicit_line_height_is_used()
	{
		var line = TextFormatter.Create().FormatLine(new PartsSource("ab"), 0, 1000,
			new ParagraphProperties { Height = 40 }, null);
		Assert.Equal(40, line.Height);
		Assert.True(line.TextHeight < 40);
	}

	[Fact]
	public void Draw_records_the_words_as_text_at_their_positions_below_the_origin()
	{
		var line = TextFormatter.Create().FormatLine(new PartsSource("alpha beta"), 0, 1000, new ParagraphProperties(), null);
		var dc = new DrawingContext();
		line.Draw(dc, new Point(10, 20), InvertAxes.None);

		var texts = dc.Commands.Where(c => c.Kind == DrawingContext.DrawCommandKind.DrawText)
			.Select(c => ((FormattedText, Point))c.Arg).ToList();
		Assert.Equal(new[] { "alpha ", "beta" }, texts.Select(t => t.Item1.Text).ToArray());
		Assert.All(texts, t => Assert.InRange(t.Item2.Y, 20, 20 + line.Height));
		Assert.Equal(10, texts[0].Item2.X, 3);
		Assert.True(texts[1].Item2.X > texts[0].Item2.X);
	}

	[Fact]
	public void Draw_paints_ink_through_a_DrawingGroup()
	{
		var line = TextFormatter.Create().FormatLine(new PartsSource("Hello"), 0, 1000, new ParagraphProperties(), null);
		var group = new DrawingGroup();
		using (var dc = group.Open())
			line.Draw(dc, new Point(5, 5), InvertAxes.None);

		Assert.Single(group.Children);
		Assert.True(group.Bounds.Width > 20 && group.Bounds.Height > 8);
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, 200, 60);
		using (var cr = new Cairo.Context(surface)) group.Draw(cr);
		surface.Flush();
		Assert.Contains(surface.Data.Where((_, i) => i % 4 == 3), a => a > 100);
	}

	[Fact]
	public void Draw_rejects_inversion()
	{
		var line = TextFormatter.Create().FormatLine(new PartsSource("a"), 0, 1000, new ParagraphProperties(), null);
		Assert.Throws<NotSupportedException>(() => line.Draw(new DrawingContext(), default, InvertAxes.Vertical));
	}

	[Fact]
	public void Character_hits_map_to_distances_and_back()
	{
		var line = TextFormatter.Create().FormatLine(new PartsSource("alpha beta"), 0, 1000, new ParagraphProperties(), null);
		double x0 = line.GetDistanceFromCharacterHit(new CharacterHit(0, 0));
		double x6 = line.GetDistanceFromCharacterHit(new CharacterHit(6, 0));
		double xEnd = line.GetDistanceFromCharacterHit(new CharacterHit(9, 1));
		Assert.Equal(0, x0, 3);
		Assert.True(x6 > x0 && xEnd > x6);
		Assert.Equal(new CharacterHit(6, 0), line.GetCharacterHitFromDistance(x6 + 0.5));
		Assert.Equal(new CharacterHit(0, 1), line.GetNextCaretCharacterHit(new CharacterHit(0, 0)));
		Assert.Equal(new CharacterHit(0, 0), line.GetPreviousCaretCharacterHit(new CharacterHit(0, 1)));
	}

	[Fact]
	public void MinMax_width_is_the_widest_word_and_the_unwrapped_paragraph()
	{
		var source = new PartsSource("alpha beta gamma");
		var mm = TextFormatter.Create().FormatMinMaxParagraphWidth(source, 0, new ParagraphProperties());
		Assert.Equal(new[] { "alpha", "beta", "gamma" }.Max(WordWidth), mm.MinWidth, 3);
		Assert.Equal(WordWidth("alpha beta gamma"), mm.MaxWidth, 1);
	}

	[Fact]
	public void Invalid_arguments_are_rejected()
	{
		var formatter = TextFormatter.Create();
		var source = new PartsSource("a");
		Assert.Throws<ArgumentNullException>(() => formatter.FormatLine(null, 0, 10, new ParagraphProperties(), null));
		Assert.Throws<ArgumentOutOfRangeException>(() => formatter.FormatLine(source, -1, 10, new ParagraphProperties(), null));
		Assert.Throws<ArgumentOutOfRangeException>(() => formatter.FormatLine(source, 0, -1, new ParagraphProperties(), null));
		Assert.Throws<ArgumentNullException>(() => formatter.FormatLine(source, 0, 10, null, null));
		Assert.Throws<ArgumentOutOfRangeException>(() => new TextCharacters("a", 0, 0, new RunProperties()));
	}

	[Fact]
	public void Character_buffer_ranges_slice_and_compare()
	{
		var range = new CharacterBufferRange("hello world", 6, 5);
		Assert.Equal(5, range.Length);
		Assert.False(range.IsEmpty);
		Assert.True(CharacterBufferRange.Empty.IsEmpty);
		var sub = new CharacterBufferRange(range, 1, 3);
		Assert.Equal(3, sub.Length);
		Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterBufferRange("abc", 1, 5));
		var run = new TextCharacters(sub.CharacterBufferReference, 3, new RunProperties());
		Assert.Equal(3, run.Length);
	}

	[Fact]
	public void DrawingGroup_Open_replaces_the_children_with_one_drawing_per_command()
	{
		var group = new DrawingGroup();
		using (var dc = group.Open())
		{
			dc.DrawRectangle(Brushes.Red, null, new Rect(0, 0, 10, 10));
			dc.DrawEllipse(Brushes.Blue, null, new Point(20, 20), 5, 5);
			dc.DrawLine(new Pen(Brushes.Black, 1), new Point(0, 0), new Point(30, 30));
		}
		Assert.Equal(3, group.Children.Count);
		using (var dc = group.Open())
			dc.DrawRectangle(Brushes.Red, null, new Rect(0, 0, 10, 10));
		Assert.Single(group.Children);
	}

	[Fact]
	public void The_TextDecorations_string_converter_reads_location_names()
	{
		var dp = System.Windows.Controls.TextBlock.TextDecorationsProperty;
		var decorations = (TextDecorationCollection)XamlValueConverter.Convert(typeof(System.Windows.Controls.TextBlock), dp,
			"Underline, Strikethrough");
		Assert.Equal(new[] { TextDecorationLocation.Underline, TextDecorationLocation.Strikethrough },
			decorations.Select(d => d.Location).ToArray());
		Assert.Empty((TextDecorationCollection)XamlValueConverter.Convert(typeof(System.Windows.Controls.TextBlock), dp, "None"));
		Assert.Throws<FormatException>(() => XamlValueConverter.Convert(typeof(System.Windows.Controls.TextBlock), dp, "Wavy"));
	}

	static TextDecorationCollection ConvertDecorations(string text) =>
		(TextDecorationCollection)XamlValueConverter.Convert(typeof(System.Windows.Controls.TextBlock),
			System.Windows.Controls.TextBlock.TextDecorationsProperty, text);

	[Theory]
	[InlineData("none")]
	[InlineData("NONE")]
	[InlineData("  None ")]
	public void The_TextDecorations_converter_accepts_None_in_any_case_as_the_whole_value(string text) =>
		Assert.Empty(ConvertDecorations(text));

	[Theory]
	[InlineData("Underline,Strikethrough")]
	[InlineData(" underline , STRIKETHROUGH ")]
	public void The_TextDecorations_converter_splits_on_commas_and_trims(string text) =>
		Assert.Equal(new[] { TextDecorationLocation.Underline, TextDecorationLocation.Strikethrough },
			ConvertDecorations(text).Select(d => d.Location).ToArray());

	[Theory]
	[InlineData("Underline Strikethrough")]
	[InlineData("Underline, Underline")]
	[InlineData("underline,UNDERLINE")]
	[InlineData("None, Underline")]
	[InlineData("Underline, None")]
	[InlineData("Underline,")]
	public void The_TextDecorations_converter_rejects_spaces_repeats_and_a_None_that_is_not_alone(string text) =>
		Assert.Throws<FormatException>(() => ConvertDecorations(text));

	[Fact]
	public void TextDecoration_takes_a_location_pen_and_units()
	{
		var pen = new Pen(Brushes.Red, 2);
		var d = new TextDecoration(TextDecorationLocation.OverLine, pen, 3, TextDecorationUnit.Pixel,
			TextDecorationUnit.FontRenderingEmSize);
		Assert.Equal(TextDecorationLocation.OverLine, d.Location);
		Assert.Same(pen, d.Pen);
		Assert.Equal(3, d.PenOffset);
		Assert.Equal(TextDecorationUnit.Pixel, d.PenOffsetUnit);
		Assert.Equal(TextDecorationUnit.FontRenderingEmSize, d.PenThicknessUnit);
	}

	static List<(FormattedText Text, Point At)> DrawnTexts(TextLine line)
	{
		var dc = new DrawingContext();
		line.Draw(dc, new Point(0, 0), InvertAxes.None);
		return dc.Commands.Where(c => c.Kind == DrawingContext.DrawCommandKind.DrawText)
			.Select(c => ((FormattedText, Point))c.Arg).ToList();
	}

	[Fact]
	public void Trailing_whitespace_split_across_runs_is_counted_and_kept_out_of_the_width()
	{
		var source = new PartsSource("abc  ", "  ");
		var props = new ParagraphProperties { Alignment = TextAlignment.Right };
		var line = TextFormatter.Create().FormatLine(source, 0, 400, props, null);

		Assert.Equal(4, line.TrailingWhitespaceLength);
		Assert.Equal(WordWidth("abc"), line.Width, 2);
		Assert.True(line.WidthIncludingTrailingWhitespace > line.Width + 1);
		Assert.Equal(400 - WordWidth("abc"), line.Start, 2);
	}

	[Fact]
	public void A_word_split_across_runs_is_not_broken_at_the_run_boundary()
	{
		var source = new PartsSource("ab", "cd ef");
		double width = (WordWidth("ab") + WordWidth("abcd")) / 2;
		var lines = FormatAll(source, width, new ParagraphProperties { Wrapping = TextWrapping.WrapWithOverflow });

		Assert.Equal(2, lines.Count);
		Assert.Equal(5, lines[0].Length);
		Assert.Equal(1, lines[0].TrailingWhitespaceLength);
		Assert.Equal(3, lines[1].Length);
	}

	[Fact]
	public void Wrap_cuts_a_word_split_across_runs_and_marks_the_line_truncated()
	{
		var source = new PartsSource("abcdefgh", "ijklmnop");
		double narrow = WordWidth("abcdefghij");
		var lines = FormatAll(source, narrow);

		Assert.True(lines.Count >= 2);
		Assert.True(lines[0].IsTruncated);
		Assert.All(lines, l => Assert.True(l.Width <= narrow + 0.01));
		Assert.Equal(source.TextLength + 1, lines.Sum(l => l.Length));
		Assert.False(FormatAll(new PartsSource("ab cd"), 1000)[0].IsTruncated);
	}

	[Fact]
	public void Justify_adds_no_gap_inside_a_word_split_across_runs()
	{
		var source = new PartsSource("wo", "rd word word");
		double width = WordWidth("word") * 2.6;
		double[] Xs(TextAlignment a) => DrawnTexts(FormatAll(source, width,
			new ParagraphProperties { Alignment = a })[0]).Select(t => t.At.X).ToArray();
		var left = Xs(TextAlignment.Left);
		var justified = Xs(TextAlignment.Justify);

		Assert.Equal(left[1] - left[0], justified[1] - justified[0], 3);
		Assert.True(justified[2] - justified[1] > left[2] - left[1] + 1);
	}

	[Fact]
	public void A_CR_ending_one_run_and_an_LF_opening_the_next_are_one_newline()
	{
		var source = new PartsSource("ab\r", "\ncd");
		var formatter = TextFormatter.Create();
		var first = formatter.FormatLine(source, 0, 1000, new ParagraphProperties(), null);
		Assert.Equal(4, first.Length);
		Assert.Equal(2, first.NewlineLength);
		var second = formatter.FormatLine(source, first.Length, 1000, new ParagraphProperties(), null);
		Assert.Equal(0, second.NewlineLength);
		Assert.Equal(3, second.Length);
	}

	[Fact]
	public void Decorations_are_drawn_with_the_pen_brush_and_a_scaled_thickness()
	{
		var pen = new Pen(Brushes.Red, 2) { StartLineCap = PenLineCap.Round };
		var decorations = new TextDecorationCollection
		{
			new TextDecoration(TextDecorationLocation.Underline, pen, 0, TextDecorationUnit.Pixel,
				TextDecorationUnit.FontRenderingEmSize),
			new TextDecoration(TextDecorationLocation.Strikethrough),
		};
		var line = TextFormatter.Create().FormatLine(new PartsSource(decorations, "alpha beta"), 0, 1000,
			new ParagraphProperties(), null);
		var dc = new DrawingContext();
		line.Draw(dc, new Point(0, 0), InvertAxes.None);
		var lines = dc.Commands.Where(c => c.Kind == DrawingContext.DrawCommandKind.DrawLine).ToList();

		// Two decorations on each of the two words.
		Assert.Equal(4, lines.Count);
		var underline = lines[0].Pen;
		Assert.Equal(Colors.Red, ((SolidColorBrush)underline.Brush).Color);
		Assert.Equal(2 * 16, underline.Thickness, 3);
		Assert.Equal(PenLineCap.Round, underline.StartLineCap);
		Assert.Equal(2, pen.Thickness);
		var plain = lines[1].Pen;
		Assert.Equal(Colors.Black, ((SolidColorBrush)plain.Brush).Color);
		Assert.Equal(1, plain.Thickness, 3);
		// The first word's line runs to the next word; the last one stops at the end of the word.
		var (a0, a1) = ((Point, Point))lines[0].Arg;
		var (b0, b1) = ((Point, Point))lines[2].Arg;
		Assert.Equal(b0.X, a1.X, 3);
		Assert.True(b1.X - b0.X > 0 && b1.X <= line.Width + 0.01);
	}
}
