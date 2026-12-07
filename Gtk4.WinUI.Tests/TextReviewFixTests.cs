using System;
using System.Collections.Generic;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfD = System.Windows.Documents;

namespace Gtk4.WinUI.Tests;

/// <summary>Highlighter parts that keep the font of the block, character rectangles, ChangeCase, spacing and XamlRoot.</summary>
public class TextReviewFixTests : GtkTestBase
{
	static Window Show(UIElement content)
	{
		var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
		panel.Children.Add(content);
		var window = new Window { NoActivate = true, Content = panel };
		window.Activate();
		Assert.True(Pump(() => content.Peer.Widget.IsMapped && content.Peer.Widget.Width > 0), "not laid out");
		TextSettle.Until(() => (content.Peer.Widget.Width, content.Peer.Widget.Height));
		return window;
	}

	static IEnumerable<WpfD.Run> Runs(WpfD.InlineCollection inlines)
	{
		foreach (var inline in inlines)
		{
			if (inline is WpfD.Run run)
				yield return run;
			else if (inline is WpfD.Span span)
				foreach (var inner in Runs(span.Inlines))
					yield return inner;
		}
	}

	static TextHighlighter Highlighter(int start, int length)
	{
		var highlighter = new TextHighlighter
		{
			Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 255, 0, 0)),
		};
		highlighter.Ranges.Add(new Microsoft.UI.Xaml.Documents.TextRange(start, length));
		return highlighter;
	}

	static void AssertPartsInherit(WpfC.TextBlock peer)
	{
		var parts = new List<WpfD.Run>(Runs(peer.Inlines));
		Assert.True(parts.Count >= 2, "the text was not split");
		foreach (var part in parts)
		{
			Assert.Equal(Wpf.DependencyProperty.UnsetValue, part.ReadLocalValue(WpfD.TextElement.FontSizeProperty));
			Assert.Equal(Wpf.DependencyProperty.UnsetValue, part.ReadLocalValue(WpfD.TextElement.ForegroundProperty));
			Assert.Equal(Wpf.DependencyProperty.UnsetValue, part.ReadLocalValue(WpfD.TextElement.FontFamilyProperty));
		}
	}

	[Fact]
	public void A_partial_highlighter_keeps_the_font_size_of_a_TextBlock()
	{
		Run(() =>
		{
			var plain = new TextBlock { Text = "hello world", FontSize = 40 };
			var window = Show(plain);
			double height = plain.ActualHeight;
			window.Close();

			var block = new TextBlock { Text = "hello world", FontSize = 40 };
			block.TextHighlighters.Add(Highlighter(0, 5));
			window = Show(block);
			Assert.Equal(height, block.ActualHeight, 1);
			AssertPartsInherit((WpfC.TextBlock)block.Peer);
			window.Close();
		});
	}

	[Fact]
	public void A_partial_highlighter_keeps_the_font_size_of_a_RichTextBlock()
	{
		Run(() =>
		{
			static RichTextBlock Make()
			{
				var block = new RichTextBlock { FontSize = 40 };
				var paragraph = new Paragraph();
				paragraph.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "hello world" });
				block.Blocks.Add(paragraph);
				return block;
			}

			var plain = Make();
			var window = Show(plain);
			double height = plain.ActualHeight;
			window.Close();

			var block = Make();
			block.TextHighlighters.Add(Highlighter(0, 5));
			window = Show(block);
			Assert.Equal(height, block.ActualHeight, 1);
			AssertPartsInherit((WpfC.TextBlock)block.Peer);
			window.Close();
		});
	}

	[Theory]
	[InlineData(TextAlignment.Right)]
	[InlineData(TextAlignment.Center)]
	public void GetRectFromCharacterIndex_follows_the_alignment_of_a_single_line_box(TextAlignment alignment)
	{
		Run(() =>
		{
			var box = new TextBox { Text = "abc", Width = 300, TextAlignment = alignment };
			var window = Show(box);
			Assert.True(Pump(() => box.GetRectFromCharacterIndex(0, false).X > 20), "the text is drawn at the left");
			var first = box.GetRectFromCharacterIndex(0, false);
			var end = box.GetRectFromCharacterIndex(3, false);
			double lower = alignment == TextAlignment.Right ? 200 : 80;
			Assert.InRange(first.X, lower, 290);
			Assert.True(end.X > first.X);
			Assert.True(end.X <= box.ActualWidth);
			window.Close();
		});
	}

	[Fact]
	public void GetRectFromCharacterIndex_stays_in_the_box_when_the_text_is_scrolled()
	{
		Run(() =>
		{
			var box = new TextBox { Text = new string('W', 60), Width = 120 };
			var window = Show(box);
			((WpfC.TextBox)box.Peer).CaretIndex = 60;
			TextSettle.Until(() => box.GetRectFromCharacterIndex(60, false).X);
			var end = box.GetRectFromCharacterIndex(60, false);
			Assert.InRange(end.X, 0, box.ActualWidth);
			var start = box.GetRectFromCharacterIndex(0, false);
			Assert.True(start.X < 0, "the start of the text is scrolled out of the box");
			window.Close();
		});
	}

	static RichEditBox Rich(string text)
	{
		var box = new RichEditBox { Width = 300 };
		box.Document.SetText(TextSetOptions.None, text);
		return box;
	}

	[Fact]
	public void ChangeCase_maps_the_range_keeps_the_formats_and_is_one_undo_step()
	{
		Run(() =>
		{
			var box = Rich("Hello World");
			var window = new Window { NoActivate = true, Content = box };
			window.Activate();
			Assert.True(Pump(() => box.Editor.Peer.Widget.IsMapped && box.Editor.Peer.Widget.Width > 0));
			var range = box.Document.GetRange(0, 5);
			range.CharacterFormat.Bold = FormatEffect.On;
			range.ChangeCase(LetterCase.Upper);
			Assert.Equal("HELLO World", Text(box));
			Assert.Equal(FormatEffect.On, box.Document.GetRange(0, 5).CharacterFormat.Bold);
			Assert.Equal(0, range.StartPosition);
			Assert.Equal(5, range.EndPosition);
			box.Document.GetRange(0, 11).ChangeCase(LetterCase.Lower);
			Assert.Equal("hello world", Text(box));
			box.Document.Undo();
			Assert.Equal("HELLO World", Text(box));
			window.Close();
		});
	}

	static string Text(RichEditBox box)
	{
		box.Document.GetText(TextGetOptions.None, out string text);
		return text.TrimEnd('\r', '\n');
	}

	[Fact]
	public void ChangeCase_of_an_empty_range_changes_nothing()
	{
		Run(() =>
		{
			var box = Rich("Hello");
			box.Document.GetRange(2, 2).ChangeCase(LetterCase.Upper);
			Assert.Equal("Hello", Text(box));
		});
	}

	[Fact]
	public void The_spacing_of_an_inline_follows_a_later_change_of_the_font_size()
	{
		Run(() =>
		{
			var block = new TextBlock { FontSize = 20 };
			block.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = "abc", CharacterSpacing = 500 });
			var window = Show(block);
			string Extras() => Assert.Single(Runs(((WpfC.TextBlock)block.Peer).Inlines)).PangoSpanExtras;
			Assert.Equal("letter_spacing='10240'", Extras());
			block.FontSize = 40;
			Assert.Equal("letter_spacing='20480'", Extras());
			window.Close();
		});
	}


	[Fact]
	public void A_highlighted_part_carries_the_brush_and_the_other_parts_do_not()
	{
		Run(() =>
		{
			var block = new TextBlock { Text = "hello world" };
			block.TextHighlighters.Add(Highlighter(0, 5));
			var window = Show(block);
			var parts = new List<WpfD.Run>(Runs(((WpfC.TextBlock)block.Peer).Inlines));
			Assert.Equal(2, parts.Count);
			Assert.Equal("hello", parts[0].Text);
			Assert.NotNull(parts[0].Background);
			Assert.Null(parts[1].Background);
			window.Close();
		});
	}

	[Fact]
	public void BaselineOffset_is_positive_and_grows_with_the_font_size()
	{
		Run(() =>
		{
			var small = new TextBlock { Text = "hello", FontSize = 14 };
			var large = new TextBlock { Text = "hello", FontSize = 40 };
			var panel = new StackPanel();
			panel.Children.Add(small);
			panel.Children.Add(large);
			var window = Show(panel);
			Assert.True(small.BaselineOffset > 0);
			Assert.True(large.BaselineOffset > small.BaselineOffset * 2);
			window.Close();
		});
	}

	[Fact]
	public void PasswordBox_SelectAll_selects_the_characters_in_the_widget()
	{
		Run(() =>
		{
			var box = new PasswordBox { Password = "secret", Width = 200 };
			var window = Show(box);
			box.SelectAll();
			var entry = (Gtk.PasswordEntry)typeof(WpfC.PasswordBox)
				.GetField("_entry", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
				.GetValue(box.Peer)!;
			Assert.True(entry.GetSelectionBounds(out int start, out int end));
			Assert.Equal((0, 6), (start, end));
			window.Close();
		});
	}
	[Fact]
	public void TextElement_XamlRoot_can_be_set_and_TextHighlighterBase_is_a_DependencyObject()
	{
		Run(() =>
		{
			var run = new Microsoft.UI.Xaml.Documents.Run();
			Assert.Null(run.XamlRoot);
			Assert.True(typeof(DependencyObject).IsAssignableFrom(typeof(TextHighlighterBase)));
			Assert.Empty(typeof(TextHighlighterBase).GetConstructors());
		});
	}
}
