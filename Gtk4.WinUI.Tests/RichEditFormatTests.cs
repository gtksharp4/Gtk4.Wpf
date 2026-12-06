using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Controls;
using Windows.UI.Text;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>The character and paragraph formats of the RichEditBox document: the model and what GTK draws.</summary>
public class RichEditFormatTests : GtkTestBase
{
	const float Undefined = -9999999f;

	static RichEditBox Box(string text)
	{
		var box = new RichEditBox();
		box.Document.SetText(TextSetOptions.None, text);
		return box;
	}

	[Fact]
	public void Bold_On_Off_and_Toggle_apply_to_the_range_only()
	{
		Run(() =>
		{
			var doc = Box("Hello world").Document;
			var hello = doc.GetRange(0, 5);
			Assert.Equal(FormatEffect.Off, hello.CharacterFormat.Bold);
			hello.CharacterFormat.Bold = FormatEffect.On;
			Assert.Equal(FormatEffect.On, hello.CharacterFormat.Bold);
			Assert.Equal(700, hello.CharacterFormat.Weight);
			Assert.Equal(FormatEffect.Off, doc.GetRange(6, 11).CharacterFormat.Bold);
			Assert.Equal(FormatEffect.Undefined, doc.GetRange(0, 11).CharacterFormat.Bold);
			hello.CharacterFormat.Bold = FormatEffect.Toggle;
			Assert.Equal(FormatEffect.Off, hello.CharacterFormat.Bold);
			Assert.Equal(400, hello.CharacterFormat.Weight);
			hello.CharacterFormat.Bold = FormatEffect.Toggle;
			Assert.Equal(FormatEffect.On, hello.CharacterFormat.Bold);
			hello.CharacterFormat.Bold = FormatEffect.Undefined;
			Assert.Equal(FormatEffect.On, hello.CharacterFormat.Bold);
		});
	}

	[Fact]
	public void Toggle_on_a_mixed_range_follows_its_first_character()
	{
		Run(() =>
		{
			var doc = Box("Hello world").Document;
			doc.GetRange(0, 5).CharacterFormat.Bold = FormatEffect.On;
			var all = doc.GetRange(0, 11);
			all.CharacterFormat.Bold = FormatEffect.Toggle;
			Assert.Equal(FormatEffect.Off, all.CharacterFormat.Bold);
			doc.GetRange(6, 11).CharacterFormat.Bold = FormatEffect.On;
			all.CharacterFormat.Bold = FormatEffect.Toggle;
			Assert.Equal(FormatEffect.On, all.CharacterFormat.Bold);
		});
	}

	[Fact]
	public void The_other_effects_size_name_and_colours_read_back()
	{
		Run(() =>
		{
			var doc = Box("Hello world").Document;
			var range = doc.GetRange(6, 11);
			var f = range.CharacterFormat;
			f.Italic = FormatEffect.On;
			f.Underline = UnderlineType.Double;
			f.Strikethrough = FormatEffect.On;
			f.Size = 24f;
			f.Name = "Courier New";
			f.ForegroundColor = Colors.Red;
			f.BackgroundColor = Colors.Yellow;
			f.Spacing = 2f;
			f.FontStretch = FontStretch.Condensed;
			f.Hidden = FormatEffect.On;
			var read = doc.GetRange(6, 11).CharacterFormat;
			Assert.Equal(FormatEffect.On, read.Italic);
			Assert.Equal(FontStyle.Italic, read.FontStyle);
			Assert.Equal(UnderlineType.Double, read.Underline);
			Assert.Equal(FormatEffect.On, read.Strikethrough);
			Assert.Equal(24f, read.Size);
			Assert.Equal("Courier New", read.Name);
			Assert.Equal(Colors.Red, read.ForegroundColor);
			Assert.Equal(Colors.Yellow, read.BackgroundColor);
			Assert.Equal(2f, read.Spacing);
			Assert.Equal(FontStretch.Condensed, read.FontStretch);
			Assert.Equal(FormatEffect.On, read.Hidden);
			Assert.Equal(LinkType.NotALink, read.LinkType);
			var other = doc.GetRange(0, 5).CharacterFormat;
			Assert.Equal(FormatEffect.Off, other.Italic);
			Assert.Equal(UnderlineType.None, other.Underline);
			Assert.NotEqual(24f, other.Size);
		});
	}

	[Fact]
	public void Mixed_values_read_as_undefined()
	{
		Run(() =>
		{
			var doc = Box("Hello world").Document;
			var f = doc.GetRange(0, 5).CharacterFormat;
			f.Size = 30f;
			f.Name = "Arial";
			f.ForegroundColor = Colors.Blue;
			f.Underline = UnderlineType.Single;
			var all = doc.GetRange(0, 11).CharacterFormat;
			Assert.Equal(Undefined, all.Size);
			Assert.Equal(string.Empty, all.Name);
			Assert.Equal(UnderlineType.Undefined, all.Underline);
			Assert.Equal(400, doc.GetRange(0, 11).CharacterFormat.Weight);
			doc.GetRange(0, 5).CharacterFormat.Weight = 600;
			Assert.Equal(-9999999, doc.GetRange(0, 11).CharacterFormat.Weight);
			Assert.Equal(FontStyle.Normal, doc.GetRange(0, 11).CharacterFormat.FontStyle);
		});
	}

	[Fact]
	public void Superscript_and_Subscript_exclude_each_other()
	{
		Run(() =>
		{
			var f = Box("x2").Document.GetRange(1, 2).CharacterFormat;
			f.Superscript = FormatEffect.On;
			Assert.Equal(FormatEffect.On, f.Superscript);
			f.Subscript = FormatEffect.On;
			Assert.Equal(FormatEffect.On, f.Subscript);
			Assert.Equal(FormatEffect.Off, f.Superscript);
			f.Subscript = FormatEffect.Toggle;
			Assert.Equal(FormatEffect.Off, f.Subscript);
		});
	}

	[Fact]
	public void Invalid_values_are_ignored()
	{
		Run(() =>
		{
			var f = Box("abc").Document.GetRange(0, 3).CharacterFormat;
			float size = f.Size;
			f.Size = 0f;
			f.Size = Undefined;
			f.Weight = 0;
			f.Name = string.Empty;
			f.ForegroundColor = f.ForegroundColor;
			Assert.Equal(size, f.Size);
			Assert.Equal(400, f.Weight);
			Assert.NotEqual(string.Empty, f.Name);
		});
	}

	[Fact]
	public void Clones_are_detached_and_SetClone_and_the_property_copy_the_defined_properties()
	{
		Run(() =>
		{
			var doc = Box("Hello world").Document;
			var source = doc.GetRange(0, 5).CharacterFormat;
			source.Bold = FormatEffect.On;
			source.Size = 20f;
			var clone = source.GetClone();
			Assert.True(clone.IsEqual(source));
			source.Size = 22f;
			Assert.Equal(20f, clone.Size);
			Assert.False(clone.IsEqual(source));
			var target = doc.GetRange(6, 11);
			target.CharacterFormat = clone;
			Assert.Equal(FormatEffect.On, target.CharacterFormat.Bold);
			Assert.Equal(20f, target.CharacterFormat.Size);
			var mixedClone = doc.GetRange(0, 11).CharacterFormat.GetClone();
			Assert.Equal(22f, doc.GetRange(0, 5).CharacterFormat.Size);
			var third = Box("abcdef").Document.GetRange(0, 3).CharacterFormat;
			third.SetClone(mixedClone);
			Assert.Equal(UnderlineType.None, third.Underline);
			Assert.NotEqual(Undefined, third.Size);
			Assert.Throws<System.ArgumentNullException>(() => third.SetClone(null!));
		});
	}

	[Fact]
	public void Formats_follow_edits_of_the_text()
	{
		Run(() =>
		{
			var box = Box("Hello world");
			var doc = box.Document;
			doc.GetRange(6, 11).CharacterFormat.Bold = FormatEffect.On;
			doc.GetRange(0, 0).Text = ">> ";
			Assert.Equal(FormatEffect.On, doc.GetRange(9, 14).CharacterFormat.Bold);
			Assert.Equal(FormatEffect.Off, doc.GetRange(0, 9).CharacterFormat.Bold);
			doc.GetRange(0, 3).Text = string.Empty;
			Assert.Equal(FormatEffect.On, doc.GetRange(6, 11).CharacterFormat.Bold);
			Assert.Equal("world", doc.GetRange(6, 11).Text);
			box.Editor.Text = "Hello bold world";
			Assert.Equal(FormatEffect.On, doc.GetRange(12, 16).CharacterFormat.Bold);
			doc.GetRange(16, 16).Text = "!";
			Assert.Equal(FormatEffect.On, doc.GetRange(16, 17).CharacterFormat.Bold);
			Assert.Equal("Hello bold world!", box.Editor.Text);
		});
	}

	[Fact]
	public void SetText_gives_the_new_text_the_defaults()
	{
		Run(() =>
		{
			var doc = Box("Hello").Document;
			doc.GetRange(0, 5).CharacterFormat.Bold = FormatEffect.On;
			doc.GetRange(0, 5).ParagraphFormat.Alignment = ParagraphAlignment.Right;
			doc.SetText(TextSetOptions.None, "Hello again");
			Assert.Equal(FormatEffect.Off, doc.GetRange(0, 11).CharacterFormat.Bold);
			Assert.Equal(ParagraphAlignment.Left, doc.GetRange(0, 11).ParagraphFormat.Alignment);
		});
	}

	[Fact]
	public void The_default_format_reads_the_control_and_applies_to_unformatted_text()
	{
		Run(() =>
		{
			var box = Box("one two");
			box.FontSize = 20;
			var doc = box.Document;
			var defaults = doc.GetDefaultCharacterFormat();
			Assert.Equal(20f, defaults.Size);
			Assert.Equal(FormatEffect.Off, defaults.Bold);
			var def = doc.GetDefaultCharacterFormat();
			def.Bold = FormatEffect.On;
			def.Italic = FormatEffect.On;
			Assert.Equal(FormatEffect.On, doc.GetRange(0, 7).CharacterFormat.Bold);
			doc.GetRange(0, 3).CharacterFormat.Bold = FormatEffect.Off;
			Assert.Equal(FormatEffect.Off, doc.GetRange(0, 3).CharacterFormat.Bold);
			Assert.Equal(FormatEffect.On, doc.GetRange(4, 7).CharacterFormat.Bold);
			Assert.Equal(FormatEffect.On, doc.GetRange(0, 7).CharacterFormat.Italic);
			var replacement = doc.GetRange(0, 1).CharacterFormat.GetClone();
			replacement.Size = 33f;
			doc.SetDefaultCharacterFormat(replacement);
			Assert.Equal(33f, doc.GetDefaultCharacterFormat().Size);
			Assert.Equal(33f, doc.GetRange(4, 7).CharacterFormat.Size);
			Assert.Throws<System.ArgumentNullException>(() => doc.SetDefaultCharacterFormat(null!));
		});
	}

	[Fact]
	public void The_selection_has_the_format_of_its_text()
	{
		Run(() =>
		{
			var doc = Box("Hello world").Document;
			doc.Selection.SetRange(6, 11);
			doc.Selection.CharacterFormat.Italic = FormatEffect.On;
			Assert.Equal(FormatEffect.On, doc.GetRange(6, 11).CharacterFormat.Italic);
			Assert.Equal(FormatEffect.Off, doc.GetRange(0, 6).CharacterFormat.Italic);
			doc.Selection.ParagraphFormat.Alignment = ParagraphAlignment.Center;
			Assert.Equal(ParagraphAlignment.Center, doc.GetRange(0, 2).ParagraphFormat.Alignment);
		});
	}

	[Fact]
	public void An_insertion_point_reads_the_character_before_it_and_ignores_writes()
	{
		Run(() =>
		{
			var doc = Box("ab").Document;
			doc.GetRange(0, 1).CharacterFormat.Bold = FormatEffect.On;
			var caret = doc.GetRange(1, 1);
			Assert.Equal(FormatEffect.On, caret.CharacterFormat.Bold);
			caret.CharacterFormat.Bold = FormatEffect.Off;
			Assert.Equal(FormatEffect.On, doc.GetRange(0, 1).CharacterFormat.Bold);
			Assert.Equal(FormatEffect.On, doc.GetRange(0, 0).CharacterFormat.Bold);
		});
	}

	[Fact]
	public void Paragraph_alignment_applies_to_the_paragraphs_a_range_touches()
	{
		Run(() =>
		{
			var doc = Box("one\ntwo\nthree").Document;
			Assert.Equal(ParagraphAlignment.Left, doc.GetRange(0, 13).ParagraphFormat.Alignment);
			doc.GetRange(5, 6).ParagraphFormat.Alignment = ParagraphAlignment.Center;
			Assert.Equal(ParagraphAlignment.Center, doc.GetRange(4, 7).ParagraphFormat.Alignment);
			Assert.Equal(ParagraphAlignment.Left, doc.GetRange(0, 3).ParagraphFormat.Alignment);
			Assert.Equal(ParagraphAlignment.Undefined, doc.GetRange(0, 13).ParagraphFormat.Alignment);
			doc.GetRange(0, 13).ParagraphFormat.Alignment = ParagraphAlignment.Justify;
			Assert.Equal(ParagraphAlignment.Justify, doc.GetRange(0, 13).ParagraphFormat.Alignment);
			doc.GetRange(0, 13).ParagraphFormat.Alignment = ParagraphAlignment.Undefined;
			Assert.Equal(ParagraphAlignment.Justify, doc.GetRange(0, 13).ParagraphFormat.Alignment);
			Assert.Equal(ParagraphAlignment.Justify, doc.GetRange(13, 13).ParagraphFormat.Alignment);
		});
	}

	[Fact]
	public void Paragraph_indents_spacing_and_line_spacing_read_back()
	{
		Run(() =>
		{
			var doc = Box("one\ntwo").Document;
			var p = doc.GetRange(0, 3).ParagraphFormat;
			p.SetIndents(10f, 20f, 5f);
			Assert.Equal(10f, p.FirstLineIndent);
			Assert.Equal(20f, p.LeftIndent);
			Assert.Equal(5f, p.RightIndent);
			p.SetIndents(Undefined, 30f, Undefined);
			Assert.Equal((10f, 30f, 5f), (p.FirstLineIndent, p.LeftIndent, p.RightIndent));
			p.SpaceBefore = 4f;
			p.SpaceAfter = 6f;
			p.SetLineSpacing(LineSpacingRule.Multiple, 1.5f);
			Assert.Equal(LineSpacingRule.Multiple, p.LineSpacingRule);
			Assert.Equal(1.5f, p.LineSpacing);
			p.SetLineSpacing(LineSpacingRule.Double, 99f);
			Assert.Equal(LineSpacingRule.Double, p.LineSpacingRule);
			Assert.Equal(0f, p.LineSpacing);
			Assert.Throws<System.ArgumentOutOfRangeException>(() => p.SetLineSpacing(LineSpacingRule.Exactly, -1f));
			var second = doc.GetRange(4, 7).ParagraphFormat;
			Assert.Equal(0f, second.LeftIndent);
			Assert.Equal(0f, second.SpaceBefore);
			Assert.Equal(LineSpacingRule.Single, second.LineSpacingRule);
			Assert.Equal(6f, doc.GetRange(0, 3).ParagraphFormat.SpaceAfter);
			Assert.Equal(Undefined, doc.GetRange(0, 7).ParagraphFormat.LeftIndent);
		});
	}

	[Fact]
	public void List_properties_and_tab_stops_are_stored()
	{
		Run(() =>
		{
			var doc = Box("one\ntwo").Document;
			var p = doc.GetRange(0, 3).ParagraphFormat;
			Assert.Equal(MarkerType.None, p.ListType);
			p.ListType = MarkerType.Bullet;
			p.ListStart = 3;
			p.ListLevelIndex = 1;
			p.ListStyle = MarkerStyle.Period;
			p.ListAlignment = MarkerAlignment.Right;
			p.ListTab = 18f;
			Assert.Equal(MarkerType.Bullet, doc.GetRange(1, 2).ParagraphFormat.ListType);
			Assert.Equal((3, 1, MarkerStyle.Period, MarkerAlignment.Right, 18f),
				(p.ListStart, p.ListLevelIndex, p.ListStyle, p.ListAlignment, p.ListTab));
			Assert.Equal(MarkerType.None, doc.GetRange(4, 7).ParagraphFormat.ListType);
			p.AddTab(72f, TabAlignment.Center, TabLeader.Dots);
			p.AddTab(36f, TabAlignment.Left, TabLeader.Spaces);
			p.AddTab(72f, TabAlignment.Right, TabLeader.Dashes);
			Assert.Equal(2, p.TabCount);
			p.GetTab(0, out float position, out var align, out var leader);
			Assert.Equal((36f, TabAlignment.Left, TabLeader.Spaces), (position, align, leader));
			p.GetTab(1, out position, out align, out leader);
			Assert.Equal((72f, TabAlignment.Right, TabLeader.Dashes), (position, align, leader));
			p.DeleteTab(36f);
			Assert.Equal(1, p.TabCount);
			p.ClearAllTabs();
			Assert.Equal(0, p.TabCount);
			Assert.Throws<System.ArgumentOutOfRangeException>(() => p.GetTab(0, out _, out _, out _));
		});
	}

	[Fact]
	public void Paragraph_clones_are_detached_and_compare()
	{
		Run(() =>
		{
			var doc = Box("one\ntwo").Document;
			var p = doc.GetRange(0, 3).ParagraphFormat;
			p.Alignment = ParagraphAlignment.Right;
			p.SpaceAfter = 8f;
			p.AddTab(50f, TabAlignment.Left, TabLeader.Spaces);
			var clone = p.GetClone();
			Assert.True(p.IsEqual(clone));
			p.SpaceAfter = 9f;
			Assert.False(p.IsEqual(clone));
			Assert.Equal(8f, clone.SpaceAfter);
			var other = doc.GetRange(4, 7);
			other.ParagraphFormat = clone;
			Assert.Equal(ParagraphAlignment.Right, other.ParagraphFormat.Alignment);
			Assert.Equal(1, other.ParagraphFormat.TabCount);
			Assert.Equal(8f, other.ParagraphFormat.SpaceAfter);
			var defaults = doc.GetDefaultParagraphFormat();
			defaults.Alignment = ParagraphAlignment.Center;
			Assert.Equal(ParagraphAlignment.Right, doc.GetRange(0, 7).ParagraphFormat.Alignment);
			var fresh = Box("one\ntwo").Document;
			fresh.GetDefaultParagraphFormat().Alignment = ParagraphAlignment.Center;
			Assert.Equal(ParagraphAlignment.Center, fresh.GetRange(0, 7).ParagraphFormat.Alignment);
			Assert.Throws<System.ArgumentNullException>(() => doc.SetDefaultParagraphFormat(null!));
		});
	}

	[Fact]
	public void The_control_alignment_is_the_default_alignment()
	{
		Run(() =>
		{
			var box = Box("one");
			box.TextAlignment = Microsoft.UI.Xaml.TextAlignment.Center;
			Assert.Equal(ParagraphAlignment.Center, box.Document.GetRange(0, 3).ParagraphFormat.Alignment);
		});
	}

	static WpfC.TextBox Editor(RichEditBox box) => (WpfC.TextBox)box.Editor.Peer;

	[Fact]
	public void Character_formats_become_text_tags_on_the_GTK_text()
	{
		Run(() =>
		{
			var box = Box("Hello world");
			using var h = new LayoutHarness(box, 300, 120);
			var range = box.Document.GetRange(0, 5);
			range.CharacterFormat.Bold = FormatEffect.On;
			range.CharacterFormat.Italic = FormatEffect.On;
			range.CharacterFormat.Underline = UnderlineType.Single;
			range.CharacterFormat.Strikethrough = FormatEffect.On;
			range.CharacterFormat.Size = 20f;
			range.CharacterFormat.Name = "Courier New";
			range.CharacterFormat.ForegroundColor = Colors.Red;
			range.CharacterFormat.BackgroundColor = Colors.Yellow;
			var buffer = Editor(box).FormatView!.Buffer;
			var tag = Assert.Single(box.Tagger.Tags);
			Assert.Equal(Pango.Weight.Bold, tag.Weight);
			Assert.Equal(Pango.Style.Italic, tag.Style);
			Assert.Equal(Pango.Underline.Single, tag.Underline);
			Assert.True(tag.Strikethrough);
			Assert.Equal(15.0, tag.SizePoints);
			Assert.Equal("Courier New", tag.Family);
			Assert.Equal(1f, tag.ForegroundRgba.Red);
			Assert.Equal(0f, tag.ForegroundRgba.Green);
			Assert.Equal(1f, tag.BackgroundRgba.Green);
			Assert.True(buffer.GetIterAtOffset(0).HasTag(tag));
			Assert.True(buffer.GetIterAtOffset(4).HasTag(tag));
			Assert.False(buffer.GetIterAtOffset(5).HasTag(tag));
			Assert.False(buffer.GetIterAtOffset(8).HasTag(tag));
			range.CharacterFormat.Bold = FormatEffect.Off;
			range.CharacterFormat.Italic = FormatEffect.Off;
			Assert.Equal(Pango.Weight.Normal, Assert.Single(box.Tagger.Tags).Weight);
		});
	}

	[Fact]
	public void Superscript_scales_and_raises_and_all_default_formats_tag_the_whole_text()
	{
		Run(() =>
		{
			var box = Box("x2 and more");
			using var h = new LayoutHarness(box, 300, 120);
			box.Document.GetRange(1, 2).CharacterFormat.Superscript = FormatEffect.On;
			var tag = Assert.Single(box.Tagger.Tags);
			Assert.True(tag.Scale < 1);
			Assert.True(tag.Rise > 0);
			box.Document.GetRange(1, 2).CharacterFormat.Superscript = FormatEffect.Off;
			box.Document.GetRange(1, 2).CharacterFormat.Subscript = FormatEffect.On;
			Assert.True(Assert.Single(box.Tagger.Tags).Rise < 0);
			box.Document.GetRange(1, 2).CharacterFormat.Subscript = FormatEffect.Off;
			box.Document.GetDefaultCharacterFormat().Italic = FormatEffect.On;
			var buffer = Editor(box).FormatView!.Buffer;
			foreach (int offset in new[] { 0, 1, 10 })
				Assert.Contains(box.Tagger.Tags, t => t.Style == Pango.Style.Italic && buffer.GetIterAtOffset(offset).HasTag(t));
		});
	}

	[Fact]
	public void Tags_follow_text_edits_and_survive_replacing_the_text_of_the_box()
	{
		Run(() =>
		{
			var box = Box("Hello world");
			using var h = new LayoutHarness(box, 300, 120);
			box.Document.GetRange(6, 11).CharacterFormat.Bold = FormatEffect.On;
			box.Document.GetRange(0, 0).Text = ">> ";
			var buffer = Editor(box).FormatView!.Buffer;
			var tag = Assert.Single(box.Tagger.Tags);
			Assert.False(buffer.GetIterAtOffset(8).HasTag(tag));
			Assert.True(buffer.GetIterAtOffset(9).HasTag(tag));
			Assert.True(buffer.GetIterAtOffset(13).HasTag(tag));
			box.Editor.Text = ">> Hello world!";
			tag = Assert.Single(box.Tagger.Tags);
			Assert.True(buffer.GetIterAtOffset(9).HasTag(tag));
			Assert.False(buffer.GetIterAtOffset(3).HasTag(tag));
			box.Document.SetText(TextSetOptions.None, "plain");
			Assert.Empty(box.Tagger.Tags);
			Assert.Equal(0, buffer.TagTable.Size);
		});
	}

	[Fact]
	public void Paragraph_formats_become_justification_margins_and_spacing_tags()
	{
		Run(() =>
		{
			var box = Box("one\ntwo\nthree");
			using var h = new LayoutHarness(box, 300, 160);
			var p = box.Document.GetRange(4, 7).ParagraphFormat;
			p.Alignment = ParagraphAlignment.Center;
			p.SetIndents(8f, 20f, 12f);
			p.SpaceBefore = 5f;
			p.SpaceAfter = 6f;
			p.SetLineSpacing(LineSpacingRule.OneAndHalf, 0f);
			var buffer = Editor(box).FormatView!.Buffer;
			var tag = Assert.Single(box.Tagger.Tags);
			Assert.Equal(Gtk.Justification.Center, tag.Justification);
			Assert.Equal(20, tag.LeftMargin);
			Assert.Equal(8, tag.Indent);
			Assert.Equal(12, tag.RightMargin);
			Assert.Equal(5, tag.PixelsAboveLines);
			Assert.Equal(6, tag.PixelsBelowLines);
			Assert.Equal(1.5f, tag.LineHeight);
			Assert.False(buffer.GetIterAtOffset(2).HasTag(tag));
			Assert.True(buffer.GetIterAtOffset(5).HasTag(tag));
			Assert.False(buffer.GetIterAtOffset(9).HasTag(tag));
		});
	}

	[Fact]
	public void A_larger_size_makes_the_line_taller_in_the_layout()
	{
		Run(() =>
		{
			var box = Box("Hello");
			using var h = new LayoutHarness(box, 300, 160);
			var view = Editor(box).FormatView!;
			int Height() => view.GetIterLocation(view.Buffer.GetIterAtOffset(0)).Height;
			int before = Height();
			box.Document.GetRange(0, 5).CharacterFormat.Size = 40f;
			Assert.True(LayoutHarness.Pump(() => Height() > before * 2 - 4), "line height before " + before + " after " + Height());
		});
	}

	[Fact]
	public void Colours_and_background_are_painted_on_the_text()
	{
		Run(() =>
		{
			var box = Box("WWWWWWWWWW");
			using var h = new LayoutHarness(box, 300, 120);
			var window = h.Window.Peer.Widget;
			Assert.True(box.Editor.Peer.Widget.ComputeBounds(window, out var area), "no editor bounds");
			int Count(System.Func<(byte A, byte R, byte G, byte B), bool> match)
			{
				var pixels = WidgetPixels.Capture(window);
				int n = 0;
				for (int y = (int)area.Y; y < area.Y + area.Height; y++)
					for (int x = (int)area.X; x < area.X + area.Width && x < pixels.Width; x++)
						if (match(pixels.At(x, y)))
							n++;
				return n;
			}
			static bool Red((byte A, byte R, byte G, byte B) c) => c.R > 200 && c.G < 60 && c.B < 60;
			static bool Yellow((byte A, byte R, byte G, byte B) c) => c.R > 220 && c.G > 220 && c.B < 60;
			LayoutHarness.Pump(() => false, 100);
			int redBase = Count(Red), yellowBase = Count(Yellow);
			var f = box.Document.GetRange(0, 10).CharacterFormat;
			f.ForegroundColor = Colors.Red;
			f.BackgroundColor = Colors.Yellow;
			Assert.True(LayoutHarness.Pump(() => Count(Red) > redBase + 20 && Count(Yellow) > yellowBase + 200),
				"red " + redBase + "->" + Count(Red) + " yellow " + yellowBase + "->" + Count(Yellow));
		});
	}

	[Fact]
	public void Bold_text_draws_more_ink_than_regular_text()
	{
		Run(() =>
		{
			var box = Box("Illumination MMMMM");
			using var h = new LayoutHarness(box, 300, 120);
			var window = h.Window.Peer.Widget;
			Assert.True(box.Editor.Peer.Widget.ComputeBounds(window, out var area), "no editor bounds");
			var back = WidgetPixels.Capture(window).At((int)area.X + 4, (int)area.Y + (int)area.Height - 4);
			int Ink()
			{
				var pixels = WidgetPixels.Capture(window);
				int n = 0;
				for (int y = (int)area.Y + 2; y < area.Y + area.Height - 2; y++)
					for (int x = (int)area.X + 2; x < area.X + area.Width - 2 && x < pixels.Width; x++)
					{
						var c = pixels.At(x, y);
						if (System.Math.Abs(c.R + c.G + c.B - (back.R + back.G + back.B)) > 250)
							n++;
					}
				return n;
			}
			LayoutHarness.Pump(() => false, 200);
			int regular = Ink();
			Assert.True(regular > 0, "the text drew no dark pixels");
			box.Document.GetRange(0, 18).CharacterFormat.Bold = FormatEffect.On;
			Assert.True(LayoutHarness.Pump(() => Ink() > regular + regular / 10), "regular " + regular + " bold " + Ink());
		});
	}

	[Fact]
	public void A_single_line_editor_keeps_the_formats_without_drawing_them()
	{
		Run(() =>
		{
			var box = Box("Hello");
			box.AcceptsReturn = false;
			box.TextWrapping = Microsoft.UI.Xaml.TextWrapping.NoWrap;
			using var h = new LayoutHarness(box, 300, 120);
			Assert.Null(Editor(box).FormatView);
			box.Document.GetRange(0, 5).CharacterFormat.Bold = FormatEffect.On;
			Assert.Equal(FormatEffect.On, box.Document.GetRange(0, 5).CharacterFormat.Bold);
			Assert.Empty(box.Tagger.Tags);
		});
	}

	[Fact]
	public void Formats_set_before_the_editor_has_a_widget_are_drawn_when_it_is_created()
	{
		Run(() =>
		{
			var box = Box("Hello world");
			box.Document.GetRange(0, 5).CharacterFormat.Bold = FormatEffect.On;
			Assert.Empty(box.Tagger.Tags);
			using var h = new LayoutHarness(box, 300, 120);
			var tag = Assert.Single(box.Tagger.Tags);
			Assert.True(Editor(box).FormatView!.Buffer.GetIterAtOffset(2).HasTag(tag));
		});
	}

	[Fact]
	public void Adding_and_deleting_tabs_keeps_one_paragraph_tag()
	{
		Run(() =>
		{
			var box = Box("one\ntwo two two\nthree");
			using var h = new LayoutHarness(box, 300, 120);
			var para = box.Document.GetRange(4, 5).ParagraphFormat;
			para.Alignment = ParagraphAlignment.Center;
			Assert.Single(box.Tagger.Tags);
			para.AddTab(36f, TabAlignment.Left, TabLeader.Spaces);
			Assert.Single(box.Tagger.Tags);
			para.DeleteTab(500f);
			Assert.Single(box.Tagger.Tags);
		});
	}

	[Fact]
	public void Merging_paragraphs_leaves_one_format_that_a_later_split_keeps()
	{
		Run(() =>
		{
			var doc = Box("A\nB").Document;
			doc.GetRange(2, 3).ParagraphFormat.Alignment = ParagraphAlignment.Center;
			doc.GetRange(1, 2).Text = string.Empty;
			Assert.Equal(ParagraphAlignment.Left, doc.GetRange(0, 2).ParagraphFormat.Alignment);
			doc.GetRange(1, 1).Text = "\r";
			Assert.Equal(ParagraphAlignment.Left, doc.GetRange(2, 3).ParagraphFormat.Alignment);
		});
	}

	[Fact]
	public void Superscript_rise_follows_the_font_size_of_the_control()
	{
		Run(() =>
		{
			double Rise(double fontSize)
			{
				var box = Box("x2 and more");
				box.FontSize = fontSize;
				using var h = new LayoutHarness(box, 300, 120);
				box.Document.GetRange(1, 2).CharacterFormat.Superscript = FormatEffect.On;
				return Assert.Single(box.Tagger.Tags).Rise;
			}
			Assert.True(Rise(28) > Rise(14));
		});
	}
}
