using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.Uwp.Tests.Samples;

/// <summary>
/// Windows-universal-samples @ 4eb2fcb: whole sample projects (the harness in SharedContent, the scenario pages and
/// their code-behind, all unmodified) compiled in process, launched through their own App, and every scenario
/// navigated to. Only samples that use nothing the layer lacks are listed; the rest of the corpus is measured by
/// scripts/uwp/measure-corpus.* (docs/uwp/samples-coverage.md). The tests skip without the submodule.
/// </summary>
public class UniversalSamplesTests : GtkTestBase
{
	static Assembly Compile(string sample)
	{
		string dir = Path.Combine(CorpusSample.Directory("samples/Windows-universal-samples/Samples/" + sample), "cs");
		return CorpusSample.CompileProject(System.IO.Directory.GetFiles(dir, "*.csproj").Single());
	}

	/// <summary>Launches the sample's App without activating the window, then runs <paramref name="body"/> on its main page.</summary>
	void Launch(Assembly sample, Action<Page> body) => Run(() =>
	{
		bool previous = Window.DefaultNoActivate;
		Window.DefaultNoActivate = true;
		Window.ResetCurrent();
		var app = Application.StartHosted(() =>
			(Application)Activator.CreateInstance(sample.GetTypes().Single(t => typeof(Application).IsAssignableFrom(t)),
				nonPublic: true)!);
		try
		{
			Assert.True(Pump(() => app.HostedFailure != null || (Window.Current.Content is Frame { Content: Page main }
				&& main.Peer.IsLoaded && main.Peer.Widget.IsMapped)), "The sample did not show its main page.");
			Assert.Null(app.HostedFailure);
			body((Page)((Frame)Window.Current.Content).Content);
		}
		finally
		{
			app.EndHosted();
			Window.DefaultNoActivate = previous;
			Window.ResetCurrent();
		}
	});

	void WalkScenarios(Assembly sample)
	{
		Launch(sample, main =>
		{
			var list = Assert.IsAssignableFrom<Windows.UI.Xaml.Controls.Primitives.Selector>(main.FindName("ScenarioControl"));
			var frame = Assert.IsType<Frame>(main.FindName("ScenarioFrame"));
			var scenarios = ((IEnumerable)main.GetType().GetProperty("Scenarios")!.GetValue(main)!).Cast<object>().ToList();
			Assert.NotEmpty(scenarios);
			Assert.Equal(scenarios.Count, list.Items.Count);
			for (int i = 0; i < scenarios.Count; i++)
			{
				var expected = (Type)((dynamic)scenarios[i]).ClassType;
				list.SelectedIndex = i;
				Assert.True(Pump(() => frame.Content != null && frame.Content.GetType() == expected),
					"Scenario " + (i + 1) + " (" + expected.Name + ") was not shown.");
				var page = (Page)frame.Content;
				Assert.True(Pump(() => page.Peer.IsLoaded && page.Peer.ActualWidth > 0), expected.Name + " was not laid out.");
			}
		});
	}

	[Fact]
	public void MessageDialog_shows_each_of_its_scenarios() => WalkScenarios(Compile("MessageDialog"));

	[Fact]
	public void XamlCloudFontIntegration_shows_each_of_its_scenarios() => WalkScenarios(Compile("XamlCloudFontIntegration"));

	[Fact]
	public void TouchKeyboardTextInput_shows_each_of_its_scenarios() => WalkScenarios(Compile("TouchKeyboardTextInput"));

	[Fact]
	public void XamlContextMenu_shows_each_of_its_scenarios() => WalkScenarios(Compile("XamlContextMenu"));

	[Fact]
	public void XamlFocusVisuals_shows_each_of_its_scenarios() => WalkScenarios(Compile("XamlFocusVisuals"));

	[Fact]
	public void XamlPivot_shows_each_of_its_scenarios() => WalkScenarios(Compile("XamlPivot"));

	[Fact]
	public void The_harness_shows_the_feature_name_as_its_title()
	{
		Launch(Compile("XamlAnimatedGif"), main =>
		{
			var title = Assert.IsType<TextBlock>(main.FindName("SampleTitle"));
			Assert.Equal((string)main.GetType().GetField("FEATURE_NAME")!.GetRawConstantValue()!, title.Text);
		});
	}
}
