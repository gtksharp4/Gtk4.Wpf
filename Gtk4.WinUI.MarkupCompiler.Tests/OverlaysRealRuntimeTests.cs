using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gtk4.MarkupCompiler.WinUI;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.WinUIGeneratorFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Flyouts, menus, tooltips and command bars written in XAML, compiled against the real runtime.</summary>
public class OverlaysRealRuntimeTests
{
	static readonly string[] _real = new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }
		.Select(n => Path.Combine(AppContext.BaseDirectory, "real", n)).ToArray();

	const string Body = @"
<Grid>
  <Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition/></Grid.RowDefinitions>
  <CommandBar x:Name=""Bar"" DefaultLabelPosition=""Right"">
    <AppBarButton x:Name=""AddButton"" Icon=""Add"" Label=""Add"" Click=""OnAdd""/>
    <AppBarSeparator/>
    <AppBarButton Label=""Delete"" ToolTipService.ToolTip=""Delete the item""/>
    <CommandBar.SecondaryCommands>
      <AppBarButton Label=""Settings"" Icon=""Setting""/>
    </CommandBar.SecondaryCommands>
  </CommandBar>
  <Button x:Name=""Opener"" Grid.Row=""1"" Content=""Open"" ToolTipService.ToolTip=""Opens the flyout"">
    <Button.Flyout>
      <Flyout x:Name=""Fly"" Placement=""Bottom"">
        <StackPanel><TextBlock Text=""Hello""/></StackPanel>
      </Flyout>
    </Button.Flyout>
  </Button>
  <Border x:Name=""Pane"" Grid.Row=""1"" Width=""50"" Height=""50"">
    <Border.ContextFlyout>
      <MenuFlyout x:Name=""Menu"">
        <MenuFlyoutItem Text=""Copy"" Click=""OnCopy"" KeyboardAcceleratorTextOverride=""Ctrl+C""/>
        <MenuFlyoutSeparator/>
        <ToggleMenuFlyoutItem Text=""Wrap"" IsChecked=""True""/>
        <RadioMenuFlyoutItem Text=""One"" GroupName=""g""/>
        <MenuFlyoutSubItem Text=""More"">
          <MenuFlyoutItem Text=""Deep""/>
        </MenuFlyoutSubItem>
      </MenuFlyout>
    </Border.ContextFlyout>
  </Border>
  <TextBlock x:Name=""Hint"" Text=""x"">
    <FlyoutBase.AttachedFlyout><Flyout><TextBlock Text=""attached""/></Flyout></FlyoutBase.AttachedFlyout>
  </TextBlock>
</Grid>";

	static List<string> Compile(string code)
	{
		var ct = TestContext.Current.CancellationToken;
		var trees = new List<SyntaxTree>
		{
			CSharpSyntaxTree.ParseText("global using global::System;", cancellationToken: ct),
			CSharpSyntaxTree.ParseText(code, cancellationToken: ct),
			CSharpSyntaxTree.ParseText(
				"namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } "
				+ "void OnAdd(object s, global::Microsoft.UI.Xaml.RoutedEventArgs e) {} "
				+ "void OnCopy(object s, global::Microsoft.UI.Xaml.RoutedEventArgs e) {} } }",
				cancellationToken: ct),
		};
		var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Concat(_real).Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
			nullableContextOptions: NullableContextOptions.Enable);
		return CSharpCompilation.Create("g", trees, refs, options).GetDiagnostics(ct)
			.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
	}

	[Fact]
	public void Overlay_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(_real);
		string code = gen.Generate(Wrap("Page", Body), out _, "Test.xaml", "TestApp");
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.Primitives.FlyoutBase.SetAttachedFlyout(", code);
		Assert.Contains("ToolTipService.SetToolTip(", code);
		var errors = Compile(code);
		Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors) + Environment.NewLine + code);
	}
}
