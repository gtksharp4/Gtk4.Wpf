using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// Default styles come from several providers; a type registered by two of them used to get whichever ran last (the
/// TypeDef order). Registration is now one per type, and a second one fails loudly.
/// </summary>
public class GenericStyleRegistrationTests
{
	sealed class RegisteredTwice : Control
	{
	}

	[Fact]
	public void Every_provider_registers_without_a_duplicate()
	{
		// Discovery runs every provider; a type registered twice throws here.
		var types = GenericStyles.RegisteredTypes();

		foreach (var type in new[]
		{
			typeof(Button), typeof(ToggleButton), typeof(CheckBox), typeof(RadioButton), typeof(ToggleSwitch),
			typeof(ProgressBar), typeof(TextBox), typeof(ComboBox), typeof(ListViewItem), typeof(NumberBox),
		})
			Assert.Contains(type, types);
	}

	[Fact]
	public void A_second_registration_of_a_type_throws()
	{
		GenericStyles.Register(typeof(RegisteredTwice), () => new Style(typeof(RegisteredTwice)));

		var e = Assert.Throws<InvalidOperationException>(
			() => GenericStyles.Register(typeof(RegisteredTwice), () => new Style(typeof(RegisteredTwice))));
		Assert.Contains(nameof(RegisteredTwice), e.Message);
	}
}
