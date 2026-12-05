using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;
using WpfD = System.Windows.Documents;
using WpfC = System.Windows.Controls;
using WpfM = System.Windows.Media;

namespace Gtk4.WinUI.Tests;

/// <summary>RichTextBlock.TextHighlighters and DataTemplate extension instances.</summary>
public class TextHighlighterAndTemplateTests : GtkTestBase
{
	static RichTextBlock Block(params string[] paragraphs)
	{
		var block = new RichTextBlock();
		foreach (var text in paragraphs)
		{
			var p = new Paragraph();
			p.Inlines.Add(new Run { Text = text });
			block.Blocks.Add(p);
		}
		return block;
	}

	static IEnumerable<WpfD.Run> Runs(WpfC.TextBlock peer)
	{
		IEnumerable<WpfD.Run> Walk(IEnumerable<WpfD.Inline> inlines)
		{
			foreach (var inline in inlines)
			{
				if (inline is WpfD.Run run) yield return run;
				else if (inline is WpfD.Span span)
					foreach (var r in Walk(span.Inlines)) yield return r;
			}
		}
		return Walk(peer.Inlines);
	}

	static List<(string Text, bool Highlighted)> Parts(RichTextBlock block) =>
		Runs((WpfC.TextBlock)block.Peer).Select(r => (r.Text, r.Background != null)).ToList();

	[Fact]
	public void A_range_paints_a_background_behind_only_its_characters()
	{
		Run(() =>
		{
			var block = Block("Hello brave world");
			var highlighter = new TextHighlighter { Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 0)) };
			highlighter.Ranges.Add(new TextRange(6, 5));
			block.TextHighlighters.Add(highlighter);
			Assert.Equal(new[] { ("Hello ", false), ("brave", true), (" world", false) }, Parts(block));
		});
	}

	[Fact]
	public void Indexes_continue_across_paragraphs_and_the_last_overlapping_highlighter_wins()
	{
		Run(() =>
		{
			var block = Block("abc", "def");
			var yellow = new SolidColorBrush(Color.FromArgb(255, 255, 255, 0));
			var red = new SolidColorBrush(Color.FromArgb(255, 255, 0, 0));
			var first = new TextHighlighter { Background = yellow };
			first.Ranges.Add(new TextRange(2, 4));
			var second = new TextHighlighter { Background = red };
			second.Ranges.Add(new TextRange(4, 1));
			block.TextHighlighters.Add(first);
			block.TextHighlighters.Add(second);
			var runs = Runs((WpfC.TextBlock)block.Peer).ToList();
			Assert.Equal(new[] { "ab", "c", "d", "e", "f" }, runs.Select(r => r.Text));
			Assert.Equal(new[] { false, true, true, true, false }, runs.Select(r => r.Background != null));
			Assert.Equal(255, ((WpfM.SolidColorBrush)runs.Single(r => r.Text == "d").Background!).Color.R);
			Assert.Equal(0, ((WpfM.SolidColorBrush)runs.Single(r => r.Text == "d").Background!).Color.G);
			Assert.Equal(255, ((WpfM.SolidColorBrush)runs.Single(r => r.Text == "e").Background!).Color.G);
		});
	}

	[Fact]
	public void Changing_ranges_or_removing_a_highlighter_repaints()
	{
		Run(() =>
		{
			var block = Block("abcdef");
			var highlighter = new TextHighlighter { Background = new SolidColorBrush(Color.FromArgb(255, 1, 2, 3)) };
			block.TextHighlighters.Add(highlighter);
			Assert.DoesNotContain(Parts(block), p => p.Highlighted);
			highlighter.Ranges.Add(new TextRange(0, 3));
			Assert.Equal(new[] { ("abc", true), ("def", false) }, Parts(block));
			highlighter.Ranges[0] = new TextRange(3, 3);
			Assert.Equal(new[] { ("abc", false), ("def", true) }, Parts(block));
			block.TextHighlighters.Remove(highlighter);
			Assert.DoesNotContain(Parts(block), p => p.Highlighted);
		});
	}

	[Fact]
	public void TextRange_compares_by_value_and_a_range_past_the_end_is_clipped()
	{
		Run(() =>
		{
			Assert.Equal(new TextRange(1, 2), new TextRange(1, 2));
			Assert.NotEqual(new TextRange(1, 2), new TextRange(1, 3));
			var block = Block("abc");
			var highlighter = new TextHighlighter { Background = new SolidColorBrush(Color.FromArgb(255, 1, 2, 3)) };
			highlighter.Ranges.Add(new TextRange(1, 50));
			block.TextHighlighters.Add(highlighter);
			Assert.Equal(new[] { ("a", false), ("bc", true) }, Parts(block));
		});
	}

	sealed class Extension : IDataTemplateExtension
	{
		public int Resets;

		public void ResetTemplate() => Resets++;

		public bool ProcessBinding(uint phase) => false;

		public int ProcessBindings(ContainerContentChangingEventArgs arg) => 0;
	}

	[Fact]
	public void SetExtensionInstance_stores_the_extension_on_the_element()
	{
		Run(() =>
		{
			var root = new Border();
			Assert.Null(DataTemplate.GetExtensionInstance(root));
			var extension = new Extension();
			DataTemplate.SetExtensionInstance(root, extension);
			Assert.Same(extension, DataTemplate.GetExtensionInstance(root));
			Assert.NotNull(DataTemplate.ExtensionInstanceProperty);
			Assert.Throws<System.ArgumentNullException>(() => DataTemplate.GetExtensionInstance(null!));
		});
	}
}
