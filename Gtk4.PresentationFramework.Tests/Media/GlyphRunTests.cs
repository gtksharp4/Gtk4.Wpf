using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>GlyphRun metrics and the drawings VisualTreeHelper.GetDrawing builds.</summary>
public class GlyphRunTests : WpfGtkTestBase
{
	static GlyphRun MakeRun(string text, double em = 20, Point? origin = null)
	{
		Assert.True(new Typeface("Sans").TryGetGlyphTypeface(out var face));
		var map = face.CharacterToGlyphMap;
		return new GlyphRun(face, 0, false, em, 1f, text.Select(c => map.TryGetValue(c, out var g) ? g : (ushort)0).ToList(),
			origin ?? new Point(10, 40), text.Select(_ => em / 2).ToList(), null, text.ToList(), null, null, null, null);
	}

	[Fact]
	public void The_alignment_box_spans_the_advances_from_the_baseline_origin() => Run(() =>
	{
		var run = MakeRun("abcd", 20, new Point(10, 40));
		var box = run.ComputeAlignmentBox();

		Assert.Equal(10, box.X);
		Assert.Equal(40, box.Width);
		Assert.Equal(run.GlyphTypeface.Height * 20, box.Height, 6);
		Assert.Equal(40 - run.GlyphTypeface.Baseline * 20, box.Y, 6);
		Assert.Equal(box, run.ComputeInkBoundingBox());
	});

	[Fact]
	public void The_characters_and_properties_are_kept() => Run(() =>
	{
		var run = MakeRun("hi", 14);

		Assert.Equal("hi", new string(run.Characters.ToArray()));
		Assert.Equal(2, run.GlyphIndices.Count);
		Assert.Equal(14, run.FontRenderingEmSize);
		Assert.True(run.IsHitTestable);
		Assert.False(run.IsSideways);
	});

	[Fact]
	public void Advances_must_match_the_glyph_count() => Run(() =>
	{
		Assert.True(new Typeface("Sans").TryGetGlyphTypeface(out var face));

		Assert.Throws<ArgumentException>(() => new GlyphRun(face, 0, false, 12, 1f, new List<ushort> { 1, 2 },
			new Point(), new List<double> { 5 }, null, null, null, null, null, null));
	});

	[Fact]
	public void A_run_built_by_a_constructor_changes_only_between_BeginInit_and_EndInit() => Run(() =>
	{
		var run = MakeRun("a");

		Assert.Throws<InvalidOperationException>(() => run.FontRenderingEmSize = 5);
		run.BeginInit();
		run.FontRenderingEmSize = 5;
		run.EndInit();
		Assert.Equal(5, run.FontRenderingEmSize);
	});

	[Fact]
	public void A_Glyphs_element_has_a_glyph_run_drawing_with_its_text() => Run(() =>
	{
		var glyphs = new Glyphs { UnicodeString = "Abc", OriginX = 5, OriginY = 30, FontRenderingEmSize = 16,
			Fill = Brushes.Red };

		var drawing = VisualTreeHelper.GetDrawing(glyphs)!;
		var item = Assert.IsType<GlyphRunDrawing>(Assert.Single(drawing.Children));

		Assert.Equal("Abc", new string(item.GlyphRun!.Characters.ToArray()));
		Assert.Equal(new Point(5, 30), item.GlyphRun.BaselineOrigin);
		Assert.Equal(Colors.Red, ((SolidColorBrush)item.ForegroundBrush!).Color);
	});

	[Fact]
	public void Text_in_a_family_that_is_not_installed_still_yields_a_run_in_the_substituted_family() => Run(() =>
	{
		// The Linux and macOS runners have no Segoe UI (the TextElement default); GTK draws such text in a
		// substitute, and the drawing must carry it too (the XPS writer and DocumentSerialization read it).
		var block = new TextBlock { Text = "Flowing", FontFamily = new FontFamily("NoSuchFamilyXyz"), FontSize = 12 };
		Assert.False(new Typeface("NoSuchFamilyXyz").TryGetGlyphTypeface(out _));

		var drawing = VisualTreeHelper.GetDrawing(block);

		var item = Assert.IsType<GlyphRunDrawing>(Assert.Single(drawing!.Children));
		Assert.Equal("Flowing", new string(item.GlyphRun!.Characters.ToArray()));
		Assert.NotEqual("NoSuchFamilyXyz", item.GlyphRun.GlyphTypeface.FamilyNames.Values.FirstOrDefault());
	});

	[Fact]
	public void DrawText_in_a_family_that_is_not_installed_is_recorded_as_a_run() => Run(() =>
	{
		// The FlowDocument paginator records its lines with DrawText in Segoe UI; off Windows that family is absent.
		var visual = new DrawingVisual();
		using (var dc = visual.RenderOpen())
			dc.DrawText(new FormattedText("Paged line", System.Globalization.CultureInfo.InvariantCulture,
				FlowDirection.LeftToRight, new Typeface("NoSuchFamilyXyz"), 12, Brushes.Black, 1.0), new Point(4, 8));

		var item = Assert.IsType<GlyphRunDrawing>(Assert.Single(VisualTreeHelper.GetDrawing(visual)!.Children));

		Assert.Equal("Paged line", new string(item.GlyphRun!.Characters.ToArray()));
	});

	[Fact]
	public void DrawGlyphRun_records_text_drawn_above_the_baseline() => Run(() =>
	{
		var visual = new DrawingVisual();
		var run = MakeRun("xy", 20, new Point(10, 40));
		using (var dc = visual.RenderOpen())
			dc.DrawGlyphRun(Brushes.Black, run);

		var group = VisualTreeHelper.GetDrawing(visual)!;
		var item = Assert.IsType<GlyphRunDrawing>(Assert.Single(group.Children));

		Assert.Equal("xy", new string(item.GlyphRun!.Characters.ToArray()));
		Assert.Equal(10, item.GlyphRun.BaselineOrigin.X);
		Assert.Equal(40, item.GlyphRun.BaselineOrigin.Y, 6);
	});

	[Fact]
	public void A_visual_without_content_has_no_drawing() => Run(() =>
	{
		Assert.Null(VisualTreeHelper.GetDrawing(new DrawingVisual()));
	});
}
