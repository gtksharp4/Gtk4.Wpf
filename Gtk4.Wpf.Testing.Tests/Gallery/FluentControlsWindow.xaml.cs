using System;
using System.Windows;

namespace Gtk4.Wpf.Testing.Tests.Gallery;

/// <summary>
/// Hosts the ProgressBar, RadioButton, TabControl and DatePicker markup of WPFGallery's pages (their pages need
/// ViewModels and CommunityToolkit, so they are not compiled) plus a ScrollViewer with tall content, under the
/// Fluent dictionary as application resources.
/// </summary>
public partial class FluentControlsWindow : Window
{
	public FluentControlsWindow()
	{
		var app = Application.Current;
		if (app.Resources.MergedDictionaries.Count == 0)
		{
			app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(
				"pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.xaml") });
		}
		InitializeComponent();
	}
}
