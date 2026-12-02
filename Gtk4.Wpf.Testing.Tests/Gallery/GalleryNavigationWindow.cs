using System;
using System.Windows;
using WPFGallery.Views;

namespace Gtk4.Wpf.Testing.Tests.Gallery;

/// <summary>
/// WPFGallery's unmodified <c>FrameWindow</c>, opened with the Fluent dictionary merged into the application
/// resources first, as the gallery's App.xaml does (a navigated page's DynamicResource brushes come from it).
/// </summary>
public sealed class GalleryNavigationWindow : FrameWindow
{
	public GalleryNavigationWindow() : this(MergeFluent())
	{
	}

	GalleryNavigationWindow(object merged) : base()
	{
	}

	static object MergeFluent()
	{
		var app = Application.Current;
		if (app.Resources.MergedDictionaries.Count == 0)
			app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri(
				"pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.xaml") });
		return app;
	}
}
