#pragma warning disable WPF0001 // ThemeMode is experimental
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Themes;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>The layer's PresentationFramework.Fluent theme dictionary (the .NET 9 Fluent resource keys).</summary>
public class FluentThemeTests : WpfGtkTestBase
{
	const string FluentUri = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.xaml";

	static ResourceDictionary Load(string uri = FluentUri) =>
		new ResourceDictionary { Source = UnitConverters.ParseUri(uri) };

	[Fact]
	public void Fluent_dictionary_supplies_the_corner_radius_variables() => Run(() =>
	{
		var dictionary = Load();
		Assert.Equal(new CornerRadius(4), dictionary["ControlCornerRadius"]);
		Assert.Equal(new CornerRadius(8), dictionary["OverlayCornerRadius"]);
		Assert.Equal(new CornerRadius(8), dictionary["PopupCornerRadius"]);
	});

	[Fact]
	public void Fluent_dictionary_supplies_the_light_colours_and_brushes() => Run(() =>
	{
		var dictionary = Load();
		Assert.Equal(Color.FromArgb(0xE4, 0, 0, 0), ((SolidColorBrush)dictionary["TextFillColorPrimaryBrush"]!).Color);
		Assert.Equal(Color.FromArgb(0xFF, 0xFA, 0xFA, 0xFA), (Color)dictionary["ApplicationBackgroundColor"]!);
		Assert.IsType<Style>(dictionary["DefaultButtonStyle"]);
		Assert.IsType<Style>(dictionary["BodyTextBlockStyle"]);
		Assert.Equal("Segoe Fluent Icons, Segoe MDL2 Assets", ((FontFamily)dictionary["SymbolThemeFontFamily"]!).Source);
	});

	[Fact]
	public void Accent_brushes_resolve_through_the_system_accent_colours() => Run(() =>
	{
		var dictionary = Load();
		Assert.Equal(SystemColors.AccentColorDark1, ((SolidColorBrush)dictionary["AccentFillColorDefaultBrush"]!).Color);
		Assert.Equal(SystemColors.AccentColor, (Color)dictionary["SystemAccentColor"]!);
	});

	[Fact]
	public void The_Dark_variant_has_the_dark_colours() => Run(() =>
	{
		var dictionary = Load(FluentUri.Replace("Fluent.xaml", "Fluent.Dark.xaml"));
		Assert.Equal(Color.FromRgb(0xFF, 0xFF, 0xFF), ((SolidColorBrush)dictionary["TextFillColorPrimaryBrush"]!).Color);
		Assert.Equal(new CornerRadius(4), dictionary["ControlCornerRadius"]);
	});

	[Fact]
	public void The_unqualified_dictionary_follows_the_application_ThemeMode() => Run(() =>
	{
		var app = Application.Current ?? new Application();
		app.ThemeMode = ThemeMode.Dark;
		try
		{
			Assert.Equal(Color.FromRgb(0xFF, 0xFF, 0xFF),
				((SolidColorBrush)Load()["TextFillColorPrimaryBrush"]!).Color);
		}
		finally { app.ThemeMode = ThemeMode.None; }
	});

	[Fact]
	public void Key_less_styles_are_registered_by_type_and_the_five_former_skips_now_build() => Run(() =>
	{
		var dictionary = Load();
		Assert.IsType<Style>(dictionary[typeof(Label)]);
		Assert.IsType<Style>(dictionary[typeof(Button)]);
		Assert.IsType<Style>(dictionary[typeof(ScrollViewer)]);
		foreach (var type in new[] { "ScrollViewer", "ProgressBar", "RadioButton", "TabControl", "DatePicker" })
			Assert.DoesNotContain(FluentTheme.Skipped["Fluent.xaml"],
				s => s.StartsWith(type + " => ", StringComparison.Ordinal));
		var app = new Application();
		try
		{
			app.Resources.MergedDictionaries.Add(dictionary);
			Assert.IsType<Style>(new Border().TryFindResource(typeof(ScrollViewer)));
		}
		finally { Application.ResetCurrentForTests(); }
	});

	[Fact]
	public void A_style_whose_trigger_sets_an_unbuildable_template_is_skipped() => Run(() =>
	{
		// The Slider style sets Template only from its Orientation triggers, and those templates need TickBar. A Slider
		// inside a Fluent app must fall back to the native one, not throw.
		var dictionary = Load();

		Assert.Contains(FluentTheme.Skipped["Fluent.xaml"], s => s.StartsWith("Slider => ", StringComparison.Ordinal));
		Assert.False(dictionary.Contains(typeof(System.Windows.Controls.Slider)));
		var app = new Application();
		try
		{
			app.Resources.MergedDictionaries.Add(dictionary);
			var slider = new System.Windows.Controls.Slider();
			Assert.Null(slider.TryFindResource(typeof(System.Windows.Controls.Slider)));
			slider.Measure(new Size(100, 30));
			Assert.Null(slider.Template);
			Assert.IsType<Gtk.Scale>(slider.Widget);
		}
		finally { Application.ResetCurrentForTests(); }
	});

	[Fact]
	public void The_MenuItem_style_is_kept_although_its_role_templates_do_not_build() => Run(() =>
	{
		// MenuItem stores a style-set Template without building it, so its Role templates are not probed.
		Load();

		Assert.DoesNotContain(FluentTheme.Skipped["Fluent.xaml"], s => s.StartsWith("MenuItem => ", StringComparison.Ordinal));
	});

	[Fact]
	public void The_skip_analysis_runs_once_per_file_not_once_per_load() => Run(() =>
	{
		Load();
		Load(FluentUri.Replace("Fluent.xaml", "Fluent.Dark.xaml"));
		int runs = FluentTheme.AnalysisRuns;
		var again = Load();
		Load(FluentUri.Replace("Fluent.xaml", "Fluent.Dark.xaml"));
		Load(FluentUri.Replace("Fluent.xaml", "Fluent.Dark.xaml"));
		Assert.Equal(runs, FluentTheme.AnalysisRuns);
		Assert.Equal(new CornerRadius(4), again["ControlCornerRadius"]);
		Assert.Equal("Segoe Fluent Icons, Segoe MDL2 Assets", ((FontFamily)again["SymbolThemeFontFamily"]!).Source);
	});

	[Fact]
	public void Setting_ThemeMode_without_changing_Light_or_Dark_keeps_the_merged_dictionary() => Run(() =>
	{
		var app = Application.Current ?? new Application();
		app.ThemeMode = ThemeMode.None;
		var merged = Load();
		app.Resources.MergedDictionaries.Add(merged);
		try
		{
			var brush = merged["TextFillColorPrimaryBrush"];
			app.ThemeMode = ThemeMode.Light;
			app.ThemeMode = ThemeMode.System;
			Assert.Same(brush, merged["TextFillColorPrimaryBrush"]);
			app.ThemeMode = ThemeMode.Dark;
			Assert.NotSame(brush, merged["TextFillColorPrimaryBrush"]);
		}
		finally
		{
			app.Resources.MergedDictionaries.Remove(merged);
			app.ThemeMode = ThemeMode.None;
		}
	});

	[Fact]
	public void Changing_ThemeMode_reloads_a_merged_Fluent_dictionary() => Run(() =>
	{
		var app = Application.Current ?? new Application();
		var merged = Load();
		app.Resources.MergedDictionaries.Add(merged);
		try
		{
			Assert.Equal(Color.FromArgb(0xE4, 0, 0, 0), ((SolidColorBrush)merged["TextFillColorPrimaryBrush"]!).Color);
			app.ThemeMode = ThemeMode.Dark;
			Assert.Equal(Color.FromRgb(0xFF, 0xFF, 0xFF), ((SolidColorBrush)merged["TextFillColorPrimaryBrush"]!).Color);
			app.ThemeMode = ThemeMode.Light;
			Assert.Equal(Color.FromArgb(0xE4, 0, 0, 0), ((SolidColorBrush)merged["TextFillColorPrimaryBrush"]!).Color);
		}
		finally
		{
			app.Resources.MergedDictionaries.Remove(merged);
			app.ThemeMode = ThemeMode.None;
		}
	});

	[Theory]
	[InlineData("pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.xaml", true, null)]
	[InlineData("pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.Light.xaml", true, false)]
	[InlineData("pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.Dark.xaml", true, true)]
	[InlineData("pack://application:,,,/MyApp;component/Themes/Fluent.xaml", false, null)]
	[InlineData("pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.HC.xaml", false, null)]
	[InlineData("Themes/Fluent.xaml", false, null)]
	public void Only_the_Fluent_assembly_uris_are_claimed(string uri, bool claimed, bool? dark)
	{
		Assert.Equal(claimed, FluentTheme.IsFluentUri(UnitConverters.ParseUri(uri), out bool? actualDark));
		if (claimed) Assert.Equal(dark, actualDark);
	}

	[Fact]
	public void The_ScrollBar_style_is_kept_now_that_Track_exists() => Run(() =>
	{
		var dictionary = Load();

		Assert.DoesNotContain(FluentTheme.Skipped["Fluent.xaml"], s => s.StartsWith("ScrollBar => ", StringComparison.Ordinal));
		Assert.IsType<Style>(dictionary[typeof(System.Windows.Controls.Primitives.ScrollBar)]);
	});

	[Theory]
	[InlineData(Orientation.Vertical)]
	[InlineData(Orientation.Horizontal)]
	public void A_ScrollBar_gets_the_Fluent_template_with_a_Track_and_stays_native(Orientation orientation) => Run(() =>
	{
		var app = new Application();
		try
		{
			app.Resources.MergedDictionaries.Add(Load());
			var bar = new System.Windows.Controls.Primitives.ScrollBar { Orientation = orientation, Maximum = 10 };
			bar.Style = Assert.IsType<Style>(bar.TryFindResource(typeof(System.Windows.Controls.Primitives.ScrollBar)));

			Assert.NotNull(bar.Template);
			Assert.True(bar.Template!.IsThemeTemplate);
			var track = Assert.IsType<System.Windows.Controls.Primitives.Track>(bar.Track);
			Assert.NotNull(track.Thumb);
			Assert.NotNull(track.DecreaseRepeatButton);
			Assert.NotNull(track.IncreaseRepeatButton);
			Assert.Equal(orientation, track.Orientation);
			Assert.Equal(10, track.Maximum);
			Assert.IsType<Gtk.Scrollbar>(bar.Widget);
		}
		finally { Application.ResetCurrentForTests(); }
	});

	[Fact]
	public void Fluent_ScrollViewer_templates_build_with_styled_ScrollBars() => Run(() =>
	{
		var app = new Application();
		try
		{
			app.Resources.MergedDictionaries.Add(Load());
			var viewer = new ScrollViewer { Content = new Border { Height = 400 } };
			viewer.Style = Assert.IsType<Style>(viewer.TryFindResource(typeof(ScrollViewer)));
			Assert.NotNull(viewer.Template);
			foreach (var (name, orientation) in new[]
			{
				("PART_VerticalScrollBar", Orientation.Vertical),
				("PART_HorizontalScrollBar", Orientation.Horizontal),
			})
			{
				var bar = Assert.IsType<System.Windows.Controls.Primitives.ScrollBar>(viewer.Template!.FindName(name, viewer));
				Assert.NotNull(bar.Template);
				Assert.True(bar.Template!.IsThemeTemplate, name + " did not get the Fluent template");
				var track = Assert.IsType<System.Windows.Controls.Primitives.Track>(bar.Track);
				Assert.Equal(orientation, track.Orientation);
				Assert.Equal(bar.ViewportSize, track.ViewportSize);
			}
		}
		finally { Application.ResetCurrentForTests(); }
	});

	[Theory]
	[InlineData(Orientation.Vertical)]
	[InlineData(Orientation.Horizontal)]
	public void A_Fluent_ScrollBar_slot_is_the_native_bars_thickness_and_never_overflowed(Orientation orientation) =>
		Run(() =>
		{
			var app = new Application();
			var window = new Window { Width = 300, Height = 300 };
			try
			{
				app.Resources.MergedDictionaries.Add(Load());
				var bar = new System.Windows.Controls.Primitives.ScrollBar
				{
					Orientation = orientation, Maximum = 100, ViewportSize = 20,
				};
				var host = new Grid();
				host.Children.Add(bar);
				bar.HorizontalAlignment = orientation == Orientation.Vertical ? HorizontalAlignment.Right : HorizontalAlignment.Stretch;
				bar.VerticalAlignment = orientation == Orientation.Vertical ? VerticalAlignment.Stretch : VerticalAlignment.Bottom;
				window.Content = host;
				window.Show();
				Assert.True(Gtk4.PresentationFramework.Tests.Lifecycle.GtkPump.Until(() => bar.IsLoaded && bar.ActualWidth > 0));
				Gtk4.PresentationFramework.Tests.Lifecycle.GtkPump.For(100);

				Assert.IsType<Style>(bar.Style);
				double thickness = orientation == Orientation.Vertical ? bar.ActualWidth : bar.ActualHeight;
				var widget = Assert.IsType<Gtk.Scrollbar>(bar.Widget);
				int native = orientation == Orientation.Vertical ? widget.Width : widget.Height;
				// Gap: Fluent asks for 12 px but the native bar's own minimum (14 px under the default GTK theme) wins, so
				// the slot grows to it. The native bar must fill exactly its slot and never overflow it.
				Assert.Equal(Math.Max(12, native), thickness);
				Assert.InRange(thickness, 12, 14);
			}
			finally
			{
				window.Close();
				Application.ResetCurrentForTests();
			}
		});
}
