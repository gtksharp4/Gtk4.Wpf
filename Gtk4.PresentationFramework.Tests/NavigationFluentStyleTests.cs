#pragma warning disable WPF0001 // ThemeMode is experimental
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Windows.Themes;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>The Fluent Frame and NavigationWindow styles build now that the journal types exist.</summary>
public class NavigationFluentStyleTests : WpfGtkTestBase
{
	const string FluentUri = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.xaml";

	static ResourceDictionary Load() => new ResourceDictionary { Source = UnitConverters.ParseUri(FluentUri) };

	[Fact]
	public void The_journal_styles_are_no_longer_skipped() => Run(() =>
	{
		var dictionary = Load();
		var skipped = FluentTheme.Skipped["Fluent.xaml"];
		foreach (var key in new[] { "Frame", "NavigationWindow", "FrameNavigationButtonJournalEntryStyle",
			"JournalEntryUnifiedViewConverter", "DefaultResizeGripStyle" })
			Assert.DoesNotContain(skipped, s => s.StartsWith(key + " => ", StringComparison.Ordinal));
		Assert.IsType<JournalEntryUnifiedViewConverter>(dictionary["JournalEntryUnifiedViewConverter"]);
		Assert.IsType<Style>(dictionary[typeof(Frame)]);
		Assert.IsType<Style>(dictionary[typeof(NavigationWindow)]);
	});

	[Fact]
	public void The_Fluent_Frame_with_visible_navigation_UI_builds_its_journal_template() => Run(() =>
	{
		var dictionary = Load();
		var app = new Application();
		try
		{
			app.Resources.MergedDictionaries.Add(dictionary);
			var frame = new Frame { NavigationUIVisibility = NavigationUIVisibility.Visible };
			frame.Style = Assert.IsType<Style>(frame.TryFindResource(typeof(Frame)));
			frame.Navigate("one");
			frame.Navigate("two");
			Assert.NotNull(frame.Template);
			Assert.True(frame.CanGoBack);
		}
		finally { Application.ResetCurrentForTests(); }
	});

	[Fact]
	public void The_Fluent_Window_style_stays_skipped_until_its_background_triggers_can_run() => Run(() =>
	{
		var dictionary = Load();
		Assert.False(dictionary.Contains(typeof(Window)));
		Assert.False(dictionary.Contains("DefaultWindowStyle"));
		Assert.Contains(FluentTheme.Skipped["Fluent.xaml"], s => s.StartsWith("DefaultWindowStyle => ", StringComparison.Ordinal));
		Assert.IsType<Style>(dictionary[typeof(NavigationWindow)]);
	});

	[Fact]
	public void The_Fluent_NavigationWindow_template_builds() => Run(() =>
	{
		var dictionary = Load();
		var app = new Application();
		try
		{
			app.Resources.MergedDictionaries.Add(dictionary);
			var window = new NavigationWindow();
			window.Style = Assert.IsType<Style>(window.TryFindResource(typeof(NavigationWindow)));
			Assert.NotNull(window.Template);
			window.Navigate("one");
			window.Navigate("two");
			Assert.True(window.CanGoBack);
		}
		finally { Application.ResetCurrentForTests(); }
	});
}
