using System;
using System.IO;
using Windows.ApplicationModel.Resources;
using Windows.Globalization;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class LanguageOverrideTests : IDisposable
{
	public LanguageOverrideTests()
	{
		string strings = Path.Combine(AppContext.BaseDirectory, "Strings");
		foreach (string lang in new[] { "en-US", "fr-FR" })
		{
			Directory.CreateDirectory(Path.Combine(strings, lang));
			File.WriteAllText(Path.Combine(strings, lang, "OverrideMap.resw"),
				"<root><data name=\"Lang\"><value>" + lang + "</value></data></root>");
		}
	}

	public void Dispose() => ApplicationLanguages.PrimaryLanguageOverride = string.Empty;

	[Fact]
	public void The_primary_language_override_picks_the_matching_resw_for_a_new_loader()
	{
		ApplicationLanguages.PrimaryLanguageOverride = "fr-FR";
		Assert.Equal("fr-FR", new ResourceLoader("OverrideMap").GetString("Lang"));
		ApplicationLanguages.PrimaryLanguageOverride = "en-US";
		Assert.Equal("en-US", new ResourceLoader("OverrideMap").GetString("Lang"));
	}

	[Fact]
	public void The_manifest_languages_do_not_contain_the_override()
	{
		ApplicationLanguages.PrimaryLanguageOverride = "xx-YY";
		Assert.Equal("xx-YY", ApplicationLanguages.Languages[0]);
		Assert.DoesNotContain("xx-YY", ApplicationLanguages.ManifestLanguages);
	}

	[Theory]
	[InlineData("en-us", "en-US")]
	[InlineData("ZH-hant-tw", "zh-Hant-TW")]
	[InlineData("sr-latn-rs", "sr-Latn-RS")]
	public void The_language_tag_is_canonicalised(string tag, string expected)
	{
		Assert.Equal(expected, new Language(tag).LanguageTag);
	}

	[Theory]
	[InlineData("en-US", "ENG")]
	[InlineData("de-DE", "DEU")]
	[InlineData("sr-Latn-RS", "SRP")]
	public void AbbreviatedName_is_the_ISO_639_2_code(string tag, string expected)
	{
		Assert.Equal(expected, new Language(tag).AbbreviatedName);
	}

	[Theory]
	[InlineData("i-klingon")]
	[InlineData("zh-min-nan")]
	[InlineData("x-private")]
	public void Private_use_and_grandfathered_tags_are_well_formed(string tag)
	{
		Assert.True(Language.IsWellFormed(tag));
		Assert.NotNull(new Language(tag).LanguageTag);
	}
}
