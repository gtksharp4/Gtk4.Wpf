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

/// <summary>Navigation-shell XAML, generated and compiled against the real runtime assemblies.</summary>
public class NavigationRealRuntimeTests
{
	static readonly string[] _real = new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }
		.Select(n => Path.Combine(AppContext.BaseDirectory, "real", n)).ToArray();

	const string Body = @"
<NavigationView x:Name=""Nav"" PaneDisplayMode=""Auto"" IsBackButtonVisible=""Visible"" IsBackEnabled=""True""
                OpenPaneLength=""280"" CompactModeThresholdWidth=""600"" IsSettingsVisible=""False""
                PaneTitle=""Menu"" Header=""Home"">
  <NavigationView.MenuItems>
    <NavigationViewItem Content=""Home"" Tag=""home"" IsSelected=""True"">
      <NavigationViewItem.Icon><SymbolIcon Symbol=""Home""/></NavigationViewItem.Icon>
      <NavigationViewItem.MenuItems>
        <NavigationViewItem Content=""Child""/>
      </NavigationViewItem.MenuItems>
    </NavigationViewItem>
    <NavigationViewItemSeparator/>
    <NavigationViewItemHeader Content=""Group""/>
    <NavigationViewItem Content=""Other""/>
  </NavigationView.MenuItems>
  <NavigationView.FooterMenuItems>
    <NavigationViewItem Content=""Help""/>
  </NavigationView.FooterMenuItems>
  <Frame x:Name=""Host""/>
</NavigationView>";

	[Fact]
	public void NavigationView_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(_real);
		string code = gen.Generate(Wrap("Page", Body), out _, "Test.xaml", "TestApp");
		var ct = TestContext.Current.CancellationToken;
		var trees = new List<SyntaxTree>
		{
			CSharpSyntaxTree.ParseText("global using global::System;", cancellationToken: ct),
			CSharpSyntaxTree.ParseText(code, cancellationToken: ct),
			CSharpSyntaxTree.ParseText("namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }",
				cancellationToken: ct),
		};
		var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Concat(_real).Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
			nullableContextOptions: NullableContextOptions.Enable);
		var errors = CSharpCompilation.Create("g", trees, refs, options).GetDiagnostics(ct)
			.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
		Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors) + Environment.NewLine + code);
	}
}
