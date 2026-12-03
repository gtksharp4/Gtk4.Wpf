using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace ReferenceApp;

/// <summary>Shows one reference page: <c>ReferenceApp.exe --page button --theme Dark</c>.</summary>
public sealed class MainWindow : Window
{
	public MainWindow()
	{
		var args = Environment.GetCommandLineArgs();
		string Arg(string name, string fallback)
		{
			var i = Array.IndexOf(args, name);
			return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
		}

		var name = Arg("--page", "button");
		var theme = Enum.Parse<ElementTheme>(Arg("--theme", "Light"));
		SystemBackdrop = new MicaBackdrop();
		Title = "ReferenceApp " + name + " " + theme;
		Content = ReferencePage.Build(name, theme).Root;
	}
}
