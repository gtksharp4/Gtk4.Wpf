using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>ContentTemplate through Expander, InfoBar and NavigationView, and NavigationView.MenuItemTemplate.</summary>
public class ShellTemplateTests : GtkTestBase
{
	static DataTemplate NameTemplate(string prefix = "")
	{
		var template = new DataTemplate();
		template.TreeFactory = _ =>
		{
			var text = new TextBlock();
			text.SetBinding(TextBlock.TextProperty, new Binding
			{
				Path = new PropertyPath("Name"), Converter = new Prefix(prefix),
			});
			return text;
		};
		return template;
	}

	sealed class Prefix : IValueConverter
	{
		readonly string _prefix;

		public Prefix(string prefix)
		{
			_prefix = prefix;
		}

		public object Convert(object value, System.Type targetType, object parameter, string language) =>
			_prefix + value;

		public object ConvertBack(object value, System.Type targetType, object parameter, string language) => value;
	}

	static IEnumerable<DependencyObject> Walk(DependencyObject root)
	{
		yield return root;
		if (root is not FrameworkElement element)
			yield break;
		foreach (var child in element.LogicalChildrenForTests())
			foreach (var d in Walk(child))
				yield return d;
	}

	static string[] Texts(DependencyObject root) =>
		Walk(root).OfType<TextBlock>().Select(t => t.Text).Where(t => !string.IsNullOrEmpty(t)).ToArray();

	[Fact]
	public void Expander_ContentTemplate_and_HeaderTemplate_shape_non_element_values()
	{
		Run(() =>
		{
			var expander = new Expander
			{
				Header = new Person { Name = "head" }, HeaderTemplate = NameTemplate("H:"),
				Content = new Person { Name = "body" }, ContentTemplate = NameTemplate("C:"),
			};
			Assert.Contains("H:head", Texts(expander));
			Assert.Contains("C:body", Texts(expander));
			expander.Content = new Person { Name = "next" };
			Assert.Contains("C:next", Texts(expander));
			expander.HeaderTemplate = NameTemplate("X:");
			Assert.Contains("X:head", Texts(expander));
		});
	}

	[Fact]
	public void InfoBar_ContentTemplate_shapes_a_non_element_Content()
	{
		Run(() =>
		{
			var bar = new InfoBar { Content = new Person { Name = "more" }, ContentTemplate = NameTemplate("T:") };
			Assert.Contains("T:more", Texts(bar));
		});
	}

	[Fact]
	public void NavigationView_ContentTemplate_shapes_a_non_element_Content()
	{
		Run(() =>
		{
			var view = new NavigationView { Content = new Person { Name = "page" }, ContentTemplate = NameTemplate("P:") };
			Assert.Contains("P:page", Texts(view));
		});
	}

	[Fact]
	public void MenuItemTemplate_shows_plain_data_items_and_follows_template_changes()
	{
		Run(() =>
		{
			var view = new NavigationView { MenuItemTemplate = NameTemplate("M:") };
			view.MenuItemsSource = new List<Person> { new Person { Name = "a" }, new Person { Name = "b" } };
			var first = (NavigationViewItem)view.ContainerFromMenuItem(((List<Person>)view.MenuItemsSource)[0]);
			Assert.Contains("M:a", Texts(first));
			Assert.Same(((List<Person>)view.MenuItemsSource)[1], view.MenuItemFromContainer(view.MenuPanel.Children[1]));

			view.MenuItemTemplate = NameTemplate("N:");
			var again = (NavigationViewItem)view.ContainerFromMenuItem(((List<Person>)view.MenuItemsSource)[0]);
			Assert.Contains("N:a", Texts(again));
		});
	}

	[Fact]
	public void A_MenuItemTemplate_rooted_in_a_NavigationViewItem_supplies_the_container()
	{
		Run(() =>
		{
			var template = new DataTemplate();
			template.TreeFactory = _ =>
			{
				var item = new NavigationViewItem();
				item.SetBinding(ContentControl.ContentProperty, new Binding { Path = new PropertyPath("Name") });
				return item;
			};
			var people = new List<Person> { new Person { Name = "ann" } };
			var view = new NavigationView { MenuItemTemplate = template, MenuItemsSource = people };
			var container = (NavigationViewItem)view.ContainerFromMenuItem(people[0]);
			Assert.Equal("ann", container.Content);
			Assert.Same(people[0], container.DataContext);
		});
	}

	[Fact]
	public void MenuItemTemplateSelector_picks_the_template_per_item()
	{
		Run(() =>
		{
			var view = new NavigationView
			{
				MenuItemTemplateSelector = new ByName(NameTemplate("A:"), NameTemplate("B:")),
				MenuItemsSource = new List<Person> { new Person { Name = "a" }, new Person { Name = "b" } },
			};
			Assert.Contains("A:a", Texts(view.MenuPanel.Children[0]));
			Assert.Contains("B:b", Texts(view.MenuPanel.Children[1]));
		});
	}

	[Fact]
	public void Stock_subclasses_of_templated_controls_keep_their_own_look_instead_of_the_base_template()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var tree = new TreeView();
			var node = new TreeViewNode { Content = "n" };
			tree.RootNodes.Add(node);
			var tabs = new TabView();
			var tab = new TabViewItem { Header = "t", Content = new Border() };
			tabs.TabItems.Add(tab);
			var bar = new CommandBar();
			var toggle = new AppBarToggleButton { Label = "b" };
			bar.PrimaryCommands.Add(toggle);
			var item = new ListViewItem { Content = "l" };
			var plain = new Microsoft.UI.Xaml.Controls.Primitives.ToggleButton { Content = "p" };
			var panel = new StackPanel();
			foreach (var child in new UIElement[] { tree, tabs, bar, item, plain })
				panel.Children.Add(child);
			h.Root.Children.Add(panel);
			var row = (TreeViewItem)tree.ContainerFromNode(node);
			// The bases get their Fluent templates in the same tree; their stock subclasses do not.
			Assert.NotNull(item.TemplateRoot);
			Assert.NotNull(plain.TemplateRoot);
			Assert.Null(row.TemplateRoot);
			Assert.Null(tab.TemplateRoot);
			Assert.Null(toggle.TemplateRoot);
			Assert.NotNull(row.GlyphElement);
		});
	}

	sealed class ByName : DataTemplateSelector
	{
		readonly DataTemplate _a;
		readonly DataTemplate _b;

		public ByName(DataTemplate a, DataTemplate b)
		{
			_a = a;
			_b = b;
		}

		protected override DataTemplate SelectTemplateCore(object item) => ((Person)item).Name == "a" ? _a : _b;
	}
}
