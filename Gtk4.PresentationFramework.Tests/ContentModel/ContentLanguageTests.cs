using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.ContentModel;

/// <summary>Non-string content is converted with the element's Language, not the OS culture.</summary>
public class ContentLanguageTests : ContentModelTestBase
{
	static string InCulture(string name, System.Func<string> body)
	{
		var old = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
		try { return body(); }
		finally { CultureInfo.CurrentCulture = old; }
	}

	[Fact]
	public void A_DateTime_content_uses_en_US_by_default_under_another_OS_culture() => Run(() =>
	{
		var text = InCulture("it-IT", () =>
			Assert.Single(Texts(new Label { Content = new System.DateTime(2017, 2, 4) })));
		Assert.Equal("2/4/2017", text);
	});

	[Fact]
	public void A_DateTime_content_uses_the_Language_of_the_element() => Run(() =>
	{
		var label = new Label
		{
			Language = XmlLanguage.GetLanguage("de-DE"), Content = new System.DateTime(2017, 2, 4),
		};
		Assert.Equal("04.02.2017", Assert.Single(Texts(label)));
	});

	[Fact]
	public void ContentStringFormat_uses_the_Language_of_the_element() => Run(() =>
	{
		var label = InCulture("it-IT", () => Assert.Single(Texts(
			new Label { ContentStringFormat = "d", Content = new System.DateTime(2017, 2, 4) })));
		Assert.Equal("2/4/2017", label);
	});
}
