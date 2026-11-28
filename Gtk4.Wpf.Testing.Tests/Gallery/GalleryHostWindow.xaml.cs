using System;
using System.Windows;

namespace Gtk4.Wpf.Testing.Tests.Gallery;

/// <summary>
/// Hosts WPFGallery's own PageHeader and ControlExample, styled only by their key-less implicit styles. As in the
/// gallery's App.xaml, the shared dictionaries (Fluent, PageStyles) are application resources, because a template's
/// StaticResource lookups are lexical and do not see a sibling merged dictionary of the window.
/// </summary>
public partial class GalleryHostWindow : Window
{
	const string Gallery = "../WPF-Samples/Sample Applications/WPFGallery/";

	public GalleryHostWindow()
	{
		var app = Application.Current;
		if (app.Resources.MergedDictionaries.Count == 0)
		{
			app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(
				"pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.xaml") });
			app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(
				Gallery + "Resources/PageStyles.xaml", UriKind.Relative) });
		}
		InitializeComponent();
	}
}
