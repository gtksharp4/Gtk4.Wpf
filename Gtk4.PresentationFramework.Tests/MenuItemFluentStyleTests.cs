#pragma warning disable WPF0001 // ThemeMode is experimental
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Themes;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>The Fluent MenuItem style builds and its Role triggers pick the template (stored, not rendered).</summary>
public class MenuItemFluentStyleTests : WpfGtkTestBase
{
	const string FluentUri = "pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.xaml";

	static ResourceDictionary Load() => new ResourceDictionary { Source = UnitConverters.ParseUri(FluentUri) };

	static bool SkippedMentions(string text) =>
		FluentTheme.Skipped["Fluent.xaml"].Any(s => s.Contains(text, StringComparison.Ordinal));

	[Fact]
	public void The_template_keys_are_stable_and_distinct() => Run(() =>
	{
		var keys = new[]
		{
			MenuItem.TopLevelHeaderTemplateKey, MenuItem.TopLevelItemTemplateKey, MenuItem.SubmenuHeaderTemplateKey,
			MenuItem.SubmenuItemTemplateKey, MenuItem.SeparatorStyleKey,
		};
		Assert.All(keys, Assert.NotNull);
		Assert.Equal(5, keys.Distinct().Count());
		Assert.Same(MenuItem.TopLevelHeaderTemplateKey, MenuItem.TopLevelHeaderTemplateKey);
		Assert.Same(MenuItem.SeparatorStyleKey, MenuItem.SeparatorStyleKey);
	});

	[Fact]
	public void Role_follows_the_parent_and_the_sub_items() => Run(() =>
	{
		var menu = new Menu();
		var file = new MenuItem { Header = "File" };
		var plain = new MenuItem { Header = "Plain" };
		var open = new MenuItem { Header = "Open" };
		var recent = new MenuItem { Header = "Recent" };
		recent.Items.Add(new MenuItem { Header = "a" });
		file.Items.Add(open);
		file.Items.Add(recent);
		menu.Items.Add(file);
		menu.Items.Add(plain);
		_ = menu.Widget;
		Assert.Equal(MenuItemRole.TopLevelHeader, file.Role);
		Assert.Equal(MenuItemRole.TopLevelItem, plain.Role);
		Assert.Equal(MenuItemRole.SubmenuItem, open.Role);
		Assert.Equal(MenuItemRole.SubmenuHeader, recent.Role);
		plain.Items.Add(new MenuItem());
		Assert.Equal(MenuItemRole.TopLevelHeader, plain.Role);
		Assert.Throws<InvalidOperationException>(() => plain.SetValue(MenuItem.RoleProperty, MenuItemRole.SubmenuItem));
	});

	[Fact]
	public void The_Fluent_dictionary_builds_the_MenuItem_entries() => Run(() =>
	{
		var d = Load();
		Assert.IsType<Style>(d["DefaultMenuItemStyle"]);
		Assert.IsType<Style>(d[typeof(MenuItem)]);
		Assert.IsType<ControlTemplate>(d[MenuItem.TopLevelHeaderTemplateKey]);
		Assert.IsType<ControlTemplate>(d[MenuItem.TopLevelItemTemplateKey]);
		Assert.IsType<ControlTemplate>(d[MenuItem.SubmenuHeaderTemplateKey]);
		Assert.IsType<ControlTemplate>(d[MenuItem.SubmenuItemTemplateKey]);
		Assert.IsType<Style>(d[MenuItem.SeparatorStyleKey]);
		Assert.False(SkippedMentions("DefaultMenuItemStyle"));
		Assert.False(SkippedMentions("TemplateKey"));
		Assert.False(SkippedMentions("MenuItem.SeparatorStyleKey"));
	});

	[Fact]
	public void Role_triggers_set_the_Template_and_the_widgets_stay_buttons() => Run(() =>
	{
		var d = Load();
		var app = new Application();
		try
		{
			app.Resources.MergedDictionaries.Add(d);
			var menu = new Menu();
			var file = new MenuItem { Header = "File" };
			var nw = new MenuItem { Header = "New" };
			var save = new MenuItem { Header = "Save" };
			var top = new MenuItem { Header = "Help" };
			file.Items.Add(nw);
			file.Items.Add(save);
			menu.Items.Add(file);
			menu.Items.Add(top);
			int clicks = 0;
			nw.Click += (_, _) => clicks++;
			var host = new System.Windows.Window { Content = menu };
			_ = host.Widget;
			Assert.Same(d[MenuItem.TopLevelHeaderTemplateKey], file.Template);
			Assert.Same(d[MenuItem.SubmenuItemTemplateKey], nw.Template);
			Assert.Same(d[MenuItem.SubmenuItemTemplateKey], save.Template);
			Assert.Same(d[MenuItem.TopLevelItemTemplateKey], top.Template);
			Assert.IsType<Gtk.MenuButton>(file.Widget);
			Assert.IsType<Gtk.Button>(nw.Widget);
			nw.InvokeClick_ForTest();
			Assert.Equal(1, clicks);
		}
		finally { Application.ResetCurrentForTests(); }
	});

	[Fact]
	public void An_EventSetter_in_a_style_based_on_DefaultMenuItemStyle_still_raises_Click() => Run(() =>
	{
		var d = Load();
		var app = new Application();
		try
		{
			app.Resources.MergedDictionaries.Add(d);
			int clicks = 0;
			var style = new Style(typeof(MenuItem)) { BasedOn = (Style)d["DefaultMenuItemStyle"]! };
			style.Setters.Add(new EventSetter(MenuItem.ClickEvent, new RoutedEventHandler((_, _) => clicks++)));
			var item = new MenuItem { Header = "New", Style = style };
			var menu = new Menu();
			menu.Items.Add(item);
			_ = menu.Widget;
			item.InvokeClick_ForTest();
			Assert.Equal(1, clicks);
			Assert.Same(d[MenuItem.TopLevelItemTemplateKey], item.Template);
		}
		finally { Application.ResetCurrentForTests(); }
	});
}
