using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.Uwp.Tests.Samples;

/// <summary>
/// The ControlPages of Xaml-Controls-Gallery (branch winui2) compiled in process unmodified and shown. ControlExample, PageHeader, NavigationRootPage,
/// ItemPage, DeviceFamilyTrigger and App are harness stand-ins (see <see cref="Stubs"/>); SampleCodePresenter is not
/// compiled. Per-page status: docs/uwp/winui2.md.
/// </summary>
public class WinUI2GalleryTests : GtkTestBase
{
	const string Root = "samples/Xaml-Controls-Gallery/WinUIGallery";

	/// <summary>
	/// The harness stand-in for the gallery's ControlExample (and its substitution type): the real control needs the
	/// ColorCode.UWP highlighter, Windows.Media.AppRecording and CoreApplicationView.TitleBar for its screenshot and code
	/// view, none of which the layer provides. The stand-in has the same public properties and content property and shows
	/// the header, the example, the output and the options, so the pages build the same trees under it.
	/// </summary>
	const string Stubs = @"
using System;
using System.Collections.Generic;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Markup;
using Windows.UI.Xaml.Controls.Primitives;
namespace AppUIBasics
{
	public sealed class ControlExampleSubstitution : DependencyObject
	{
		public string Key { get; set; }
		public object Value { get; set; }
		public bool IsEnabled { get; set; } = true;
	}

	public sealed partial class App : Windows.UI.Xaml.Application
	{
		public static Action<Windows.UI.Xaml.Application> Launched;
		public App() { InitializeComponent(); }
		public static T GetEnum<T>(string text) where T : struct { return (T)Enum.Parse(typeof(T), text); }
		protected override void OnLaunched(Windows.ApplicationModel.Activation.LaunchActivatedEventArgs e)
		{
			Launched?.Invoke(this);
		}
	}

	public sealed class ItemPage : Page { }

	public class DeviceFamilyTrigger : StateTriggerBase
	{
		public string DeviceFamily { get; set; }
	}

	public sealed class PageHeader : UserControl
	{
		public CommandBar TopCommandBar { get; } = new CommandBar();
		public Microsoft.UI.Xaml.Controls.TeachingTip TeachingTip1 { get; } = new Microsoft.UI.Xaml.Controls.TeachingTip();
		public Microsoft.UI.Xaml.Controls.TeachingTip TeachingTip2 { get; } = new Microsoft.UI.Xaml.Controls.TeachingTip();
		public Microsoft.UI.Xaml.Controls.TeachingTip TeachingTip3 { get; } = new Microsoft.UI.Xaml.Controls.TeachingTip();
	}

	public sealed class NavigationRootPage : Page
	{
		public static NavigationRootPage Current = new NavigationRootPage();
		public static Frame RootFrame = new Frame();
		public PageHeader PageHeader { get; } = new PageHeader();
		public bool IsFocusSupported { get { return false; } }
	}

	[ContentProperty(Name = ""Example"")]
	public sealed class ControlExample : UserControl
	{
		static DependencyProperty Reg<T>(string name, object def = null) =>
			DependencyProperty.Register(name, typeof(T), typeof(ControlExample), new PropertyMetadata(def));
		public static readonly DependencyProperty HeaderTextProperty = Reg<string>(""HeaderText"");
		public static readonly DependencyProperty ExampleProperty = Reg<object>(""Example"");
		public static readonly DependencyProperty OutputProperty = Reg<object>(""Output"");
		public static readonly DependencyProperty OptionsProperty = Reg<object>(""Options"");
		public static readonly DependencyProperty XamlProperty = Reg<string>(""Xaml"");
		public static readonly DependencyProperty CSharpProperty = Reg<string>(""CSharp"");
		public string HeaderText { get { return (string)GetValue(HeaderTextProperty); } set { SetValue(HeaderTextProperty, value); } }
		public object Example { get { return GetValue(ExampleProperty); } set { SetValue(ExampleProperty, value); } }
		public object Output { get { return GetValue(OutputProperty); } set { SetValue(OutputProperty, value); } }
		public object Options { get { return GetValue(OptionsProperty); } set { SetValue(OptionsProperty, value); } }
		public string Xaml { get { return (string)GetValue(XamlProperty); } set { SetValue(XamlProperty, value); } }
		public string CSharp { get { return (string)GetValue(CSharpProperty); } set { SetValue(CSharpProperty, value); } }
		public Uri XamlSource { get; set; }
		public Uri CSharpSource { get; set; }
		public IList<ControlExampleSubstitution> Substitutions { get; set; } = new List<ControlExampleSubstitution>();
		public GridLength ExampleHeight { get; set; } = new GridLength(1, GridUnitType.Star);
		public int WebViewHeight { get; set; } = 400;
		public int WebViewWidth { get; set; } = 800;
		public int MinimumUniversalAPIContract { get; set; }
		public new HorizontalAlignment HorizontalContentAlignment { get; set; }

		public ControlExample()
		{
			var panel = new StackPanel();
			var header = new TextBlock();
			var example = new ContentPresenter();
			var output = new ContentPresenter();
			var options = new ContentPresenter();
			panel.Children.Add(header);
			panel.Children.Add(example);
			panel.Children.Add(output);
			panel.Children.Add(options);
			Content = panel;
			Loaded += (s, e) =>
			{
				header.Text = HeaderText ?? """";
				example.Content = Example;
				output.Content = Output;
				options.Content = Options;
			};
		}
	}
}
";

	static readonly Lazy<(string Dir, string Support, System.Reflection.Assembly Assembly)> _support =
		new Lazy<(string, string, System.Reflection.Assembly)>(() =>
	{
		string dir = CorpusSample.Directory(Root);
		string temp = Path.Combine(Path.GetTempPath(), "w2gallery-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(temp);
		AppDomain.CurrentDomain.ProcessExit += (_, _) =>
		{
			try { Directory.Delete(temp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
		};
		string stubs = Path.Combine(temp, "Stubs.cs");
		string support = Path.Combine(temp, "Support.dll");
		File.WriteAllText(stubs, Stubs);
		// First pass: the shared support of the gallery (its App.xaml, templates, header, base page, helpers) and the
		// stand-ins, so the generator of the pages sees their [ContentProperty] and the application resources exist.
		string[] xaml = { "ItemTemplates.xaml", "ControlPages/ContentDialogContent.xaml",
			"SamplePages/SamplePage1.xaml", "SamplePages/SamplePage3.xaml", "SamplePages/SampleSettingsPage.xaml" };
		string[] code = { "ItemTemplates.xaml.cs", "ItemsPageBase.cs", "DataModel/ControlInfoDataSource.cs",
			"ControlPages/ContentDialogContent.xaml.cs", "SamplePages/SamplePage1.xaml.cs", "SamplePages/SamplePage3.xaml.cs",
			"SamplePages/SampleSettingsPage.xaml.cs", "Common/BooleanToValueConverter.cs",
			"Common/NullToVisibilityConverter.cs", "Common/NullableBooleanToBooleanConverter.cs",
			"Common/DoubleToThicknessConverter.cs", stubs };
		var assembly = CorpusSample.Compile(dir, "AppUIBasics", xaml, code, applicationFiles: new[] { "App.xaml" }, emitPath: support);
		return (dir, support, assembly);
	});

	static readonly string StatusFile = "docs/uwp/winui2-gallery.txt";

	public static IEnumerable<string> PageNames(string dir) =>
		Directory.GetFiles(Path.Combine(dir, "ControlPages"), "*.xaml").Select(p => Path.GetFileNameWithoutExtension(p)!)
			.OrderBy(n => n, StringComparer.Ordinal);

	void InApp(Action body) => Run(() =>
	{
		var appType = _support.Value.Assembly.GetType("AppUIBasics.App", throwOnError: true)!;
		appType.GetField("Launched")!.SetValue(null, (Action<Application>)(a =>
		{
			try { body(); } finally { a.Exit(); }
		}));
		Application.Start(p => { Activator.CreateInstance(appType); });
	});

	static string OneLine(string text)
	{
		string line = text.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
		return line.Length > 160 ? line.Substring(0, 160) : line;
	}

	/// <summary>"ok" when the page compiles, loads and is laid out; else "compile: ..." or "load: ...".</summary>
	string Measure(string page)
	{
		var (dir, support, _) = _support.Value;
		System.Reflection.Assembly assembly;
		try
		{
			assembly = CorpusSample.Compile(dir, "AppUIBasics", new[] { "ControlPages/" + page + ".xaml" },
				new[] { "ControlPages/" + page + ".xaml.cs" }, extraReferences: new[] { support });
		}
		catch (Exception ex)
		{
			return "compile: " + OneLine(ex.Message);
		}
		string result = "ok";
		InApp(() =>
		{
			Window? window = null;
			try
			{
				var type = assembly.GetType("AppUIBasics.ControlPages." + page, throwOnError: true)!;
				var element = (FrameworkElement)Activator.CreateInstance(type)!;
				element.Width = 800;
				element.Height = 600;
				window = Window.Current;
				window.NoActivate = true;
				window.Content = element;
				window.Activate();
				if (!Pump(() => element.Peer.IsLoaded && element.Peer.ActualWidth > 0))
					result = "load: the page was not shown and laid out";
			}
			catch (Exception ex)
			{
				result = "load: " + OneLine((ex.InnerException ?? ex).GetType().Name + " " + (ex.InnerException ?? ex).Message);
			}
			finally
			{
				window?.Close();
			}
		});
		return result;
	}

	static string RepoFile(string relative)
	{
		for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
			if (File.Exists(Path.Combine(dir.FullName, "Gtk4.Wpf.sln")))
				return Path.Combine(dir.FullName, relative);
		throw new FileNotFoundException(relative);
	}

	[Fact]
	public void The_ControlPages_status_does_not_regress()
	{
		var (dir, _, _) = _support.Value;
		var results = PageNames(dir).ToDictionary(p => p, p => Measure(p));
		string path = RepoFile(StatusFile);
		if (Environment.GetEnvironmentVariable("GTK4_UPDATE_WINUI2_GALLERY") == "1")
		{
			File.WriteAllLines(path, results.OrderBy(r => r.Key, StringComparer.Ordinal).Select(r => r.Key + " | " + r.Value));
			return;
		}
		var recorded = File.ReadAllLines(path).Where(l => l.Contains(" | ")).Select(l => l.Split(" | ", 2))
			.ToDictionary(p => p[0], p => p[1]);
		var regressions = recorded.Where(r => r.Value == "ok" && results.GetValueOrDefault(r.Key) != "ok")
			.Select(r => r.Key + ": " + results.GetValueOrDefault(r.Key)).ToList();
		Assert.True(regressions.Count == 0, "Pages that were ok: " + string.Join("; ", regressions));
		var improved = results.Where(r => r.Value == "ok" && recorded.GetValueOrDefault(r.Key) != "ok").Select(r => r.Key).ToList();
		Assert.True(improved.Count == 0, "Pages now ok, record them (GTK4_UPDATE_WINUI2_GALLERY=1): " + string.Join(", ", improved));
	}
}
