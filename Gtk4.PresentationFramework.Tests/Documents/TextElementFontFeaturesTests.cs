using System.Windows.Controls;
using System.Windows.Documents;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Typography values set on a text element (not only on the block) become font features of its markup.</summary>
public class TextElementFontFeaturesTests
{
	[Fact]
	public void A_run_with_a_value_is_wrapped_in_its_own_font_features_span()
	{
		var tb = new TextBlock();
		tb.Inlines.Add(new Run("a "));
		var run = new Run("1/2");
		Typography.SetFraction(run, FontFraction.Slashed);
		tb.Inlines.Add(run);
		tb.Inlines.Add(new Run(" b"));
		Assert.Contains("<span font_features='frac=1'>1/2</span>", tb.BuildMarkup());
	}

	[Fact]
	public void A_single_run_with_a_value_does_not_take_the_plain_text_path()
	{
		var tb = new TextBlock();
		var run = new Run("Ab");
		Typography.SetCapitals(run, FontCapitals.SmallCaps);
		tb.Inlines.Add(run);
		Assert.Equal("Ab", tb.Text);
		Assert.Contains("smcp=1", tb.BuildMarkup());
	}

	[Fact]
	public void A_run_with_only_a_Typography_value_keeps_its_text_in_TextBlock_Text()
	{
		var tb = new TextBlock();
		var run = new Run("Ab");
		Typography.SetCapitals(run, FontCapitals.SmallCaps);
		tb.Inlines.Add(run);
		Assert.False(run.HasLocalFormat);
		Assert.Equal("Ab", tb.Text);
		Assert.Contains("smcp=1", tb.BuildMarkup());
	}

	[Fact]
	public void A_span_covers_its_children_and_the_default_adds_nothing()
	{
		var tb = new TextBlock();
		var span = new Span();
		span.Inlines.Add(new Run("x"));
		Typography.SetKerning(span, false);
		tb.Inlines.Add(span);
		Assert.Contains("kern=0", tb.BuildMarkup());
		var plain = new TextBlock();
		var inner = new Span();
		inner.Inlines.Add(new Run("x"));
		plain.Inlines.Add(inner);
		Assert.DoesNotContain("font_features", plain.BuildMarkup());
	}
}
