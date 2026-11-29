using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>Trigger and MultiTrigger values written as markup text are converted to the property type.</summary>
public class TriggerTextValueTests : WpfGtkTestBase
{
	static T Parse<T>(string body) => (T)XamlReader.Parse(body);

	[Fact]
	public void A_bool_text_Trigger_value_applies_and_unapplies() => Run(() =>
	{
		var b = Parse<Button>("<Button " + XamlReaderTests.Ns + "><Button.Style><Style TargetType=\"Button\">"
			+ "<Style.Triggers><Trigger Property=\"IsEnabled\" Value=\"False\">"
			+ "<Setter Property=\"Width\" Value=\"77\"/></Trigger></Style.Triggers></Style></Button.Style></Button>");
		Assert.NotEqual(77.0, b.Width);
		b.IsEnabled = false;
		Assert.Equal(77.0, b.Width);
		b.IsEnabled = true;
		Assert.NotEqual(77.0, b.Width);
	});

	[Fact]
	public void An_enum_text_Trigger_value_applies_and_unapplies() => Run(() =>
	{
		var b = Parse<Button>("<Button " + XamlReaderTests.Ns + "><Button.Style><Style TargetType=\"Button\">"
			+ "<Style.Triggers><Trigger Property=\"HorizontalAlignment\" Value=\"Right\">"
			+ "<Setter Property=\"Width\" Value=\"55\"/></Trigger></Style.Triggers></Style></Button.Style></Button>");
		b.HorizontalAlignment = HorizontalAlignment.Right;
		Assert.Equal(55.0, b.Width);
		b.HorizontalAlignment = HorizontalAlignment.Left;
		Assert.NotEqual(55.0, b.Width);
	});

	[Fact]
	public void A_MultiTrigger_with_text_bool_conditions_matches() => Run(() =>
	{
		var b = Parse<Button>("<Button " + XamlReaderTests.Ns + "><Button.Style><Style TargetType=\"Button\">"
			+ "<Style.Triggers><MultiTrigger><MultiTrigger.Conditions>"
			+ "<Condition Property=\"IsEnabled\" Value=\"False\"/>"
			+ "<Condition Property=\"IsTabStop\" Value=\"False\"/></MultiTrigger.Conditions>"
			+ "<Setter Property=\"Width\" Value=\"66\"/></MultiTrigger></Style.Triggers></Style></Button.Style></Button>");
		b.IsEnabled = false;
		Assert.NotEqual(66.0, b.Width);
		b.IsTabStop = false;
		Assert.Equal(66.0, b.Width);
		b.IsEnabled = true;
		Assert.NotEqual(66.0, b.Width);
	});
}
