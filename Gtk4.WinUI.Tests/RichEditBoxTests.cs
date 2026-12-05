using System.Collections.Generic;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class RichEditBoxTests : GtkTestBase
{
	[Fact]
	public void Defaults_match_the_real_control()
	{
		Run(() =>
		{
			var r = new RichEditBox();
			Assert.True(r.AcceptsReturn);
			Assert.Equal(TextWrapping.Wrap, r.TextWrapping);
			Assert.False(r.IsReadOnly);
			Assert.True(r.IsSpellCheckEnabled);
			Assert.Equal(0, r.MaxLength);
			Assert.Same(r.Document, r.TextDocument);
			r.Document.GetText(TextGetOptions.None, out var text);
			Assert.Equal(string.Empty, text);
		});
	}

	[Fact]
	public void SetText_and_GetText_round_trip_with_CR_paragraphs_and_no_final_mark()
	{
		Run(() =>
		{
			var r = new RichEditBox();
			r.Document.SetText(TextSetOptions.None, "one\r\ntwo\nthree");
			Assert.Equal("one\ntwo\nthree", r.Editor.Text);
			r.Document.GetText(TextGetOptions.None, out var text);
			Assert.Equal("one\rtwo\rthree", text);
			r.Document.GetText(TextGetOptions.UseLf, out text);
			Assert.Equal("one\ntwo\nthree", text);
			r.Document.GetText(TextGetOptions.UseCrlf, out text);
			Assert.Equal("one\r\ntwo\r\nthree", text);
			r.Document.GetText(TextGetOptions.AllowFinalEop, out text);
			Assert.Equal("one\rtwo\rthree\r", text);
			r.Document.GetText(TextGetOptions.AdjustCrlf, out text);
			Assert.Equal("one\rtwo\rthree", text);
		});
	}

	[Fact]
	public void Rtf_hex_escapes_decode_to_characters_and_the_fallback_of_a_unicode_escape_is_skipped()
	{
		Run(() =>
		{
			var r = new RichEditBox();
			r.Document.SetText(TextSetOptions.FormatRtf, @"{\rtf1\ansi caf\'e9 \u8364\'80!}");
			Assert.Equal("caf\u00e9 \u20ac!", r.Editor.Text);
		});
	}

	[Fact]
	public void Text_typed_into_the_editor_is_read_back_and_TextChanged_is_raised()
	{
		Run(() =>
		{
			var r = new RichEditBox();
			int changed = 0;
			r.TextChanged += (s, e) => { changed++; Assert.Same(r, s); };
			r.Editor.Text = "hello";
			r.Document.GetText(TextGetOptions.None, out var text);
			Assert.Equal("hello", text);
			Assert.True(changed >= 1);
			int before = changed;
			r.Document.SetText(TextSetOptions.None, "again");
			Assert.True(changed > before);
		});
	}

		[Fact]
	public void Rtf_is_written_and_read_as_plain_paragraphs()
	{
		Run(() =>
		{
			var r = new RichEditBox();
			r.Document.SetText(TextSetOptions.None, "a {b} \\ c\nline 2 \u00e9");
			r.Document.GetText(TextGetOptions.FormatRtf, out var rtf);
			Assert.StartsWith(@"{\rtf1", rtf);
			Assert.Contains(@"\par", rtf);
			Assert.Contains(@"\{b\}", rtf);
			Assert.Contains(@"\u233?", rtf);
			var other = new RichEditBox();
			other.Document.SetText(TextSetOptions.FormatRtf, rtf);
			Assert.Equal("a {b} \\ c\nline 2 \u00e9", other.Editor.Text);

			other.Document.SetText(
				TextSetOptions.FormatRtf, @"{\rtf1\ansi{\fonttbl{\f0 Arial;}}\f0\b Hello\b0  world\par second}");
			Assert.Equal("Hello world\nsecond", other.Editor.Text);
		});
	}

	[Fact]
	public void SaveToStream_and_LoadFromStream_move_the_text_through_a_stream()
	{
		Run(() =>
		{
			var r = new RichEditBox();
			r.Document.BeginUndoGroup();
			r.Document.SetText(TextSetOptions.None, "one\ntwo é");
			r.Document.EndUndoGroup();
			using var stream = new global::Windows.Storage.Streams.InMemoryRandomAccessStream();
			r.Document.SaveToStream(TextGetOptions.UseLf, stream);
			Assert.True(stream.Size > 0);
			stream.Seek(0);
			var other = new RichEditBox();
			other.Document.LoadFromStream(TextSetOptions.None, stream);
			Assert.Equal("one\ntwo é", other.Editor.Text);
			Assert.Throws<System.ArgumentNullException>(() => other.Document.LoadFromStream(TextSetOptions.None, null!));
		});
	}

	[Fact]
	public void SelectionFlyout_is_stored()
	{
		Run(() =>
		{
			var r = new RichEditBox();
			Assert.Null(r.SelectionFlyout);
			var flyout = new Flyout();
			r.SelectionFlyout = flyout;
			Assert.Same(flyout, r.SelectionFlyout);
		});
	}

	[Fact]
	public void The_properties_reach_the_editor_and_the_header_shows_above_it()
	{
		Run(() =>
		{
			var r = new RichEditBox
			{
				IsReadOnly = true, MaxLength = 12, PlaceholderText = "type", AcceptsReturn = false,
				TextWrapping = TextWrapping.NoWrap, TextAlignment = TextAlignment.Center, Header = "Notes",
			};
			Assert.True(r.Editor.IsReadOnly);
			Assert.Equal(12, r.Editor.MaxLength);
			Assert.Equal("type", r.Editor.PlaceholderText);
			Assert.False(r.Editor.AcceptsReturn);
			Assert.Equal(TextWrapping.NoWrap, r.Editor.TextWrapping);
			Assert.Equal(TextAlignment.Center, r.Editor.TextAlignment);
			using var h = new LayoutHarness(r, 300, 200);
			Assert.True(h.Allocation(r.Editor).Y > 10, "the editor sits below the header");
		});
	}
}
