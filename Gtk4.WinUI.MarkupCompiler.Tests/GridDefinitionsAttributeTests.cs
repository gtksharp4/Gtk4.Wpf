using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.WinUIGeneratorFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>WinUI 3 lets Grid take RowDefinitions and ColumnDefinitions as attributes ("Auto,*,2*").</summary>
public class GridDefinitionsAttributeTests
{
	static string Page(string body) => Gen(Wrap("Page", body), "Page");

	[Fact]
	public void RowDefinitions_attribute_adds_one_row_per_entry()
	{
		string code = Page("<Grid RowDefinitions=\"Auto,*,2*,40\"/>");
		Assert.Contains(".RowDefinitions.Add(new global::Microsoft.UI.Xaml.Controls.RowDefinition { Height = "
			+ "global::Microsoft.UI.Xaml.GridLength.Auto });", code);
		Assert.Contains("Height = new global::Microsoft.UI.Xaml.GridLength(1, global::Microsoft.UI.Xaml.GridUnitType.Star)", code);
		Assert.Contains("Height = new global::Microsoft.UI.Xaml.GridLength(2, global::Microsoft.UI.Xaml.GridUnitType.Star)", code);
		Assert.Contains("Height = new global::Microsoft.UI.Xaml.GridLength(40)", code);
		Assert.Equal(4, code.Split(new[] { ".RowDefinitions.Add(" }, System.StringSplitOptions.None).Length - 1);
	}

	[Fact]
	public void ColumnDefinitions_attribute_sets_widths_and_tolerates_spaces()
	{
		string code = Page("<Grid ColumnDefinitions=\"100, Auto ,*\"/>");
		Assert.Contains(".ColumnDefinitions.Add(new global::Microsoft.UI.Xaml.Controls.ColumnDefinition { Width = "
			+ "new global::Microsoft.UI.Xaml.GridLength(100) });", code);
		Assert.Contains("Width = global::Microsoft.UI.Xaml.GridLength.Auto", code);
		Assert.Contains("Width = new global::Microsoft.UI.Xaml.GridLength(1, global::Microsoft.UI.Xaml.GridUnitType.Star)", code);
	}

	[Fact]
	public void An_invalid_length_is_a_build_error()
		=> Assert.Throws<Gtk4.MarkupCompiler.XamlCodeGeneratorException>(() => Page("<Grid RowDefinitions=\"x\"/>"));
}
