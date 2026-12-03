using System;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests.Samples;

/// <summary>
/// WindowsAppSDK-Samples @ 87e6982, Samples/StoragePickers/cs-sample (newly built through the package): App.xaml and
/// MainWindow.xaml with their code-behind, unmodified. It needs a keyed StackPanel style with BorderBrush and
/// BorderThickness, a text value that starts with a space and a brace, and the System.Text.Json source generator.
/// </summary>
public class FilePickersSampleTests : GtkTestBase
{
	static readonly Lazy<Assembly> _sample = new Lazy<Assembly>(() =>
	{
		string dir = CorpusSample.Directory("samples/WindowsAppSDK-Samples/Samples/StoragePickers/cs-sample");
		return CorpusSample.Compile(dir, "FilePickersAppSinglePackaged", new[] { "App.xaml", "MainWindow.xaml" },
			new[] { "App.xaml.cs", "MainWindow.xaml.cs" }, jsonSourceGenerator: true);
	});

	[Fact]
	public void The_sample_compiles_against_the_layer()
	{
		Assert.NotNull(_sample.Value.GetType("FilePickersAppSinglePackaged.MainWindow"));
		Assert.NotNull(_sample.Value.GetType("FilePickersAppSinglePackaged.App"));
	}

	[Fact]
	public void The_window_shows_its_controls_with_the_application_style_and_the_literal_json_text()
	{
		Exception? failure = null;
		Run(() => Application.Start(p =>
		{
			var app = (Application)Activator.CreateInstance(_sample.Value.GetType("FilePickersAppSinglePackaged.App")!)!;
			Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread()!.TryEnqueue(() =>
			{
				try
				{
					var window = (Window)Activator.CreateInstance(_sample.Value.GetType("FilePickersAppSinglePackaged.MainWindow")!)!;
					T Named<T>(string name) => (T)window.GetType().GetField(name,
						BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(window)!;
					var input = Named<TextBox>("FileTypeChoicesInput");
					Assert.Equal(" { \"Document\": [\".txt\", \".doc\", \".pdf\"], \"Pictures\" : [\".png\", \".jpg\", \".jpeg\"] } ",
						input.Text);
					Assert.Equal("File Pickers Sample App", window.Title);
					// TestGroupStyle (App.xaml) gives the group its bottom border and spacing.
					var group = (StackPanel)Named<CheckBox>("FileTypeChoicesCheckBox").Parent;
					Assert.Equal(new Thickness(0, 0, 0, 1), group.BorderThickness);
					Assert.NotNull(group.BorderBrush);
					Assert.Equal(8.0, group.Spacing);
					Assert.Equal(11, Named<ComboBox>("StartLocationComboBox").Items.Count);
					window.Close();
				}
				catch (Exception ex) { failure = ex; }
				finally { app.Exit(); }
			});
		}));
		if (failure != null)
			System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
	}
}
