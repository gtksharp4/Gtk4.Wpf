using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace WinUICensus.Tests;

/// <summary>A tiny stand-in for Microsoft.WinUI and the Windows projection, compiled in memory.</summary>
static class FakeSdk
{
	public const string WinUISource = """
		namespace Microsoft.UI.Xaml
		{
			public delegate void RoutedEventHandler(object sender, System.EventArgs e);
			public enum Visibility { Visible = 0, Collapsed = 1 }
			public class DependencyObject { }
			public class UIElement : DependencyObject { public Visibility Visibility { get; set; } }
			public class FrameworkElement : UIElement
			{
				public string Name { get; set; }
				public double Width { get; set; }
				public event RoutedEventHandler Loaded;
			}
			public class Application { protected virtual void OnLaunched(object args) { } }
			public class Window { public UIElement Content { get; set; } public void Activate() { } }
		}
		namespace Microsoft.UI.Xaml.Data
		{
			public interface IValueConverter
			{
				object Convert(object value, System.Type targetType, object parameter, string language);
			}
		}
		namespace Microsoft.UI.Xaml.Controls
		{
			public class Control : FrameworkElement { }
			public class ContentControl : Control { public object Content { get; set; } }
			public class Button : ContentControl
			{
				public Button() { }
				public event Microsoft.UI.Xaml.RoutedEventHandler Click;
			}
			public class Grid : FrameworkElement
			{
				public static int GetRow(FrameworkElement element) => 0;
				public static void SetRow(FrameworkElement element, int value) { }
				public object RowDefinitions { get; }
			}
			public class TextBlock : FrameworkElement { public string Text { get; set; } }
		}
		""";

	public const string ProjectionSource = """
		namespace Windows.Foundation { public struct Point { public double X; } }
		namespace Windows.Storage { public class StorageFile { public string Path { get; } } }
		""";

	static readonly string[] _platformReferences =
		((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);

	public static CSharpCompilation Compile(string name, string source, params MetadataReference[] extra)
	{
		var references = _platformReferences.Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
			.Concat(extra);
		return CSharpCompilation.Create(name, new[] { CSharpSyntaxTree.ParseText(source) }, references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Disable));
	}

	public static MetadataReference Emit(string name, string source)
	{
		var compilation = Compile(name, source);
		using var stream = new MemoryStream();
		var result = compilation.Emit(stream);
		Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
		return MetadataReference.CreateFromImage(stream.ToArray());
	}

	/// <summary>Writes the fake Microsoft.WinUI assembly (and generic.xaml) into a new temporary directory.</summary>
	public static string WriteWinUIDirectory()
	{
		var dir = Path.Combine(Path.GetTempPath(), "winui-census-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		var compilation = Compile("Microsoft.WinUI", WinUISource);
		var result = compilation.Emit(Path.Combine(dir, "Microsoft.WinUI.dll"));
		Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
		var themes = Directory.CreateDirectory(Path.Combine(dir, "Microsoft.WinUI", "Themes"));
		File.WriteAllText(Path.Combine(themes.FullName, "generic.xaml"),
			"<ResourceDictionary xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">"
			+ "<SolidColorBrush x:Key=\"TextFillColorPrimaryBrush\" /></ResourceDictionary>");
		return dir;
	}
}
