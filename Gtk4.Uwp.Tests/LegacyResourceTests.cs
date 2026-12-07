using Gtk4.WinUI.Tests;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Markup;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>System resources and conversions that UWP samples copied from older templates still use.</summary>
public class LegacyResourceTests : GtkTestBase
{
	[Fact]
	public void The_rich_text_styles_exist_without_a_resource_dictionary()
	{
		Run(() =>
		{
			Assert.True(FluentResources.TryGet("BodyRichTextBlockStyle", ElementTheme.Light, out var body));
			var style = Assert.IsType<Style>(body);
			Assert.Equal(typeof(RichTextBlock), style.TargetType);
			Assert.Same(FluentResources.TryGet("BaseRichTextBlockStyle", ElementTheme.Light, out var baseStyle) ? baseStyle : null,
				style.BasedOn);
		});
	}

	[Theory]
	[InlineData("MenuFlyoutItemPlaceholderThemeThickness")]
	[InlineData("MenuFlyoutItemThemePaddingNarrow")]
	[InlineData("PivotPortraitThemePadding")]
	[InlineData("PivotLandscapeThemePadding")]
	[InlineData("CheckBoxBorderThemeThickness")]
	[InlineData("CheckBoxCheckedStrokeThickness")]
	[InlineData("SystemColorWindowColor")]
	public void The_legacy_theme_values_resolve_in_both_themes(string key)
	{
		Run(() =>
		{
			Assert.True(FluentResources.TryGet(key, ElementTheme.Light, out _));
			Assert.True(FluentResources.TryGet(key, ElementTheme.Dark, out _));
		});
	}

	[Fact]
	public void The_scroll_bar_less_template_targets_a_scroll_viewer()
	{
		Run(() =>
		{
			Assert.True(FluentResources.TryGet("ScrollViewerScrollBarlessTemplate", ElementTheme.Light, out var template));
			Assert.Equal(typeof(ScrollViewer), Assert.IsType<ControlTemplate>(template).TargetType);
		});
	}

	[Fact]
	public void An_icon_attribute_naming_a_symbol_converts_to_a_symbol_icon()
	{
		Run(() =>
		{
			var icon = Assert.IsType<SymbolIcon>(XamlBindingHelper.ConvertValue(typeof(IconElement), "Back"));
			Assert.Equal(Symbol.Back, icon.Symbol);
			Assert.Equal(Symbol.Add, ((SymbolIcon)XamlBindingHelper.ConvertValue(typeof(IconElement), " add ")).Symbol);
			Assert.Throws<XamlParseException>(() => XamlBindingHelper.ConvertValue(typeof(IconElement), "NotASymbol"));
		});
	}
}
