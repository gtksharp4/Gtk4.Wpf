using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The keyed TextBlock styles of generic.xaml that XamlControlsResources provides (TitleTextBlockStyle, ...).</summary>
public class TextBlockStylesTests : GtkTestBase
{
	static (double Size, int Weight, bool Wraps) Apply(string key) => GtkFixture.Instance.Invoke(() =>
	{
		var resources = new XamlControlsResources();
		var text = new TextBlock { Style = (Style)resources[key], Text = "x" };
		return (text.FontSize, text.FontWeight.Weight, text.TextWrapping == TextWrapping.Wrap);
	});

	[Theory]
	[InlineData("BaseTextBlockStyle", 14.0, 600)]
	[InlineData("HeaderTextBlockStyle", 46.0, 300)]
	[InlineData("SubheaderTextBlockStyle", 34.0, 300)]
	[InlineData("TitleTextBlockStyle", 28.0, 600)]
	[InlineData("SubtitleTextBlockStyle", 20.0, 600)]
	[InlineData("BodyTextBlockStyle", 14.0, 400)]
	[InlineData("BodyStrongTextBlockStyle", 14.0, 600)]
	[InlineData("BodyLargeTextBlockStyle", 18.0, 400)]
	[InlineData("CaptionTextBlockStyle", 12.0, 400)]
	[InlineData("TitleLargeTextBlockStyle", 40.0, 600)]
	[InlineData("DisplayTextBlockStyle", 68.0, 600)]
	public void A_keyed_text_style_sets_the_type_ramp_size_weight_and_wrapping(string key, double size, int weight)
	{
		var applied = Apply(key);
		Assert.Equal(size, applied.Size);
		Assert.Equal(weight, applied.Weight);
		Assert.True(applied.Wraps);
	}

	[Fact]
	public void The_styles_are_found_by_key_like_a_StaticResource()
	{
		var resources = new XamlControlsResources();
		Assert.True(resources.ContainsKey("TitleTextBlockStyle"));
		Assert.IsType<Style>(resources["BodyTextBlockStyle"]);
	}
}

/// <summary>Control.FontFamily (setters in control styles, such as the focus-visuals sample's check box, use it).</summary>
public class ControlFontFamilyTests : GtkTestBase
{
	[Fact]
	public void FontFamily_defaults_to_the_auto_family_and_reaches_the_peer_when_set()
	{
		Run(() =>
		{
			var check = new CheckBox();
			Assert.Equal(Microsoft.UI.Xaml.Media.FontFamily.XamlAutoFontFamily, check.FontFamily);
			check.FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Courier New");
			Assert.Equal("Courier New", ((System.Windows.Controls.Control)check.Peer).FontFamily.Source);
		});
	}

	[Fact]
	public void A_style_setter_can_set_FontFamily()
	{
		Run(() =>
		{
			var style = new Style(typeof(CheckBox));
			style.Setters.Add(new Setter(Control.FontFamilyProperty, new Microsoft.UI.Xaml.Media.FontFamily("Courier New")));
			var check = new CheckBox { Style = style };
			Assert.Equal("Courier New", check.FontFamily.Source);
		});
	}
}

public class UseSystemFocusVisualsTests : GtkTestBase
{
	[Fact]
	public void UseSystemFocusVisuals_defaults_to_false_and_a_style_setter_can_set_it()
	{
		Run(() =>
		{
			Assert.False(new CheckBox().UseSystemFocusVisuals);
			var style = new Style(typeof(CheckBox));
			style.Setters.Add(new Setter(Control.UseSystemFocusVisualsProperty, true));
			Assert.True(new CheckBox { Style = style }.UseSystemFocusVisuals);
		});
	}
}

public class ApplicationTextStylesTests : GtkTestBase
{
	[Fact]
	public void An_application_finds_the_system_text_styles_without_XamlControlsResources()
	{
		Run(() => Application.Start(p => new HelloApplication
		{
			Launched = a =>
			{
				try
				{
					Assert.IsType<Style>(a.Resources["TitleTextBlockStyle"]);
					Assert.True(a.Resources.TryGetValue("BodyTextBlockStyle", out _));
				}
				finally { a.Exit(); }
			},
		}));
	}
}
