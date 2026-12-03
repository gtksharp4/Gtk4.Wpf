using System;
using System.Collections.Generic;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;
using WpfC = System.Windows.Controls;
using WpfM = System.Windows.Media;

namespace Gtk4.WinUI.Tests;

public class ThemeTests : GtkTestBase
{
	static void InApp(ApplicationTheme theme, Action<HelloApplication> body) =>
		Application.Start(p => new HelloApplication { RequestedTheme = theme, Launched = a => { body(a); a.Exit(); } });

	static Color ColorOf(object brush) => ((SolidColorBrush)brush).Color;

	[Fact]
	public void The_Fluent_colours_and_brushes_resolve_per_theme_without_being_defined()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var resources = app.Resources;
			Assert.Equal(Color.FromArgb(0xE4, 0, 0, 0), ColorOf(resources["TextFillColorPrimaryBrush"]));
			Assert.Equal(Color.FromArgb(0xFF, 0xF3, 0xF3, 0xF3), (Color)resources["SolidBackgroundFillColorBase"]);
			Assert.Equal(Color.FromArgb(0xFF, 0, 0x78, 0xD4), (Color)resources["SystemAccentColor"]);
			Assert.NotNull(resources["CardBackgroundFillColorDefaultBrush"]);
			Assert.NotNull(resources["ControlFillColorDefaultBrush"]);
			Assert.NotNull(resources["CardStrokeColorDefaultBrush"]);
			Assert.NotNull(resources["TextFillColorSecondaryBrush"]);
			Assert.NotNull(resources["AccentFillColorDefaultBrush"]);
			Assert.NotNull(resources["SystemControlForegroundBaseHighBrush"]);
			Assert.NotNull(resources["ApplicationPageBackgroundThemeBrush"]);
			Assert.IsType<FontFamily>(resources["ContentControlThemeFontFamily"]);
			Assert.Equal(14.0, resources["ControlContentThemeFontSize"]);
			Assert.False(resources.ContainsKey("NoSuchFluentKey"));
		}));
		Run(() => InApp(ApplicationTheme.Dark, app =>
		{
			Assert.Equal(Colors.White, ColorOf(app.Resources["TextFillColorPrimaryBrush"]));
			Assert.Equal(Color.FromArgb(0xFF, 0x20, 0x20, 0x20), (Color)app.Resources["SolidBackgroundFillColorBase"]);
			Assert.Equal(Color.FromArgb(0xFF, 0x4C, 0xC2, 0xFF), ColorOf(app.Resources["AccentFillColorDefaultBrush"]));
		}));
	}

	[Fact]
	public void An_own_application_resource_wins_over_the_Fluent_fallback()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			app.Resources = new ResourceDictionary { ["TextFillColorPrimaryBrush"] = "mine" };
			Assert.Equal("mine", app.Resources["TextFillColorPrimaryBrush"]);
			Assert.NotNull(app.Resources["TextFillColorSecondaryBrush"]);
		}));
	}

	[Fact]
	public void XamlControlsResources_carries_the_theme_dictionaries()
	{
		var controls = new XamlControlsResources();
		Assert.True(controls.ThemeDictionaries.ContainsKey("Default"));
		Assert.True(controls.ThemeDictionaries.ContainsKey("Light"));
		var merged = new ResourceDictionary();
		merged.MergedDictionaries.Add(controls);
		Assert.Equal(Color.FromArgb(0xE4, 0, 0, 0), ColorOf(merged["TextFillColorPrimaryBrush"]));
		Run(() => InApp(ApplicationTheme.Dark, app =>
		{
			var dark = new ResourceDictionary();
			dark.MergedDictionaries.Add(new XamlControlsResources());
			Assert.Equal(Colors.White, ColorOf(dark["TextFillColorPrimaryBrush"]));
		}));
	}

	[Fact]
	public void ActualTheme_is_the_requested_theme_else_the_parent_else_the_application()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var root = new StackPanel();
			var child = new TextBlock();
			root.Children.Add(child);
			Assert.Equal(ElementTheme.Light, child.ActualTheme);
			root.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(ElementTheme.Dark, root.ActualTheme);
			Assert.Equal(ElementTheme.Dark, child.ActualTheme);
			child.RequestedTheme = ElementTheme.Light;
			Assert.Equal(ElementTheme.Light, child.ActualTheme);
			child.RequestedTheme = ElementTheme.Default;
			Assert.Equal(ElementTheme.Dark, child.ActualTheme);
			Assert.Equal(ElementTheme.Default, child.RequestedTheme);
		}));
	}

	[Fact]
	public void ActualThemeChanged_fires_once_per_change_down_the_tree_and_not_when_unchanged()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var root = new StackPanel();
			var middle = new StackPanel();
			var leaf = new Button();
			root.Children.Add(middle);
			middle.Children.Add(leaf);
			var log = new List<string>();
			root.ActualThemeChanged += (s, a) => log.Add("root:" + s.ActualTheme);
			leaf.ActualThemeChanged += (s, a) => log.Add("leaf:" + s.ActualTheme);
			root.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(new[] { "root:Dark", "leaf:Dark" }, log);
			root.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(2, log.Count);
			middle.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(2, log.Count);
			// The middle pins the subtree to Dark: the leaf does not follow the root back to Light.
			root.RequestedTheme = ElementTheme.Default;
			Assert.Equal(new[] { "root:Dark", "leaf:Dark", "root:Light" }, log);
			root.RequestedTheme = ElementTheme.Light;
			Assert.Equal(3, log.Count);
			middle.RequestedTheme = ElementTheme.Default;
			Assert.Equal(new[] { "root:Dark", "leaf:Dark", "root:Light", "leaf:Light" }, log);
		}));
	}

	[Fact]
	public void Attaching_an_element_to_a_themed_parent_raises_ActualThemeChanged()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var dark = new StackPanel { RequestedTheme = ElementTheme.Dark };
			var child = new Button();
			ElementTheme? seen = null;
			child.ActualThemeChanged += (s, a) => seen = s.ActualTheme;
			dark.Children.Add(child);
			Assert.Equal(ElementTheme.Dark, seen);
			dark.Children.Remove(child);
		}));
	}

	[Fact]
	public void Application_RequestedTheme_reaches_the_observing_elements_and_the_resource_lookup()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var themed = new ResourceDictionary();
			themed.ThemeDictionaries["Light"] = new ResourceDictionary { ["k"] = "light" };
			themed.ThemeDictionaries["Dark"] = new ResourceDictionary { ["k"] = "dark" };
			var element = new Button();
			var window = new Window { Content = new StackPanel { Children = { element } } };
			var seen = new List<ElementTheme>();
			element.ActualThemeChanged += (s, a) => seen.Add(s.ActualTheme);
			Assert.Equal("light", themed["k"]);
			app.RequestedTheme = ApplicationTheme.Dark;
			Assert.Equal(new[] { ElementTheme.Dark }, seen);
			Assert.Equal("dark", themed["k"]);
			Assert.Equal(ElementTheme.Dark, element.ActualTheme);
			app.RequestedTheme = ApplicationTheme.Dark;
			Assert.Single(seen);
			GC.KeepAlive(window);
		}));
	}

	// The pattern the generator emits for <Button Background="{ThemeResource Brush}"/>.
	static object Lookup(string key, params object[] scopes)
	{
		foreach (var scope in scopes)
		{
			var rd = scope as ResourceDictionary ?? (scope as FrameworkElement)?.Resources;
			if (rd != null && rd.TryGetValue(key, out var found)) return found;
		}
		if (Application.Current.Resources.TryGetValue(key, out var fromApp)) return fromApp;
		throw new KeyNotFoundException(key);
	}

	[Fact]
	public void A_ThemeResource_handler_resolves_against_the_elements_own_theme()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var page = new StackPanel();
			page.Resources.ThemeDictionaries["Light"] = new ResourceDictionary { ["Fill"] = new SolidColorBrush(Colors.White) };
			page.Resources.ThemeDictionaries["Dark"] = new ResourceDictionary { ["Fill"] = new SolidColorBrush(Colors.Black) };
			var button = new Button();
			page.Children.Add(button);
			button.Background = (Brush)Lookup("Fill", page);
			button.ActualThemeChanged += (s, a) => ((Button)s).Background = (Brush)Lookup("Fill", page);
			Assert.Equal(Colors.White, ColorOf(button.Background));
			// Only the subtree is dark: the application and the lookup outside the handler stay light.
			page.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Colors.Black, ColorOf(button.Background));
			Assert.Equal(ApplicationTheme.Light, app.RequestedTheme);
			Assert.Equal(Colors.White, ColorOf(page.Resources["Fill"]));
			page.RequestedTheme = ElementTheme.Light;
			Assert.Equal(Colors.White, ColorOf(button.Background));
			app.RequestedTheme = ApplicationTheme.Dark;
			Assert.Equal(Colors.White, ColorOf(button.Background));
		}));
	}

	[Fact]
	public void A_ThemeResource_for_a_Fluent_key_follows_the_theme()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var block = new Button();
			block.Foreground = (Brush)Lookup("TextFillColorPrimaryBrush");
			block.ActualThemeChanged += (s, a) => ((Button)s).Foreground = (Brush)Lookup("TextFillColorPrimaryBrush");
			Assert.Equal(Color.FromArgb(0xE4, 0, 0, 0), ColorOf(block.Foreground));
			block.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Colors.White, ColorOf(block.Foreground));
		}));
	}

	static Color Effective(FrameworkElement e) => ((WpfM.SolidColorBrush)((WpfC.TextBlock)e.Peer).Foreground!).Color
		is var c ? Color.FromArgb(c.A, c.R, c.G, c.B) : default;

	[Fact]
	public void A_TextBlock_without_a_Foreground_inherits_the_theme_text_brush_and_keeps_a_set_one()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var panel = new StackPanel();
			var plain = new TextBlock { Text = "a" };
			var red = new TextBlock { Text = "b", Foreground = new SolidColorBrush(Colors.Red) };
			panel.Children.Add(plain);
			panel.Children.Add(red);
			var window = new Window { Content = panel };
			Assert.Equal(Color.FromArgb(0xE4, 0, 0, 0), Effective(plain));
			panel.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Colors.White, Effective(plain));
			Assert.Equal(Colors.Red, Effective(red));
			panel.RequestedTheme = ElementTheme.Default;
			Assert.Equal(Color.FromArgb(0xE4, 0, 0, 0), Effective(plain));
			app.RequestedTheme = ApplicationTheme.Dark;
			Assert.Equal(Colors.White, Effective(plain));
			GC.KeepAlive(window);
		}));
	}

	[Fact]
	public void A_TextBlock_in_a_Button_inherits_the_Button_Foreground()
	{
		Run(() => InApp(ApplicationTheme.Dark, app =>
		{
			var text = new TextBlock { Text = "OK" };
			var button = new Button { Foreground = new SolidColorBrush(Colors.Red), Content = text };
			var window = new Window { Content = button };
			_ = button.Peer.Widget;
			Assert.Equal(Colors.Red, Effective(text));
			GC.KeepAlive(window);
		}));
	}

	[Fact]
	public void The_ThemeResource_pattern_with_RequestedTheme_set_first_resolves_to_the_elements_theme()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var page = new Grid();
			page.Resources.ThemeDictionaries["Light"] = new ResourceDictionary { ["B"] = new SolidColorBrush(Colors.White) };
			page.Resources.ThemeDictionaries["Dark"] = new ResourceDictionary { ["B"] = new SolidColorBrush(Colors.Black) };
			// What the generator emits for <Grid RequestedTheme="Dark" Background="{ThemeResource B}"/>: the
			// property and its handler first, RequestedTheme last.
			var t = (Brush)Lookup("B", page);
			page.Background = t;
			page.ActualThemeChanged += (s, a) =>
			{
				var o = (Grid)s;
				if (Equals(o.Background, t)) { t = (Brush)Lookup("B", page); o.Background = t; }
			};
			page.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Colors.Black, ColorOf(page.Background));
		}));
	}

	[Fact]
	public void A_value_set_in_code_survives_a_theme_change_of_the_guarded_handler()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var page = new Grid();
			page.Resources.ThemeDictionaries["Light"] = new ResourceDictionary { ["B"] = new SolidColorBrush(Colors.White) };
			page.Resources.ThemeDictionaries["Dark"] = new ResourceDictionary { ["B"] = new SolidColorBrush(Colors.Black) };
			var t = (Brush)Lookup("B", page);
			page.Background = t;
			page.ActualThemeChanged += (s, a) =>
			{
				var o = (Grid)s;
				if (Equals(o.Background, t)) { t = (Brush)Lookup("B", page); o.Background = t; }
			};
			var mine = new SolidColorBrush(Colors.Red);
			page.Background = mine;
			page.RequestedTheme = ElementTheme.Dark;
			Assert.Same(mine, page.Background);
		}));
	}

	[Fact]
	public void The_ActualTheme_property_value_agrees_with_the_ActualTheme_getter()
	{
		Run(() => InApp(ApplicationTheme.Dark, app =>
		{
			var block = new TextBlock();
			Assert.Equal(ElementTheme.Dark, block.ActualTheme);
			Assert.Equal(ElementTheme.Dark, (ElementTheme)block.GetValue(FrameworkElement.ActualThemeProperty));
		}));
	}

	[Fact]
	public void The_window_surface_follows_the_application_theme()
	{
		Run(() => InApp(ApplicationTheme.Light, app =>
		{
			var window = new Window();
			Color Surface() => ((WpfM.SolidColorBrush)window.Peer.Background!).Color
				is var c ? Color.FromArgb(c.A, c.R, c.G, c.B) : default;
			Assert.Equal(Color.FromArgb(0xFF, 0xF3, 0xF3, 0xF3), Surface());
			app.RequestedTheme = ApplicationTheme.Dark;
			Assert.Equal(Color.FromArgb(0xFF, 0x20, 0x20, 0x20), Surface());
		}));
	}

	[Fact]
	public void ActualTheme_is_Light_without_an_application()
	{
		Run(() =>
		{
			Assert.Equal(ElementTheme.Light, new Button().ActualTheme);
			Assert.Equal(ElementTheme.Dark, new Button { RequestedTheme = ElementTheme.Dark }.ActualTheme);
		});
	}
}
