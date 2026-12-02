using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gtk4.MarkupCompiler;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.WinUIGeneratorFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>The task's Framework switch: WinUI front end, the unchanged WPF path, GF002 and the WinUI code-behind hint.</summary>
public class FrameworkDispatchTests : IDisposable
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

	readonly string _dir = Path.Combine(Path.GetTempPath(), "gf-winui-" + Guid.NewGuid().ToString("N"));
	readonly Engine _engine = new();

	public FrameworkDispatchTests() => Directory.CreateDirectory(_dir);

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
			ReferencePaths = references ? new ITaskItem[] { new TaskItem(StubPath) } : null,
			CompileFiles = compile?.Select(c => (ITaskItem)new TaskItem(c)).ToArray(),
		};

	static TaskItem Item(string path, string type)
	{
		var item = new TaskItem(path);
		item.SetMetadata("GFItemType", type);
		return item;
	}

	[Theory]
	[InlineData("WinUI")]
	[InlineData("winui")]
	[InlineData("WINUI")]
	[InlineData(" WinUI ")]
	public void WinUI_dispatches_to_the_WinUI_front_end_case_insensitively(string framework)
	{
		string app = Write("App.xaml", Template("App.xaml"));
		string page = Write("MainPage.xaml", Template("MainPage.xaml"));
		var task = Task(framework, new[] { Item(app, "ApplicationDefinition"), Item(page, "Page") });

		Assert.True(task.Execute(), string.Join("; ", _engine.Errors.Select(e => e.Message)));
		string appCode = File.ReadAllText(task.GeneratedFiles.Single(f => f.ItemSpec.EndsWith("App.g.cs")).ItemSpec);
		Assert.Contains("global::Microsoft.UI.Xaml.Application.Start", appCode);
		Assert.Contains("partial class MainPage : global::Microsoft.UI.Xaml.Controls.Page",
			File.ReadAllText(task.GeneratedFiles.Single(f => f.ItemSpec.EndsWith("MainPage.g.cs")).ItemSpec));
	}

	[Fact]
	public void An_unknown_Framework_is_error_GF002()
	{
		var task = Task("Avalonia", new[] { Item(Write("App.xaml", Template("App.xaml")), "ApplicationDefinition") });

		Assert.False(task.Execute());
		var error = Assert.Single(_engine.Errors);
		Assert.Equal("GF002", error.Code);
		Assert.Contains("Avalonia", error.Message);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("WPF")]
	[InlineData("wpf")]
	public void Empty_or_WPF_uses_the_existing_generator(string framework)
	{
		string wpf = Write("W.xaml", $"<Window x:Class=\"A.W\" {Head}/>");
		var task = Task(framework, new[] { Item(wpf, "Page") }, references: false);

		Assert.True(task.Execute(), string.Join("; ", _engine.Errors.Select(e => e.Message)));
		Assert.Contains("System.Windows.Window", File.ReadAllText(task.GeneratedFiles.Single().ItemSpec));
	}

	[Fact]
	public void WinUI_code_behind_without_the_WinUI_framework_is_error_GF003()
	{
		string wpf = Write("W.xaml", $"<Window x:Class=\"A.W\" {Head}/>");
		string cs = Write("W.xaml.cs", "using Microsoft.UI.Xaml;\nnamespace A { partial class W : Window {} }");
		var task = Task(null, new[] { Item(wpf, "Page") }, new[] { cs }, references: false);

		Assert.False(task.Execute());
		var error = Assert.Single(_engine.Errors);
		Assert.Equal("GF003", error.Code);
		Assert.Contains("Gtk4Framework=WinUI", error.Message);
	}

	[Theory]
	[InlineData("WPF")]
	[InlineData("wpf")]
	public void An_explicit_WPF_framework_skips_the_WinUI_code_behind_check(string framework)
	{
		string wpf = Write("W.xaml", $"<Window x:Class=\"A.W\" {Head}/>");
		string cs = Write("W.xaml.cs", "#if WINUI\nusing Microsoft.UI.Xaml;\n#endif\nnamespace A { partial class W {} }");
		var task = Task(framework, new[] { Item(wpf, "Page") }, new[] { cs }, references: false);

		Assert.True(task.Execute(), string.Join("; ", _engine.Errors.Select(e => e.Message)));
	}

	[Fact]
	public void WinUI_code_behind_is_fine_when_the_framework_is_WinUI()
	{
		string page = Write("MainPage.xaml", Template("MainPage.xaml"));
		string cs = Write("MainPage.xaml.cs", Template("MainPage.xaml.cs"));
		Assert.True(Task("WinUI", new[] { Item(page, "Page") }, new[] { cs }).Execute());
	}

	[Fact]
	public void A_WinUI_generator_error_fails_the_task_with_the_file_path()
	{
		string page = Write("Bad.xaml", $"<Page x:Class=\"A.Bad\" {Head}><Nope/></Page>");
		var task = Task("WinUI", new[] { Item(page, "Page") });

		Assert.False(task.Execute());
		Assert.Contains(_engine.Errors, e => e.File == page && e.Message.Contains("Nope"));
	}
}
