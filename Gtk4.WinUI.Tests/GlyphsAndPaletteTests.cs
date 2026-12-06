using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;
using WpfD = System.Windows.Documents;
using WpfM = System.Windows.Media;

namespace Gtk4.WinUI.Tests;

/// <summary>Glyphs, ColorPaletteResources and the stored framework properties of the typography lane.</summary>
public class GlyphsAndPaletteTests : GtkTestBase
{
	static Color Red => Color.FromArgb(255, 255, 0, 0);

	[Fact]
	public void Glyphs_hands_its_properties_to_the_engine_element()
	{
		Run(() =>
		{
			var uri = new Uri("file:///fonts/example.ttf");
			var glyphs = new Glyphs
			{
				UnicodeString = "Hello",
				FontRenderingEmSize = 20,
				OriginX = 3,
				OriginY = 18,
				Indices = "1;2",
				FontUri = uri,
				Fill = new SolidColorBrush(Red),
				StyleSimulations = StyleSimulations.BoldItalicSimulation,
			};
			var peer = (WpfD.Glyphs)glyphs.Peer;
			Assert.Equal("Hello", peer.UnicodeString);
			Assert.Equal(20, peer.FontRenderingEmSize);
			Assert.Equal(3, peer.OriginX);
			Assert.Equal(18, peer.OriginY);
			Assert.Equal("1;2", peer.Indices);
			Assert.Equal(uri, peer.FontUri);
			Assert.Equal(WpfM.StyleSimulations.BoldItalicSimulation, peer.StyleSimulations);
			Assert.IsType<WpfM.SolidColorBrush>(peer.Fill);
			glyphs.StyleSimulations = StyleSimulations.BoldSimulation;
			Assert.Equal(WpfM.StyleSimulations.BoldSimulation, peer.StyleSimulations);
			glyphs.StyleSimulations = StyleSimulations.ItalicSimulation;
			Assert.Equal(WpfM.StyleSimulations.ItalicSimulation, peer.StyleSimulations);
			glyphs.Fill = null!;
			Assert.Null(peer.Fill);
		});
	}

	[Fact]
	public void Glyphs_has_the_documented_defaults()
	{
		Run(() =>
		{
			var glyphs = new Glyphs();
			Assert.Equal(string.Empty, glyphs.UnicodeString);
			Assert.Equal(0, glyphs.OriginX);
			Assert.Equal(StyleSimulations.None, glyphs.StyleSimulations);
			Assert.True(glyphs.IsColorFontEnabled);
			Assert.Equal(0, glyphs.ColorFontPaletteIndex);
			Assert.Null(glyphs.FontUri);
		});
	}

	[Fact]
	public void Glyphs_draws_its_text_in_the_fill_color()
	{
		Run(() =>
		{
			var glyphs = new Glyphs
			{
				UnicodeString = "HHHH",
				FontRenderingEmSize = 28,
				OriginX = 4,
				OriginY = 30,
				Fill = new SolidColorBrush(Red),
			};
			using var harness = new LayoutHarness(glyphs, 160, 50);
			int Reddish(WidgetPixels pixels)
			{
				int count = 0;
				for (int y = 0; y < pixels.Height; y++)
					for (int x = 0; x < pixels.Width; x++)
					{
						var c = pixels.At(x, y);
						if (c.A > 200 && c.R > 180 && c.G < 80 && c.B < 80)
							count++;
					}
				return count;
			}
			int ink = 0;
			Assert.True(LayoutHarness.Pump(() =>
			{
				var captured = WidgetPixels.Capture(harness.Window.Peer.Widget);
				ink = Reddish(captured);
				return ink > 0;
			}, 5000), "no pixel of the fill color was drawn");
			Assert.True(ink > 20);
			// Without text nothing is drawn in that color.
			glyphs.UnicodeString = string.Empty;
			Assert.True(LayoutHarness.Pump(() => Reddish(WidgetPixels.Capture(harness.Window.Peer.Widget)) == 0, 5000));
		});
	}

	[Fact]
	public void ColorPaletteResources_stores_the_color_and_the_brushes_made_from_it()
	{
		Run(() =>
		{
			var palette = new ColorPaletteResources { BaseHigh = Red };
			Assert.Equal(Red, palette.BaseHigh);
			Assert.Equal(Red, (Color)palette["SystemBaseHighColor"]);
			var brush = Assert.IsType<SolidColorBrush>(palette["SystemControlForegroundBaseHighBrush"]);
			Assert.Equal(Red, brush.Color);
			Assert.Null(palette.BaseLow);
			Assert.False(palette.ContainsKey("SystemBaseLowColor"));
		});
	}

	[Fact]
	public void A_brush_made_from_a_translucent_palette_color_keeps_its_opacity()
	{
		Run(() =>
		{
			var palette = new ColorPaletteResources { Accent = Red };
			Assert.Equal(Red, palette.Accent);
			var plain = (SolidColorBrush)palette["SystemControlBackgroundAccentBrush"];
			Assert.Equal(Red, plain.Color);
			Assert.Equal(1.0, plain.Opacity);
			// Some Fluent brushes are the accent at a lower opacity.
			var faded = FluentBrush(palette, "SystemAccentColor", opacityBelowOne: true);
			Assert.NotNull(faded);
			Assert.Equal(Red, faded!.Color);
			Assert.True(faded.Opacity < 1);
		});
	}

	static SolidColorBrush? FluentBrush(ColorPaletteResources palette, string colorKey, bool opacityBelowOne)
	{
		foreach (var pair in palette)
			if (pair.Value is SolidColorBrush b && (b.Opacity < 1) == opacityBelowOne && b.Color == Red
				&& colorKey == "SystemAccentColor")
				return b;
		return null;
	}

	[Fact]
	public void Setting_a_color_to_null_removes_it_and_its_brushes()
	{
		Run(() =>
		{
			var palette = new ColorPaletteResources { ChromeMedium = Red };
			Assert.True(palette.ContainsKey("SystemChromeMediumColor"));
			Assert.True(palette.Count > 1);
			palette.ChromeMedium = null;
			Assert.Equal(0, palette.Count);
			Assert.Null(palette.ChromeMedium);
		});
	}

	[Fact]
	public void The_palette_is_found_by_the_resource_lookup_of_the_elements_under_it()
	{
		Run(() =>
		{
			var palette = new ColorPaletteResources { BaseHigh = Red };
			var grid = new Grid();
			grid.Resources.MergedDictionaries.Add(palette);
			var brush = Assert.IsType<SolidColorBrush>(grid.Resources["SystemControlForegroundBaseHighBrush"]);
			Assert.Equal(Red, brush.Color);
			// A palette in a theme dictionary of the element is used under that theme only.
			var themed = new Grid();
			themed.Resources.ThemeDictionaries["Light"] = new ColorPaletteResources { BaseHigh = Red };
			Assert.True(themed.Resources.ThemeDictionaries.ContainsKey("Light"));
			Assert.IsType<ColorPaletteResources>(themed.Resources.ThemeDictionaries["Light"]);
		});
	}

	[Fact]
	public void A_palette_in_a_theme_dictionary_makes_its_brushes_with_the_opacities_of_that_theme()
	{
		Run(() =>
		{
			const string key = "SystemControlHighlightListAccentHighBrush";
			var light = new Grid();
			light.Resources.ThemeDictionaries["Light"] = new ColorPaletteResources { Accent = Red };
			ThemeResources.WithTheme(ElementTheme.Light, () =>
				Assert.Equal(0.7, ((SolidColorBrush)light.Resources[key]).Opacity));

			var dark = new Grid();
			dark.Resources.ThemeDictionaries["Dark"] = new ColorPaletteResources { Accent = Red };
			ThemeResources.WithTheme(ElementTheme.Dark, () =>
				Assert.Equal(0.9, ((SolidColorBrush)dark.Resources[key]).Opacity));
		});
	}

	[Fact]
	public void The_stored_framework_properties_have_the_real_defaults_and_round_trip()
	{
		Run(() =>
		{
			var element = new Grid();
			Assert.Equal(ElementCompositeMode.Inherit, element.CompositeMode);
			Assert.Equal(ElementHighContrastAdjustment.Application, element.HighContrastAdjustment);
			element.CompositeMode = ElementCompositeMode.MinBlend;
			element.HighContrastAdjustment = ElementHighContrastAdjustment.None;
			Assert.Equal(ElementCompositeMode.MinBlend, element.CompositeMode);
			Assert.Equal(ElementHighContrastAdjustment.None, element.HighContrastAdjustment);
			Assert.Equal(ElementCompositeMode.MinBlend, element.GetValue(UIElement.CompositeModeProperty));
			Assert.Equal(0u, (uint)ElementHighContrastAdjustment.None);
			Assert.Equal(uint.MaxValue, (uint)ElementHighContrastAdjustment.Auto);
			Assert.Equal(uint.MaxValue, (uint)ApplicationHighContrastAdjustment.Auto);
		});
	}

	[Fact]
	public void The_text_block_line_properties_are_stored()
	{
		Run(() =>
		{
			var block = new TextBlock();
			Assert.Equal(LineStackingStrategy.MaxHeight, block.LineStackingStrategy);
			Assert.Equal(TextLineBounds.Full, block.TextLineBounds);
			Assert.Equal(OpticalMarginAlignment.None, block.OpticalMarginAlignment);
			block.LineStackingStrategy = LineStackingStrategy.BaselineToBaseline;
			block.TextLineBounds = TextLineBounds.TrimToCapHeight;
			block.OpticalMarginAlignment = OpticalMarginAlignment.TrimSideBearings;
			Assert.Equal(TextLineBounds.TrimToCapHeight, (TextLineBounds)block.GetValue(TextBlock.TextLineBoundsProperty));
			var rich = new RichTextBlock { TextLineBounds = TextLineBounds.Tight };
			Assert.Equal(TextLineBounds.Tight, rich.TextLineBounds);
			var paragraph = new Paragraph { LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
			Assert.Equal(LineStackingStrategy.BlockLineHeight, paragraph.LineStackingStrategy);
			Assert.Equal(UnderlineStyle.Single, new Hyperlink().UnderlineStyle);
		});
	}

	[Fact]
	public void Application_has_the_focus_and_high_contrast_properties()
	{
		Run(() =>
		{
			Application.Start(p => new HelloApplication
			{
				Launched = a =>
				{
					Assert.Equal(FocusVisualKind.DottedLine, a.FocusVisualKind);
					Assert.Equal(ApplicationHighContrastAdjustment.Auto, a.HighContrastAdjustment);
					a.FocusVisualKind = FocusVisualKind.Reveal;
					a.HighContrastAdjustment = ApplicationHighContrastAdjustment.None;
					Assert.Equal(FocusVisualKind.Reveal, a.FocusVisualKind);
					Assert.Equal(ApplicationHighContrastAdjustment.None, a.HighContrastAdjustment);
					a.Exit();
				},
			});
		});
	}
}
