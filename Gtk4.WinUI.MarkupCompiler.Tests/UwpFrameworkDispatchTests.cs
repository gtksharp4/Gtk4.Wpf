using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gtk4.MarkupCompiler;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using Xunit;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Gtk4Framework=Uwp in the task, and the hints for a build whose framework does not match its code.</summary>
public class UwpFrameworkDispatchTests : IDisposable
{
	sealed class Engine : IBuildEngine
	{
		public List<BuildErrorEventArgs> Errors { get; } = new();
		public bool ContinueOnError => false;
		public int LineNumberOfTaskNode => 0;
		public int ColumnNumberOfTaskNode => 0;
		public string ProjectFileOfTaskNode => "t.csproj";
		public bool BuildProjectFile(string projectFileName, string[] targetNames, IDictionary globalProperties,
			IDictionary targetOutputs) => true;
		public void LogCustomEvent(CustomBuildEventArgs e) { }
		public void LogErrorEvent(BuildErrorEventArgs e) => Errors.Add(e);
		public void LogMessageEvent(BuildMessageEventArgs e) { }
		public void LogWarningEvent(BuildWarningEventArgs e) { }
	}

	const string AppXaml = "<Application x:Class=\"A.App\" " + UwpFixture.Head + "><Application.Resources>"
		+ "<ResourceDictionary/></Application.Resources></Application>";

	const string PageXaml = "<Page x:Class=\"A.MainPage\" " + UwpFixture.Head + "><StackPanel>"
		+ "<TextBlock x:Name=\"Greeting\" x:DeferLoadStrategy=\"Lazy\" Text=\"Hello\"/></StackPanel></Page>";

	readonly string _dir = Path.Combine(Path.GetTempPath(), "gf-uwp-" + Guid.NewGuid().ToString("N"));
	readonly Engine _engine = new();

	public UwpFrameworkDispatchTests() => Directory.CreateDirectory(_dir);

	public void Dispose() => Directory.Delete(_dir, true);

	string Write(string name, string text)
	{
		string path = Path.Combine(_dir, name);
		File.WriteAllText(path, text);
		return path;
	}

	MarkupCompileTask Task(string framework, TaskItem[] xaml, string[] compile = null, bool references = true)
		=> new()
		{
			BuildEngine = _engine, Framework = framework, RootNamespace = "A", ProjectDirectory = _dir,
			XamlFiles = xaml, OutputDirectory = Path.Combine(_dir, "obj"),
			ReferencePaths = references ? new ITaskItem[] { new TaskItem(UwpFixture.StubPath) } : null,
			CompileFiles = compile?.Select(c => (ITaskItem)new TaskItem(c)).ToArray(),
		};

	static TaskItem Item(string path, string type)
	{
		var item = new TaskItem(path);
		item.SetMetadata("GFItemType", type);
		return item;
	}

	string Messages() => string.Join("; ", _engine.Errors.Select(e => e.Message));

	[Theory]
	[InlineData("Uwp")]
	[InlineData("uwp")]
	[InlineData("UWP")]
	[InlineData(" Uwp ")]
	public void Uwp_dispatches_to_the_UWP_options_case_insensitively(string framework)
	{
		string app = Write("App.xaml", AppXaml);
		string page = Write("MainPage.xaml", PageXaml);
		var task = Task(framework, new[] { Item(app, "ApplicationDefinition"), Item(page, "Page") });

		Assert.True(task.Execute(), Messages());
		string appCode = File.ReadAllText(task.GeneratedFiles.Single(f => f.ItemSpec.EndsWith("App.g.cs")).ItemSpec);
		Assert.Contains("global::Windows.UI.Xaml.Application.Start", appCode);
		Assert.Contains("partial class MainPage : global::Windows.UI.Xaml.Controls.Page",
			File.ReadAllText(task.GeneratedFiles.Single(f => f.ItemSpec.EndsWith("MainPage.g.cs")).ItemSpec));
	}

	[Fact]
	public void An_unknown_framework_names_all_three_choices()
	{
		var task = Task("Avalonia", new[] { Item(Write("App.xaml", AppXaml), "ApplicationDefinition") });

		Assert.False(task.Execute());
		var error = Assert.Single(_engine.Errors);
		Assert.Equal("GF002", error.Code);
		Assert.Contains("Uwp", error.Message);
	}

	[Fact]
	public void UWP_code_behind_in_a_WPF_build_is_error_GF004_with_the_Uwp_hint()
	{
		string xaml = Write("W.xaml", "<Window x:Class=\"A.W\" " + UwpFixture.Head + "/>");
		string cs = Write("W.xaml.cs", "using Windows.UI.Xaml;\nnamespace A { partial class W {} }");
		var task = Task(null, new[] { Item(xaml, "Page") }, new[] { cs }, references: false);

		Assert.False(task.Execute());
		var error = Assert.Single(_engine.Errors);
		Assert.Equal("GF004", error.Code);
		Assert.Contains("Gtk4Framework=Uwp", error.Message);
	}

	[Fact]
	public void UWP_code_behind_in_a_WinUI_build_is_error_GF004_with_the_Uwp_hint()
	{
		string cs = Write("MainPage.xaml.cs", "using Windows.UI.Xaml.Controls;\nnamespace A { partial class MainPage {} }");
		var task = Task("WinUI", new[] { Item(Write("MainPage.xaml", PageXaml), "Page") }, new[] { cs });

		Assert.False(task.Execute());
		var error = Assert.Single(_engine.Errors);
		Assert.Equal("GF004", error.Code);
		Assert.Contains("compiled as WinUI", error.Message);
		Assert.Contains("Gtk4Framework=Uwp", error.Message);
	}

	[Fact]
	public void SDK_defined_Windows_UI_Xaml_namespaces_in_a_WinUI_build_are_not_GF004()
	{
		string cs = Write("MainPage.xaml.cs", "using Windows.UI.Xaml.Interop;\nnamespace A { partial class MainPage {} }");
		var task = Task("WinUI", new[] { Item(Write("MainPage.xaml", PageXaml), "Page") }, new[] { cs });

		task.Execute();
		Assert.DoesNotContain(_engine.Errors, e => e.Code == "GF004");
	}

	[Fact]
	public void A_conditional_UWP_using_in_a_WinUI_build_is_shared_code_not_an_error()
	{
		string cs = Write("MainPage.xaml.cs",
			"#if WINDOWS_UWP\nusing Windows.UI.Xaml.Controls;\n#else\nusing Microsoft.UI.Xaml.Controls;\n#endif\nnamespace A { partial class MainPage {} }");
		string xaml = Write("MainPage.xaml", "<Page x:Class=\"A.MainPage\" " + UwpFixture.Head + "/>");
		var task = new MarkupCompileTask
		{
			BuildEngine = _engine, Framework = "WinUI", RootNamespace = "A", ProjectDirectory = _dir,
			XamlFiles = new[] { Item(xaml, "Page") }, OutputDirectory = Path.Combine(_dir, "obj"),
			ReferencePaths = new ITaskItem[] { new TaskItem(WinUIGeneratorFixture.StubPath) },
			CompileFiles = new ITaskItem[] { new TaskItem(cs) },
		};

		Assert.True(task.Execute(), Messages());
	}

	[Fact]
	public void WinUI_code_behind_in_a_WPF_build_still_names_WinUI_and_now_mentions_Uwp()
	{
		string xaml = Write("W.xaml", "<Window x:Class=\"A.W\" " + UwpFixture.Head + "/>");
		string cs = Write("W.xaml.cs", "using Microsoft.UI.Xaml;\nnamespace A { partial class W {} }");
		var task = Task(null, new[] { Item(xaml, "Page") }, new[] { cs }, references: false);

		Assert.False(task.Execute());
		var error = Assert.Single(_engine.Errors);
		Assert.Equal("GF003", error.Code);
		Assert.Contains("Gtk4Framework=WinUI", error.Message);
		Assert.Contains("Gtk4Framework=Uwp", error.Message);
	}

	[Fact]
	public void UWP_code_with_WinUI_2_usings_is_fine_in_a_Uwp_build()
	{
		string cs = Write("MainPage.xaml.cs",
			"using Windows.UI.Xaml.Controls;\nusing Microsoft.UI.Xaml.Controls;\nnamespace A { partial class MainPage {} }");
		var task = Task("Uwp", new[] { Item(Write("MainPage.xaml", PageXaml), "Page") }, new[] { cs });

		Assert.True(task.Execute(), Messages());
	}

	[Fact]
	public void The_deferred_element_note_is_logged_not_failed()
	{
		var task = Task("Uwp", new[] { Item(Write("MainPage.xaml", PageXaml), "Page") });

		Assert.True(task.Execute(), Messages());
		Assert.Empty(_engine.Errors);
	}

	[Fact]
	public void A_UWP_generator_error_fails_the_task_with_the_file_path()
	{
		string bad = Write("Bad.xaml", "<Page x:Class=\"A.Bad\" " + UwpFixture.Head + "><NoSuchControl/></Page>");
		var task = Task("Uwp", new[] { Item(bad, "Page") });

		Assert.False(task.Execute());
		Assert.Contains(_engine.Errors, e => e.File == bad && e.Message.Contains("NoSuchControl"));
	}
}
