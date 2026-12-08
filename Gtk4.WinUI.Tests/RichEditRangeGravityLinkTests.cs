using System;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Gravity, Link and FormattedText of <see cref="RichEditTextRange"/>.</summary>
public class RichEditRangeGravityLinkTests : GtkTestBase
{
	static RichEditBox Box(string text)
	{
		var box = new RichEditBox();
		box.Document.SetText(TextSetOptions.None, text);
		return box;
	}

	[Fact]
	public void Gravity_defaults_to_UIBehavior_and_is_kept_by_the_range_and_its_clone()
	{
		Run(() =>
		{
			var range = Box("Hello").Document.GetRange(1, 1);
			Assert.Equal(RangeGravity.UIBehavior, range.Gravity);
			range.Gravity = RangeGravity.Forward;
			Assert.Equal(RangeGravity.Forward, range.Gravity);
			Assert.Equal(RangeGravity.Forward, range.GetClone().Gravity);
		});
	}

	[Theory]
	[InlineData(RangeGravity.UIBehavior, 700)]
	[InlineData(RangeGravity.Backward, 700)]
	[InlineData(RangeGravity.Outward, 700)]
	[InlineData(RangeGravity.Forward, 400)]
	[InlineData(RangeGravity.Inward, 400)]
	public void An_insertion_point_between_two_runs_reads_the_run_the_gravity_picks(RangeGravity gravity, int weight)
	{
		Run(() =>
		{
			var doc = Box("BoldPlain").Document;
			doc.GetRange(0, 4).CharacterFormat.Weight = 700;
			var point = doc.GetRange(4, 4);
			point.Gravity = gravity;
			Assert.Equal(weight, point.CharacterFormat.Weight);
		});
	}

	[Fact]
	public void Gravity_does_not_change_what_a_range_with_text_reports()
	{
		Run(() =>
		{
			var doc = Box("BoldPlain").Document;
			doc.GetRange(0, 4).CharacterFormat.Weight = 700;
			var range = doc.GetRange(0, 4);
			range.Gravity = RangeGravity.Forward;
			Assert.Equal(700, range.CharacterFormat.Weight);
		});
	}

	[Fact]
	public void Link_is_stored_per_character_and_read_back_for_a_uniform_range()
	{
		Run(() =>
		{
			var doc = Box("see the docs here").Document;
			var docs = doc.GetRange(8, 12);
			Assert.Equal(string.Empty, docs.Link);
			docs.Link = "\"https://example.com\"";
			Assert.Equal("\"https://example.com\"", docs.Link);
			Assert.Equal("\"https://example.com\"", doc.GetRange(9, 11).Link);
			// A range that mixes text with and without a link has none.
			Assert.Equal(string.Empty, doc.GetRange(0, 12).Link);
			Assert.Equal(string.Empty, doc.GetRange(0, 4).Link);
			docs.Link = string.Empty;
			Assert.Equal(string.Empty, docs.Link);
		});
	}

	[Fact]
	public void Link_on_an_insertion_point_changes_nothing()
	{
		Run(() =>
		{
			var doc = Box("abc").Document;
			var point = doc.GetRange(1, 1);
			point.Link = "\"x\"";
			Assert.Equal(string.Empty, point.Link);
			Assert.Equal(string.Empty, doc.GetRange(0, 3).Link);
		});
	}

	[Fact]
	public void A_link_follows_edits_of_the_text_around_it()
	{
		Run(() =>
		{
			var doc = Box("see docs").Document;
			doc.GetRange(4, 8).Link = "\"u\"";
			doc.GetRange(0, 0).Text = ">> ";
			Assert.Equal("\"u\"", doc.GetRange(7, 11).Link);
			Assert.Equal(string.Empty, doc.GetRange(0, 7).Link);
		});
	}

	[Fact]
	public void A_link_is_drawn_underlined_in_the_hyperlink_colour()
	{
		Run(() =>
		{
			var box = Box("see docs");
			using var h = new LayoutHarness(box, 300, 120);
			box.Document.GetRange(4, 8).Link = "\"u\"";
			var tag = Assert.Single(box.Tagger.Tags);
			Assert.Equal(Pango.Underline.Single, tag.Underline);
			Assert.True(tag.ForegroundRgba.Blue > tag.ForegroundRgba.Red);
		});
	}

	[Fact]
	public void A_link_keeps_the_underline_and_colour_the_app_gave_it()
	{
		Run(() =>
		{
			var box = Box("see docs");
			using var h = new LayoutHarness(box, 300, 120);
			var range = box.Document.GetRange(4, 8);
			range.Link = "\"u\"";
			range.CharacterFormat.Underline = UnderlineType.Double;
			range.CharacterFormat.ForegroundColor = Colors.Red;
			var tag = Assert.Single(box.Tagger.Tags);
			Assert.Equal(Pango.Underline.Double, tag.Underline);
			Assert.Equal(1f, tag.ForegroundRgba.Red);
		});
	}

	[Fact]
	public void FormattedText_is_a_copy_of_the_text_and_formats_in_a_story_of_its_own()
	{
		Run(() =>
		{
			var doc = Box("one two three").Document;
			doc.GetRange(4, 7).CharacterFormat.Weight = 700;
			var copy = doc.GetRange(4, 13).FormattedText;
			Assert.Equal("two three", copy.Text);
			Assert.Equal(9, copy.StoryLength);
			var two = doc.GetRange(4, 7).FormattedText;
			Assert.Equal(700, two.CharacterFormat.Weight);
			// The copy is detached: editing it leaves the document alone.
			copy.Text = "x";
			Assert.Equal("one two three", doc.GetRange(0, 13).Text);
			Assert.False(copy.InStory(doc.GetRange(0, 1)));
		});
	}

	[Fact]
	public void Setting_FormattedText_inserts_the_text_with_its_formats()
	{
		Run(() =>
		{
			var doc = Box("plain and bold").Document;
			doc.GetRange(10, 14).CharacterFormat.Weight = 700;
			var bold = doc.GetRange(10, 14).FormattedText;
			var target = doc.GetRange(0, 5);
			target.FormattedText = bold;
			Assert.Equal("bold and bold", doc.GetRange(0, 13).Text);
			Assert.Equal(700, doc.GetRange(0, 4).CharacterFormat.Weight);
			Assert.Equal(400, doc.GetRange(4, 9).CharacterFormat.Weight);
			Assert.Throws<ArgumentNullException>(() => target.FormattedText = null!);
		});
	}

	[Fact]
	public void FormattedText_carries_a_link()
	{
		Run(() =>
		{
			var doc = Box("a link b").Document;
			doc.GetRange(2, 6).Link = "\"u\"";
			var copy = doc.GetRange(2, 6).FormattedText;
			Assert.Equal("\"u\"", copy.Link);
			doc.GetRange(7, 8).FormattedText = copy;
			Assert.Equal("a link link", doc.GetRange(0, 11).Text);
			Assert.Equal("\"u\"", doc.GetRange(7, 11).Link);
		});
	}
}
