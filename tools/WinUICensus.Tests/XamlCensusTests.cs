using System.Xml.Linq;

namespace WinUICensus.Tests;

public sealed class XamlCensusTests : IDisposable
{
	readonly string _dir = FakeSdk.WriteWinUIDirectory();
	readonly WinUITypeIndex _index;

	public XamlCensusTests()
	{
		_index = WinUITypeIndex.Create(new[] { _dir });
	}

	public void Dispose()
	{
		_index.Dispose();
		Directory.Delete(_dir, recursive: true);
	}

	XamlCensus Scan(string xaml)
	{
		var census = new XamlCensus(_index);
		census.AddDocument("p", XDocument.Parse(xaml));
		return census;
	}

	const string Header = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
		+ "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" "
		+ "xmlns:d=\"http://schemas.microsoft.com/expression/blend/2008\" "
		+ "xmlns:mc=\"http://schemas.openxmlformats.org/markup-compatibility/2006\" "
		+ "xmlns:local=\"using:Hello\" mc:Ignorable=\"d\"";

	[Fact]
	public void Resolves_elements_through_the_fixed_namespace_list()
	{
		var census = Scan($"<Grid {Header}><Button x:Name=\"B\" /><TextBlock Text=\"t\" /></Grid>");

		Assert.NotNull(census.Elements.Find("Microsoft.UI.Xaml.Controls.Grid"));
		Assert.NotNull(census.Elements.Find("Microsoft.UI.Xaml.Controls.Button"));
		Assert.NotNull(census.Directives.Find("x:Name"));
	}

	[Fact]
	public void Attributes_resolve_to_the_declaring_type_and_events_are_tagged()
	{
		var census = Scan($"<Button {Header} Width=\"3\" Content=\"c\" Click=\"OnClick\" d:DesignWidth=\"4\" />");

		Assert.Equal("property", census.Properties.Find("Microsoft.UI.Xaml.FrameworkElement.Width")!.Kind);
		Assert.Equal("property", census.Properties.Find("Microsoft.UI.Xaml.Controls.ContentControl.Content")!.Kind);
		Assert.Equal("event", census.Properties.Find("Microsoft.UI.Xaml.Controls.Button.Click")!.Kind);
		Assert.Null(census.UnresolvedMembers.Find("Microsoft.UI.Xaml.Controls.Button.DesignWidth"));
	}

	[Fact]
	public void Attached_properties_use_the_default_namespace_not_the_elements()
	{
		var census = Scan($"<Grid {Header}><local:Custom Grid.Row=\"1\" /></Grid>");

		Assert.Equal("attached", census.Properties.Find("Microsoft.UI.Xaml.Controls.Grid.Row")!.Kind);
		Assert.NotNull(census.CustomElements.Find("Hello.Custom"));
	}

	[Fact]
	public void Property_elements_and_unknown_members_are_separated()
	{
		var census = Scan($"<Grid {Header}><Grid.RowDefinitions /><Grid.Nope /></Grid>");

		Assert.NotNull(census.Properties.Find("Microsoft.UI.Xaml.Controls.Grid.RowDefinitions"));
		Assert.NotNull(census.UnresolvedMembers.Find("Microsoft.UI.Xaml.Controls.Grid.Nope"));
	}

	[Fact]
	public void Markup_extensions_and_theme_keys_are_classified()
	{
		var census = Scan($"<Grid {Header}>"
			+ "<TextBlock Text=\"{Binding Name}\" Width=\"{x:Bind Foo}\" />"
			+ "<Button Content=\"{ThemeResource TextFillColorPrimaryBrush}\" />"
			+ "<Button Content=\"{ThemeResource AppKey}\" />"
			+ "<Button Content=\"{ThemeResource Missing}\" />"
			+ "<TextBlock x:Name=\"x\" Tag=\"{StaticResource AppKey}\" />"
			+ "<Button x:Key=\"AppKey\" />"
			+ "</Grid>");

		Assert.NotNull(census.MarkupExtensions.Find("Binding"));
		Assert.NotNull(census.MarkupExtensions.Find("x:Bind"));
		Assert.Equal(3, census.MarkupExtensions.Find("ThemeResource")!.Uses);
		var keys = census.ThemeKeys().ToDictionary(k => k.Name, k => k.Kind);
		Assert.Equal("framework", keys["TextFillColorPrimaryBrush"]);
		Assert.Equal("app", keys["AppKey"]);
		Assert.Equal("unresolved", keys["Missing"]);
	}

	[Fact]
	public void Presentation_namespace_order_picks_the_first_match()
	{
		Assert.Equal("Microsoft.UI.Xaml.Controls.Control", _index.FindPresentation("Control")!.FullName);
		Assert.Null(_index.FindPresentation("NoSuchType"));
	}
}
