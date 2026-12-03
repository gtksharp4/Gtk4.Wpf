using System;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;

namespace Gtk4.WinUI.Tests.Samples;

/// <summary>
/// WindowsAppSDK-Samples @ 87e6982, Samples/SelfContainedDeployment/cs2/cs-winui-unpackaged: its App.xaml merges
/// <c>ms-appx:///Styles.xaml</c>. Both files unmodified; the dictionary is compiled and reached through Source.
/// </summary>
public class DictionarySourceSampleTests : GtkTestBase
{
	static readonly Lazy<Assembly> _sample = new Lazy<Assembly>(() =>
	{
		string dir = CorpusSample.Directory("samples/WindowsAppSDK-Samples/Samples/SelfContainedDeployment/cs2/cs-winui-unpackaged");
		return CorpusSample.Compile(dir, "SelfContainedDeployment", new[] { "App.xaml", "Styles.xaml" }, Array.Empty<string>());
	});

	[Fact]
	public void Styles_xaml_becomes_a_registered_dictionary_class()
	{
		var metadata = _sample.Value.GetCustomAttributes<AssemblyMetadataAttribute>()
			.Single(a => a.Key == "Gtk4.WinUI.ResourceDictionary:Styles.xaml");
		Assert.StartsWith("Gtk4.WinUI.Generated.", metadata.Value);
		Assert.True(typeof(ResourceDictionary).IsAssignableFrom(_sample.Value.GetType(metadata.Value!)));
	}

	[Fact]
	public void The_generated_App_merges_Styles_xaml_so_its_keys_resolve()
	{
		Exception? failure = null;
		Run(() => Application.Start(p =>
		{
			var type = _sample.Value.GetType("SelfContainedDeployment.App")!;
			var app = (Application)Activator.CreateInstance(type)!;
			// The sample's code-behind constructor calls InitializeComponent; the test has no code-behind.
			type.GetMethod("InitializeComponent")!.Invoke(app, null);
			Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()!.TryEnqueue(() =>
			{
				try
				{
					var merged = Assert.Single(app.Resources.MergedDictionaries);
					Assert.Equal("ms-appx:///Styles.xaml", merged.Source.OriginalString);
					Assert.Single(merged.MergedDictionaries);
					Assert.True(app.Resources.TryGetValue("SymbolButton", out var style));
					Assert.Equal(typeof(ToggleButton), Assert.IsType<Style>(style).TargetType);
				}
				catch (Exception ex) { failure = ex; }
				finally { app.Exit(); }
			});
		}));
		if (failure != null)
			System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
	}
	[Fact]
	public void A_Source_set_in_code_loads_the_same_dictionary_and_an_unknown_one_throws()
	{
		// The sample must be loaded, as it is in a running app, whichever test of the class runs first.
		Assert.NotNull(_sample.Value);
		Run(() =>
		{
			var dictionary = new ResourceDictionary { Source = new Uri("ms-appx:///Styles.xaml") };
			Assert.True(dictionary.ContainsKey("SymbolButton"));
			Assert.Throws<InvalidOperationException>(() => new ResourceDictionary { Source = new Uri("ms-appx:///Nope.xaml") });
		});
	}
}
