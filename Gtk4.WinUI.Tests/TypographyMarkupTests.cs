using System;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Windows.UI;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>Typography, Glyphs and ColorPaletteResources written in XAML, compiled by the markup compiler.</summary>
public class TypographyMarkupTests : GtkTestBase
{
	const string Code = @"
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
namespace GenApp
{
	public partial class Sample : Page
	{
		public Sample() { InitializeComponent(); }
	}
}";

	const string Xaml = @"
<StackPanel>
	<StackPanel.Resources>
		<ResourceDictionary>
			<ResourceDictionary.ThemeDictionaries>
				<ColorPaletteResources x:Key=""Light"" Accent=""#FF112233"" BaseHigh=""Red""/>
			</ResourceDictionary.ThemeDictionaries>
		</ResourceDictionary>
	</StackPanel.Resources>
	<Grid x:Name=""Under"">
		<Grid.Resources>
			<ColorPaletteResources BaseLow=""Blue""/>
		</Grid.Resources>
	</Grid>
	<TextBlock x:Name=""Caps"" Text=""Small caps 0123"" Typography.Capitals=""SmallCaps""
		Typography.NumeralStyle=""OldStyle"" Typography.StylisticSet2=""True"" Typography.Kerning=""False""
		LineStackingStrategy=""BlockLineHeight"" TextLineBounds=""TrimToCapHeight""
		OpticalMarginAlignment=""TrimSideBearings""/>
	<TextBlock x:Name=""Runs"">
		<Run Text=""one ""/>
		<Run x:Name=""Half"" Text=""1/2"" Typography.Fraction=""Slashed""/>
	</TextBlock>
	<RichTextBlock x:Name=""Rich"" Typography.SlashedZero=""True"">
		<Paragraph LineStackingStrategy=""BlockLineHeight"">
			<Run Text=""rich 0""/>
		</Paragraph>
	</RichTextBlock>
	<Glyphs x:Name=""Mark"" UnicodeString=""Glyphs"" FontRenderingEmSize=""24"" OriginY=""24"" Fill=""Red""/>
</StackPanel>";

	static T Field<T>(object page, string name) =>
		(T)(page.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			?? throw new InvalidOperationException(name)).GetValue(page)!;

	[Fact]
	public void The_typography_members_work_from_XAML()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Xaml), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var caps = Field<TextBlock>(page, "Caps");
			Assert.Equal(FontCapitals.SmallCaps, Typography.GetCapitals(caps));
			Assert.Equal(FontNumeralStyle.OldStyle, Typography.GetNumeralStyle(caps));
			Assert.True(Typography.GetStylisticSet2(caps));
			Assert.False(Typography.GetKerning(caps));
			string markup = ((WpfC.TextBlock)caps.Peer).BuildMarkup();
			foreach (var tag in new[] { "smcp=1", "onum=1", "ss02=1", "kern=0" })
				Assert.Contains(tag, markup);
			Assert.Equal(LineStackingStrategy.BlockLineHeight, caps.LineStackingStrategy);
			Assert.Equal(TextLineBounds.TrimToCapHeight, caps.TextLineBounds);
			Assert.Equal(OpticalMarginAlignment.TrimSideBearings, caps.OpticalMarginAlignment);

			var half = Field<Run>(page, "Half");
			Assert.Equal(FontFraction.Slashed, Typography.GetFraction(half));
			Assert.Contains("<span font_features='frac=1'>1/2</span>",
				((WpfC.TextBlock)Field<TextBlock>(page, "Runs").Peer).BuildMarkup());

			var rich = Field<RichTextBlock>(page, "Rich");
			Assert.Contains("zero=1", ((WpfC.TextBlock)rich.Peer).BuildMarkup());
			Assert.Equal(LineStackingStrategy.BlockLineHeight, ((Paragraph)rich.Blocks[0]).LineStackingStrategy);

			var mark = Field<Glyphs>(page, "Mark");
			Assert.Equal("Glyphs", mark.UnicodeString);
			Assert.Equal(24, mark.FontRenderingEmSize);
			Assert.NotNull(mark.Fill);

			var panel = (StackPanel)page.Content;
			var palette = Assert.IsType<ColorPaletteResources>(panel.Resources.ThemeDictionaries["Light"]);
			Assert.Equal(Color.FromArgb(255, 0x11, 0x22, 0x33), palette.Accent);
			Assert.Equal(Color.FromArgb(255, 255, 0, 0), palette.BaseHigh);
			// A lone palette under an element is the dictionary of the element, as in WinUI.
			var under = Assert.IsType<ColorPaletteResources>(Field<Grid>(page, "Under").Resources);
			Assert.Equal(Color.FromArgb(255, 0, 0, 255), under.BaseLow);
		});
	}
}
