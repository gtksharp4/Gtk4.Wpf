using Gtk4.WinUI.Tests;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Xunit;
using Muxc = Microsoft.UI.Xaml.Controls;

namespace Gtk4.Uwp.Tests;

/// <summary>The WinUI 2 controls (<c>Microsoft.UI.Xaml.Controls</c>, "Muxc") on the UWP layer.</summary>
public sealed class WinUI2Tests : GtkTestBase
{
	[Fact]
	public void The_WinUI2_controls_derive_from_the_UWP_bases()
	{
		Assert.True(typeof(Control).IsAssignableFrom(typeof(Muxc.NumberBox)));
		Assert.True(typeof(Control).IsAssignableFrom(typeof(Muxc.InfoBar)));
		Assert.True(typeof(Control).IsAssignableFrom(typeof(Muxc.TabView)));
		Assert.True(typeof(ContentControl).IsAssignableFrom(typeof(Muxc.NavigationView)));
		Assert.NotEqual(typeof(NavigationView), typeof(Muxc.NavigationView));
		Assert.IsAssignableFrom<ResourceDictionary>(new Muxc.XamlControlsResources());
	}

	[Fact]
	public void A_page_with_NavigationView_TabView_InfoBar_and_NumberBox_renders()
	{
		Run(() =>
		{
			var panel = new StackPanel { Spacing = 8 };
			var info = new Muxc.InfoBar { Title = "Saved", Message = "All done", IsOpen = true };
			var number = new Muxc.NumberBox { Value = 5, Minimum = 0, Maximum = 10, Header = "Count" };
			var tabs = new Muxc.TabView { Height = 80 };
			tabs.TabItems.Add(new Muxc.TabViewItem { Header = "One", Content = new TextBlock { Text = "first" } });
			tabs.TabItems.Add(new Muxc.TabViewItem { Header = "Two", Content = new TextBlock { Text = "second" } });
			var nav = new Muxc.NavigationView { Height = 160, PaneDisplayMode = Muxc.NavigationViewPaneDisplayMode.Left };
			nav.MenuItems.Add(new Muxc.NavigationViewItem { Content = "Home" });
			nav.MenuItems.Add(new Muxc.NavigationViewItem { Content = "Settings" });
			nav.Content = new TextBlock { Text = "content" };
			panel.Children.Add(info);
			panel.Children.Add(number);
			panel.Children.Add(tabs);
			panel.Children.Add(nav);

			var page = new Page { Width = 500, Height = 500, Content = panel };
			page.Resources.MergedDictionaries.Add(new Muxc.XamlControlsResources());
			var window = Window.Current;
			window.NoActivate = true;
			window.Content = page;
			window.Activate();
			try
			{
				Assert.True(Pump(() => page.Peer.IsLoaded && number.ActualWidth > 0 && nav.ActualWidth > 0),
					"The page was not shown and laid out.");
				Assert.True(info.ActualHeight > 0, "InfoBar has no size.");
				Assert.True(number.ActualHeight > 0, "NumberBox has no size.");
				Assert.True(tabs.ActualHeight > 0, "TabView has no size.");
				Assert.True(nav.ActualHeight > 0, "NavigationView has no size.");
				Assert.Equal(2, tabs.TabItems.Count);
				Assert.Equal(5, number.Value);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void XamlControlsResources_provides_Fluent_resources_through_the_merged_dictionary()
	{
		Run(() =>
		{
			var resources = new Muxc.XamlControlsResources();
			Assert.True(resources.Count > 0 || resources.MergedDictionaries.Count > 0, "XamlControlsResources is empty.");
			var button = new Button { Content = "x" };
			var page = new Page { Width = 200, Height = 100, Content = button };
			page.Resources.MergedDictionaries.Add(resources);
			Assert.True(page.Resources.TryGetValue("TextFillColorPrimaryBrush", out object? brush), "Fluent brush not found.");
			Assert.IsType<Windows.UI.Xaml.Media.SolidColorBrush>(brush);
		});
	}

	[Fact]
	public void A_compiled_XAML_page_with_muxc_types_renders()
	{
		Run(() =>
		{
			var page = new Xaml.MuxcPage();
			var window = Window.Current;
			window.NoActivate = true;
			window.Content = page;
			window.Activate();
			try
			{
				Assert.True(Pump(() => page.Peer.IsLoaded && El<FrameworkElement>(page, "Ring").ActualWidth > 0 && El<FrameworkElement>(page, "Nav").ActualWidth > 0),
					"The page was not shown and laid out.");
				Assert.True(El<FrameworkElement>(page, "Bar").ActualWidth > 0, "ProgressBar has no size.");
				Assert.True(El<FrameworkElement>(page, "Info").ActualHeight > 0, "InfoBar has no size.");
				Assert.True(El<FrameworkElement>(page, "Number").ActualHeight > 0, "NumberBox has no size.");
				Assert.True(El<FrameworkElement>(page, "Repeater").ActualHeight > 0, "ItemsRepeater has no size.");
				Assert.IsType<Muxc.StackLayout>(El<Muxc.ItemsRepeater>(page, "Repeater").Layout);
				Assert.IsType<Microsoft.UI.Xaml.Media.AcrylicBrush>(page.Resources["PanelAcrylic"]);
			}
			finally
			{
				window.Close();
			}
		});
	}

	static object Res(Muxc.XamlControlsResources resources, string key) =>
		resources.TryGetValue(key, out object? value) ? value : null!;

	[Fact]
	public void UseCompactResources_writes_and_removes_the_compact_sizes()
	{
		Run(() =>
		{
			var resources = new Muxc.XamlControlsResources();
			Assert.False(resources.ContainsKey("CheckBoxHeight"));
			resources.UseCompactResources = true;
			Assert.Equal(24.0, Res(resources, "CheckBoxHeight"));
			Assert.Equal(new Thickness(11, 3, 11, 4), Res(resources, "ButtonPadding"));
			resources.UseCompactResources = false;
			Assert.False(resources.ContainsKey("CheckBoxHeight"));
			Assert.False(resources.ContainsKey("ButtonPadding"));
		});
	}

	[Fact]
	public void UseCompactResources_makes_a_CheckBox_shorter_and_a_Button_padding_smaller()
	{
		Run(() =>
		{
			double Height(bool compact)
			{
				var button = new CheckBox { Content = "Compact" };
				var page = new Page { Width = 300, Height = 200 };
				page.Resources.MergedDictionaries.Add(new Muxc.XamlControlsResources { UseCompactResources = compact });
				page.Content = button;
				var window = Window.Current;
				window.NoActivate = true;
				window.Content = page;
				window.Activate();
				try
				{
					Assert.True(Pump(() => page.Peer.IsLoaded && button.ActualHeight > 0), "Not laid out.");
					return button.ActualHeight;
				}
				finally
				{
					window.Close();
				}
			}

			var normal = Height(false);
			var compact = Height(true);
			Assert.True(compact < normal, $"Compact {compact} is not shorter than {normal}.");
			var b = new Button();
			var p = new Page();
			p.Resources.MergedDictionaries.Add(new Muxc.XamlControlsResources { UseCompactResources = true });
			p.Content = b;
			Window.Current.NoActivate = true;
			Window.Current.Content = p;
			Window.Current.Activate();
			try
			{
				Assert.True(Pump(() => p.Peer.IsLoaded), "Not loaded.");
				Assert.Equal(new Thickness(11, 3, 11, 4), b.Padding);
			}
			finally
			{
				Window.Current.Close();
			}
		});
	}

	[Fact]
	public void The_old_style_versions_select_the_smaller_corner_radii()
	{
		Run(() =>
		{
			var resources = new Muxc.XamlControlsResources();
			Assert.False(resources.ContainsKey("ControlCornerRadius"));
			resources.Version = Muxc.StylesVersion.WinUI_2dot5;
			Assert.Equal(new CornerRadius(2), Res(resources, "ControlCornerRadius"));
			resources.Version = Muxc.StylesVersion.Latest;
			Assert.False(resources.ContainsKey("ControlCornerRadius"));
			resources.ControlsResourcesVersion = Muxc.ControlsResourcesVersion.Version1;
			Assert.Equal(new CornerRadius(4), Res(resources, "OverlayCornerRadius"));
			resources.ControlsResourcesVersion = Muxc.ControlsResourcesVersion.Version2;
			Assert.False(resources.ContainsKey("OverlayCornerRadius"));
		});
	}

	[Fact]
	public void An_app_key_survives_toggling_the_variants()
	{
		Run(() =>
		{
			var resources = new Muxc.XamlControlsResources();
			var own = new CornerRadius(7);
			resources["ControlCornerRadius"] = own;
			resources.Version = Muxc.StylesVersion.WinUI_2dot5;
			resources.UseCompactResources = true;
			Assert.Equal(own, Res(resources, "ControlCornerRadius"));
			resources.Version = Muxc.StylesVersion.Latest;
			resources.UseCompactResources = false;
			Assert.Equal(own, Res(resources, "ControlCornerRadius"));
		});
	}

	[Fact]
	public void BackdropMaterial_applies_the_theme_fallback_colour_and_keeps_an_app_background()
	{
		Run(() =>
		{
			var page = new Page();
			Muxc.BackdropMaterial.SetApplyToRootOrPageBackground(page, true);
			var brush = Assert.IsType<Windows.UI.Xaml.Media.SolidColorBrush>(page.Background);
			Assert.Equal(0xFF, brush.Color.A);
			Muxc.BackdropMaterial.SetApplyToRootOrPageBackground(page, false);
			Assert.Null(page.Background);

			var own = new Windows.UI.Xaml.Media.SolidColorBrush(Windows.UI.Colors.Red);
			var other = new Page { Background = own };
			Muxc.BackdropMaterial.SetApplyToRootOrPageBackground(other, true);
			Assert.Same(own, other.Background);
		});
	}

	static T El<T>(Page page, string name) where T : class => (T)page.FindName(name);
}
