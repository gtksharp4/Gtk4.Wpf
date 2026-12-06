using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Xunit;
using WpfC = System.Windows.Controls;
using WpfD = System.Windows.Documents;

namespace Gtk4.WinUI.Tests;

/// <summary>The Typography attached properties: they reach the Pango markup of the peer as OpenType features.</summary>
public class TypographyTests : GtkTestBase
{
	static string Markup(UIElement element) => ((WpfC.TextBlock)element.Peer).BuildMarkup();

	static TextBlock Text(string text) => new TextBlock { Text = text };

	[Fact]
	public void Values_set_on_a_TextBlock_become_font_features_of_its_text()
	{
		Run(() =>
		{
			var block = Text("Hello 123");
			Typography.SetCapitals(block, FontCapitals.SmallCaps);
			Typography.SetNumeralStyle(block, FontNumeralStyle.OldStyle);
			Typography.SetStylisticSet3(block, true);
			Typography.SetKerning(block, false);
			string markup = Markup(block);
			Assert.StartsWith("<span font_features='", markup);
			foreach (var tag in new[] { "smcp=1", "onum=1", "ss03=1", "kern=0" })
				Assert.Contains(tag, markup);
			Assert.Contains("Hello 123", markup);
		});
	}

	[Fact]
	public void Clearing_the_values_removes_the_features_again()
	{
		Run(() =>
		{
			var block = Text("Hello");
			Typography.SetFraction(block, FontFraction.Slashed);
			Assert.Contains("frac=1", Markup(block));
			block.ClearValue(Typography.FractionProperty);
			Assert.DoesNotContain("font_features", Markup(block));
			Typography.SetFraction(block, FontFraction.Stacked);
			Assert.Contains("afrc=1", Markup(block));
			Typography.SetFraction(block, FontFraction.Normal);
			Assert.DoesNotContain("afrc", Markup(block));
		});
	}

	[Fact]
	public void The_defaults_are_those_of_WinUI()
	{
		Run(() =>
		{
			var block = Text("x");
			Assert.Equal(FontCapitals.Normal, Typography.GetCapitals(block));
			Assert.True(Typography.GetStandardLigatures(block));
			Assert.True(Typography.GetContextualLigatures(block));
			Assert.True(Typography.GetContextualAlternates(block));
			Assert.True(Typography.GetKerning(block));
			Assert.False(Typography.GetDiscretionaryLigatures(block));
			Assert.False(Typography.GetSlashedZero(block));
			Assert.Equal(0, Typography.GetStylisticAlternates(block));
			Assert.DoesNotContain("font_features", Markup(block));
		});
	}

	[Fact]
	public void A_value_set_on_a_Run_only_covers_that_run()
	{
		Run(() =>
		{
			var block = new TextBlock();
			block.Inlines.Add(new Run { Text = "a " });
			var fraction = new Run { Text = "1/2" };
			Typography.SetFraction(fraction, FontFraction.Slashed);
			block.Inlines.Add(fraction);
			block.Inlines.Add(new Run { Text = " b" });
			string markup = Markup(block);
			Assert.Contains("<span font_features='frac=1'>1/2</span>", markup);
			Assert.DoesNotContain("font_features='frac=1'>a", markup);

			// A later change of the run is picked up.
			Typography.SetFraction(fraction, FontFraction.Normal);
			Assert.DoesNotContain("frac=1", Markup(block));
		});
	}

	[Fact]
	public void A_single_Run_with_a_value_is_not_drawn_as_plain_text()
	{
		Run(() =>
		{
			var block = new TextBlock();
			var run = new Run { Text = "Ab" };
			Typography.SetCapitals(run, FontCapitals.Titling);
			block.Inlines.Add(run);
			Assert.Contains("titl=1", Markup(block));
		});
	}

	[Fact]
	public void A_RichTextBlock_and_its_paragraphs_take_the_values()
	{
		Run(() =>
		{
			var rich = new RichTextBlock();
			var paragraph = new Paragraph();
			paragraph.Inlines.Add(new Run { Text = "one" });
			rich.Blocks.Add(paragraph);
			Typography.SetSlashedZero(rich, true);
			Assert.Contains("zero=1", Markup(rich));
			Typography.SetVariants(paragraph, FontVariants.Superscript);
			string markup = Markup(rich);
			Assert.Contains("sups=1", markup);
			Assert.Contains("zero=1", markup);
		});
	}

	[Fact]
	public void The_enum_members_map_by_name_onto_the_engine()
	{
		Run(() =>
		{
			var block = Text("x");
			var peer = (WpfC.TextBlock)block.Peer;
			foreach (var v in Enum.GetValues<FontEastAsianLanguage>())
			{
				Typography.SetEastAsianLanguage(block, v);
				Assert.Equal(v.ToString(), WpfD.Typography.GetEastAsianLanguage(peer).ToString());
			}
			foreach (var v in Enum.GetValues<FontEastAsianWidths>())
			{
				Typography.SetEastAsianWidths(block, v);
				Assert.Equal(v.ToString(), WpfD.Typography.GetEastAsianWidths(peer).ToString());
			}
			foreach (var v in Enum.GetValues<FontCapitals>())
			{
				Typography.SetCapitals(block, v);
				Assert.Equal(v.ToString(), WpfD.Typography.GetCapitals(peer).ToString());
			}
			foreach (var v in Enum.GetValues<FontNumeralAlignment>())
			{
				Typography.SetNumeralAlignment(block, v);
				Assert.Equal(v.ToString(), WpfD.Typography.GetNumeralAlignment(peer).ToString());
			}
			foreach (var v in Enum.GetValues<FontVariants>())
			{
				Typography.SetVariants(block, v);
				Assert.Equal(v.ToString(), WpfD.Typography.GetVariants(peer).ToString());
			}
			Typography.SetEastAsianLanguage(block, FontEastAsianLanguage.Jis78);
			Typography.SetEastAsianWidths(block, FontEastAsianWidths.Half);
			Typography.SetNumeralAlignment(block, FontNumeralAlignment.Tabular);
			string markup = Markup(block);
			Assert.Contains("jp78=1", markup);
			Assert.Contains("tnum=1", markup);
		});
	}

	[Fact]
	public void The_integer_features_and_all_stylistic_sets_reach_the_markup()
	{
		Run(() =>
		{
			var block = Text("x");
			Typography.SetStylisticAlternates(block, 2);
			Typography.SetStandardSwashes(block, 1);
			for (int i = 1; i <= 20; i++)
				typeof(Typography).GetMethod("SetStylisticSet" + i)!.Invoke(null, new object[] { block, true });
			string markup = Markup(block);
			Assert.Contains("salt=2", markup);
			Assert.Contains("swsh=1", markup);
			for (int i = 1; i <= 20; i++)
				Assert.Contains("ss" + i.ToString("00") + "=1", markup);
		});
	}

	[Fact]
	public void The_text_is_laid_out_with_the_features_in_a_real_window()
	{
		Run(() =>
		{
			var block = Text("Typography 0123");
			Typography.SetNumeralAlignment(block, FontNumeralAlignment.Tabular);
			Typography.SetCapitals(block, FontCapitals.SmallCaps);
			using var harness = new LayoutHarness(block, 240, 40);
			var peer = (WpfC.TextBlock)block.Peer;
			var label = (Gtk.Label)peer.Widget;
			Assert.True(label.IsMapped);
			Assert.True(peer.ActualWidth > 0);
			Assert.True(label.UseMarkup);
			string markup = Markup(block);
			Assert.Equal("Typography 0123", label.Text);
			Assert.Contains("tnum=1", markup);
			Assert.Contains("smcp=1", markup);
		});
	}

	[Fact]
	public void A_value_set_to_the_default_on_a_run_cancels_the_value_of_its_block()
	{
		Run(() =>
		{
			var block = Text(string.Empty);
			Typography.SetCapitals(block, FontCapitals.SmallCaps);
			var run = new Run { Text = "plain" };
			Typography.SetCapitals(run, FontCapitals.Normal);
			block.Inlines.Add(run);
			string markup = Markup(block);
			Assert.Contains("smcp=1", markup);
			int inner = markup.IndexOf("smcp=0", StringComparison.Ordinal);
			Assert.True(inner > markup.IndexOf("smcp=1", StringComparison.Ordinal));
			Assert.True(inner < markup.IndexOf("plain", StringComparison.Ordinal));
		});
	}
}
