using System.Linq;
using System.Windows;
using System.Windows.Documents;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Block.Margin, Padding and TextAlignment: styled and inherited values render; changes repaginate.</summary>
public class BlockLayoutPropertyTests : WpfGtkTestBase
{
	static FlowBox Box(FlowDocument doc, int index = 0) => FlowBox.Build(doc, 16)[index];

	[Fact]
	public void A_styled_alignment_margin_and_padding_reach_the_box() => Run(() =>
	{
		var style = new Style(typeof(Paragraph));
		style.Setters.Add(new Setter(Block.TextAlignmentProperty, TextAlignment.Center));
		style.Setters.Add(new Setter(Block.MarginProperty, new Thickness(7)));
		style.Setters.Add(new Setter(Block.PaddingProperty, new Thickness(3)));
		var doc = new FlowDocument();
		doc.Blocks.Add(new Paragraph(new Run("x")) { Style = style });

		var box = Box(doc);
		Assert.Equal(TextAlignment.Center, box.Alignment);
		Assert.Equal(7, box.Margin.Top);
		Assert.Equal(3, box.Padding.Left);
	});

	[Fact]
	public void An_alignment_inherited_from_a_section_reaches_the_paragraph() => Run(() =>
	{
		var section = new Section { TextAlignment = TextAlignment.Right };
		var para = new Paragraph(new Run("x"));
		section.Blocks.Add(para);

		Assert.Equal(TextAlignment.Right, para.TextAlignment);
	});

	[Fact]
	public void An_unset_alignment_reads_null_and_a_local_one_reads_back() => Run(() =>
	{
		var para = new Paragraph();
		Assert.Null(para.TextAlignment);
		para.TextAlignment = TextAlignment.Left;
		Assert.Equal(TextAlignment.Left, para.TextAlignment);
		para.TextAlignment = null;
		Assert.Null(para.TextAlignment);
	});

	[Fact]
	public void The_layout_properties_have_the_WPF_metadata() => Run(() =>
	{
		var align = (FrameworkPropertyMetadata)Block.TextAlignmentProperty.GetMetadata(typeof(Paragraph));
		Assert.True(align.Inherits && align.AffectsMeasure && align.AffectsRender);
		Assert.True(((FrameworkPropertyMetadata)Block.MarginProperty.GetMetadata(typeof(Paragraph))).AffectsMeasure);
		Assert.True(((FrameworkPropertyMetadata)Block.PaddingProperty.GetMetadata(typeof(Paragraph))).AffectsMeasure);
	});

	[Fact]
	public void Changing_a_layout_property_after_render_repaginates() => Run(() =>
	{
		var doc = new FlowDocument();
		var para = new Paragraph(new Run("x"));
		doc.Blocks.Add(para);
		int changes = 0;
		doc.ContentChanged += () => changes++;

		para.TextAlignment = TextAlignment.Center;
		Assert.True(changes >= 1);
		int after = changes;
		para.Margin = new Thickness(5);
		Assert.True(changes > after);
		after = changes;
		para.Padding = new Thickness(2);
		Assert.True(changes > after);
		Assert.Equal(TextAlignment.Center, Box(doc).Alignment);
	});

	[Fact]
	public void A_table_cell_shares_the_block_alignment_and_padding_properties() => Run(() =>
	{
		Assert.Equal(TextAlignment.Left, new TableCell().TextAlignment);
		var cell = new TableCell { Padding = new Thickness(4), TextAlignment = TextAlignment.Right };
		Assert.Equal(4, cell.Padding.Left);
		Assert.Equal(TextAlignment.Right, cell.TextAlignment);
		Assert.Same(Block.PaddingProperty, TableCell.PaddingProperty);
	});
}
