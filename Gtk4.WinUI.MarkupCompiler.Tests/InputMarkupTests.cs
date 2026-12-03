using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gtk4.MarkupCompiler.WinUI;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>XAML that uses the phase-2 input surface generates code that compiles against the real runtime.</summary>
public class InputMarkupTests
{
	const string PageXaml = @"<Page x:Class=""HelloWinUI.InputPage""
    xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml"">
    <StackPanel x:Name=""Root"" KeyDown=""OnKeyDown"" Tapped=""OnTapped"" PointerPressed=""OnPointer""
                IsTabStop=""False"" TabIndex=""2"" IsDoubleTapEnabled=""False"">
        <Button x:Name=""Save"" Content=""Save"" GotFocus=""OnGotFocus"">
            <Button.KeyboardAccelerators>
                <KeyboardAccelerator Key=""S"" Modifiers=""Control"" />
            </Button.KeyboardAccelerators>
        </Button>
    </StackPanel>
</Page>";

	const string CodeBehind = @"using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
namespace HelloWinUI;
public sealed partial class InputPage : Page
{
    public InputPage() { InitializeComponent(); }
    void OnKeyDown(object sender, KeyRoutedEventArgs e) { }
    void OnTapped(object sender, TappedRoutedEventArgs e) { }
    void OnPointer(object sender, PointerRoutedEventArgs e) { }
    void OnGotFocus(object sender, RoutedEventArgs e) { }
}";

	[Fact]
	public void Input_events_properties_and_keyboard_accelerators_in_XAML_compile_against_the_real_runtime()
	{
		var ct = TestContext.Current.CancellationToken;
		string dir = Path.Combine(AppContext.BaseDirectory, "real");
		var real = new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }.Select(n => Path.Combine(dir, n)).ToArray();
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(real);
		string generated = gen.Generate(PageXaml, out _, "InputPage.xaml", "HelloWinUI");
		Assert.Contains("KeyDown +=", generated);
		Assert.Contains("KeyboardAccelerators", generated);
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
