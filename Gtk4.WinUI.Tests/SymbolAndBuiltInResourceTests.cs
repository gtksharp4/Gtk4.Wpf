using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>A Symbol name converts to a SymbolIcon; built-in control resources resolve without XamlControlsResources.</summary>
public class SymbolAndBuiltInResourceTests : GtkTestBase
{
	[Fact]
	public void A_Symbol_name_converts_to_a_SymbolIcon_for_an_IconElement()
	{
		var icon = Assert.IsType<SymbolIcon>(XamlBindingHelper.ConvertValue(typeof(IconElement), "Share"));
		Assert.Equal(Symbol.Share, icon.Symbol);
	}

	[Fact]
	public void Built_in_control_resources_resolve_from_an_empty_dictionary()
	{
		Run(() =>
		{
			var resources = new ResourceDictionary { UseFluentFallback = true };
			Assert.True(resources.TryGetValue("ControlCornerRadius", out var radius));
			Assert.IsType<CornerRadius>(radius);
		});
	}
}
