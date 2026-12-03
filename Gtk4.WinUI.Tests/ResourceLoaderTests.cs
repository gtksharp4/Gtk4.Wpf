using System;
using System.IO;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using MsLoader = Microsoft.Windows.ApplicationModel.Resources.ResourceLoader;
using WinLoader = Windows.ApplicationModel.Resources.ResourceLoader;

namespace Gtk4.WinUI.Tests;

public class ResourceLoaderTests : GtkTestBase
{
	static ResourceLoaderTests()
	{
		string directory = Path.Combine(AppContext.BaseDirectory, "Strings", "en-US");
		Directory.CreateDirectory(directory);
		const string resw = "<?xml version=\"1.0\" encoding=\"utf-8\"?><root>"
			+ "<data name=\"Hello.Content\" xml:space=\"preserve\"><value>Hello from resw</value></data>"
			+ "<data name=\"Greeting.Text\" xml:space=\"preserve\"><value>Hi there</value></data>"
			+ "<data name=\"Plain\" xml:space=\"preserve\"><value>plain value</value></data></root>";
		File.WriteAllText(Path.Combine(directory, "Resources.resw"), resw);
		File.WriteAllText(Path.Combine(directory, "Errors.resw"),
			"<root><data name=\"Oops\"><value>broken</value></data></root>");
	}

	[Fact]
	public void Both_loaders_read_resw_entries_by_dot_or_slash_and_missing_ones_are_empty()
	{
		var windows = new WinLoader();
		Assert.Equal("plain value", windows.GetString("Plain"));
		Assert.Equal("Hello from resw", windows.GetString("Hello/Content"));
		Assert.Equal("Hello from resw", windows.GetString("Hello.Content"));
		Assert.Equal(string.Empty, windows.GetString("Nope"));
		Assert.Equal("broken", new WinLoader("Errors").GetString("Oops"));
		Assert.Equal("plain value", WinLoader.GetForViewIndependentUse().GetString("Plain"));
		Assert.Equal("plain value", new MsLoader().GetString("Plain"));
		Assert.Equal("broken", new MsLoader("Errors.resw").GetString("Oops"));
		Assert.Equal("plain value", windows.GetStringForUri(new Uri("ms-resource:///Resources/Plain")));
	}

	[Fact]
	public void x_Uid_sets_the_properties_that_have_resources_and_resources_win_over_markup()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(
			"<StackPanel><Button x:Uid=\"Hello\" x:Name=\"Btn\" Content=\"markup\"/>"
			+ "<TextBlock x:Uid=\"Greeting\" x:Name=\"Txt\" Text=\"markup\"/>"
			+ "<TextBlock x:Uid=\"Unknown\" x:Name=\"Keep\" Text=\"kept\"/></StackPanel>"),
			"namespace GenApp { public partial class Sample : Microsoft.UI.Xaml.Controls.Page "
			+ "{ public Sample() { InitializeComponent(); } } }");
		Run(() =>
		{
			var page = Activator.CreateInstance(type)!;
			object Get(string name) => type.GetField(name, System.Reflection.BindingFlags.Instance
				| System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!.GetValue(page)!;
			Assert.Equal("Hello from resw", ((Button)Get("Btn")).Content);
			Assert.Equal("Hi there", ((TextBlock)Get("Txt")).Text);
			Assert.Equal("kept", ((TextBlock)Get("Keep")).Text);
		});
	}
}
