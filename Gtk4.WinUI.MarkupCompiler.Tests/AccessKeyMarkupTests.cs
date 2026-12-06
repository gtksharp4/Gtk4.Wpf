using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gtk4.MarkupCompiler.WinUI;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>XAML with access keys, key tips, XY focus and the new input events compiles against the real runtime.</summary>
public class AccessKeyMarkupTests
{
	const string PageXaml = @"<Page x:Class=""HelloWinUI.AccessPage""
    xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
    <StackPanel x:Name=""Root"" IsAccessKeyScope=""True"" XYFocusKeyboardNavigation=""Enabled""
                ProcessKeyboardAccelerators=""OnProcess"" ManipulationStarting=""OnStarting"">
        <Button x:Name=""Save"" Content=""Save"" AccessKey=""S"" KeyTipPlacementMode=""Bottom""
                KeyTipHorizontalOffset=""4"" ExitDisplayModeOnAccessKeyInvoked=""False""
                KeyboardAcceleratorPlacementMode=""Hidden""
                XYFocusRight=""{x:Bind Other}"" XYFocusRightNavigationStrategy=""Projection""
                AccessKeyInvoked=""OnInvoked"" AccessKeyDisplayRequested=""OnRequested""
                AccessKeyDisplayDismissed=""OnDismissed"" />
        <Button x:Name=""Other"" Content=""Other"" />
    </StackPanel>
</Page>";

	const string CodeBehind = @"using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
namespace HelloWinUI;
public sealed partial class AccessPage : Page
{
    public AccessPage() { InitializeComponent(); }
    void OnProcess(UIElement sender, ProcessKeyboardAcceleratorEventArgs e) { }
    void OnStarting(object sender, ManipulationStartingRoutedEventArgs e) { }
    void OnInvoked(UIElement sender, AccessKeyInvokedEventArgs e) { }
    void OnRequested(UIElement sender, AccessKeyDisplayRequestedEventArgs e) { }
    void OnDismissed(UIElement sender, AccessKeyDisplayDismissedEventArgs e) { }
}";

	[Fact]
	public void Access_key_properties_and_events_in_XAML_compile_against_the_real_runtime()
	{
		var ct = TestContext.Current.CancellationToken;
		string dir = Path.Combine(AppContext.BaseDirectory, "real");
		var real = new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }.Select(n => Path.Combine(dir, n)).ToArray();
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(real);
		string generated = gen.Generate(PageXaml, out _, "AccessPage.xaml", "HelloWinUI");
		Assert.Contains("AccessKey", generated);
		Assert.Contains("KeyTipPlacementMode", generated);
		Assert.Contains("ManipulationStarting +=", generated);
		Assert.Contains("ProcessKeyboardAccelerators +=", generated);
		var trees = new List<SyntaxTree>
		{
			CSharpSyntaxTree.ParseText("global using global::System;", cancellationToken: ct),
			CSharpSyntaxTree.ParseText(generated, cancellationToken: ct),
			CSharpSyntaxTree.ParseText(CodeBehind, cancellationToken: ct),
		};
		var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Concat(real).Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
			nullableContextOptions: NullableContextOptions.Enable);
		var errors = CSharpCompilation.Create("g", trees, refs, options).GetDiagnostics(ct)
			.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
		Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors) + Environment.NewLine + generated);
	}
}
