using System;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class ResourceAndBindingTests : GtkTestBase
{
	sealed class Person : INotifyPropertyChanged
	{
		string _name = "Ann";

		public event PropertyChangedEventHandler? PropertyChanged;

		public string Name
		{
			get => _name;
			set
			{
				_name = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
			}
		}

		public Person? Friend { get; set; }
	}

	sealed class Upper : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, string language) =>
			((string)value).ToUpperInvariant() + parameter;

		public object ConvertBack(object value, Type targetType, object parameter, string language) => value;
	}

	[Fact]
	public void ResourceDictionary_searches_own_then_merged_last_to_first_recursively()
	{
		var inner = new ResourceDictionary { ["k"] = "inner", ["only-inner"] = 1 };
		var first = new ResourceDictionary { ["k"] = "first" };
		var last = new ResourceDictionary { ["other"] = 2 };
		last.MergedDictionaries.Add(inner);
		var root = new ResourceDictionary();
		root.MergedDictionaries.Add(first);
		root.MergedDictionaries.Add(last);
		Assert.Equal("inner", root["k"]);
		Assert.Equal(1, root["only-inner"]);
		root["k"] = "own";
		Assert.Equal("own", root["k"]);
		Assert.True(root.TryGetValue("other", out var other) && (int)other == 2);
		Assert.False(root.TryGetValue("missing", out _));
		Assert.False(root.ContainsKey("missing"));
		Assert.Throws<KeyNotFoundException>(() => root["missing"]);
		Assert.Single(root);
	}

	[Fact]
	public void ThemeDictionaries_are_searched_by_the_active_theme_then_Default()
	{
		var light = new ResourceDictionary { ["brush"] = "light" };
		var dark = new ResourceDictionary { ["brush"] = "dark" };
		var plain = new ResourceDictionary { ["fallback"] = "default" };
		var root = new ResourceDictionary();
		root.ThemeDictionaries["Light"] = light;
		root.ThemeDictionaries["Dark"] = dark;
		root.ThemeDictionaries["Default"] = plain;
		Assert.Equal("light", root["brush"]);
		Assert.Equal("default", root["fallback"]);
		Run(() =>
		{
			Application.Start(p => new HelloApplication
			{
				RequestedTheme = ApplicationTheme.Dark,
				Launched = a =>
				{
					Assert.Equal("dark", root["brush"]);
					a.Exit();
				},
			});
		});
	}

	[Fact]
	public void An_own_entry_wins_over_a_theme_dictionary()
	{
		var root = new ResourceDictionary { ["k"] = "own" };
		root.ThemeDictionaries["Light"] = new ResourceDictionary { ["k"] = "theme" };
		Assert.Equal("own", root["k"]);
	}

	[Fact]
	public void Element_and_Application_Resources_are_created_lazily_and_settable()
	{
		var element = new Grid();
		Assert.NotNull(element.Resources);
		var dictionary = new ResourceDictionary();
		element.Resources = dictionary;
		Assert.Same(dictionary, element.Resources);
		var path = new PropertyPath("a.b");
		Assert.Equal("a.b", path.Path);
	}

	[Fact]
	public void A_OneWay_binding_follows_the_DataContext_and_INotifyPropertyChanged()
	{
		Run(() =>
		{
			var person = new Person();
			var panel = new StackPanel { DataContext = person };
			var block = new TextBlock();
			panel.Children.Add(block);
			block.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
			Assert.Equal("Ann", block.Text);
			person.Name = "Bob";
			Assert.Equal("Bob", block.Text);
			panel.DataContext = new Person { Name = "Cy" };
			Assert.Equal("Cy", block.Text);
		});
	}

	[Fact]
	public void DataContext_is_inherited_at_the_API_level_and_ReadLocalValue_stays_local()
	{
		Run(() =>
		{
			var person = new Person();
			var panel = new StackPanel { DataContext = person };
			var button = new Button();
			panel.Children.Add(button);
			Assert.Same(person, button.DataContext);
			Assert.Equal(DependencyProperty.UnsetValue, button.ReadLocalValue(FrameworkElement.DataContextProperty));
		});
	}

	[Fact]
	public void A_binding_on_DataContext_resolves_against_the_parent_and_follows_it()
	{
		Run(() =>
		{
			var a = new Person { Name = "A", Friend = new Person { Name = "F1" } };
			var outer = new StackPanel { DataContext = a };
			var inner = new StackPanel();
			var block = new TextBlock();
			inner.Children.Add(block);
			outer.Children.Add(inner);
			inner.SetBinding(FrameworkElement.DataContextProperty, new Binding { Path = new PropertyPath("Friend") });
			block.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
			Assert.Same(a.Friend, inner.DataContext);
			Assert.Equal("F1", block.Text);
			outer.DataContext = new Person { Name = "B", Friend = new Person { Name = "F2" } };
			Assert.Equal("F2", block.Text);
		});
	}
	[Fact]
	public void A_binding_resolves_when_the_element_is_attached_to_a_parent_with_a_DataContext()
	{
		Run(() =>
		{
			var block = new TextBlock();
			BindingOperations.SetBinding(block, TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
			Assert.Equal(string.Empty, block.Text);
			var panel = new StackPanel { DataContext = new Person { Name = "Di" } };
			panel.Children.Add(block);
			Assert.Equal("Di", block.Text);
		});
	}

	[Fact]
	public void A_dotted_path_the_Source_and_the_Converter_work()
	{
		Run(() =>
		{
			var person = new Person { Friend = new Person { Name = "Eve" } };
			var block = new TextBlock();
			block.SetBinding(TextBlock.TextProperty, new Binding
			{
				Source = person,
				Path = new PropertyPath("Friend.Name"),
				Converter = new Upper(),
				ConverterParameter = "!",
			});
			Assert.Equal("EVE!", block.Text);
			person.Friend.Name = "Fay";
			Assert.Equal("FAY!", block.Text);
		});
	}

	[Fact]
	public void ElementName_binds_to_another_element_in_the_tree()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var source = new TextBlock { Name = "src", Text = "one" };
			var target = new TextBlock();
			panel.Children.Add(source);
			panel.Children.Add(target);
			target.SetBinding(TextBlock.TextProperty, new Binding { ElementName = "src", Path = new PropertyPath("Text") });
			Assert.Equal("one", target.Text);
			source.Text = "two";
			Assert.Equal("two", target.Text);
		});
	}

	[Fact]
	public void OneTime_does_not_follow_later_changes_and_FallbackValue_and_TargetNullValue_apply()
	{
		Run(() =>
		{
			var person = new Person();
			var once = new TextBlock();
			once.SetBinding(TextBlock.TextProperty, new Binding
			{
				Source = person,
				Path = new PropertyPath("Name"),
				Mode = BindingMode.OneTime,
			});
			person.Name = "changed";
			Assert.Equal("Ann", once.Text);

			var missing = new TextBlock();
			missing.SetBinding(TextBlock.TextProperty, new Binding
			{
				Source = person,
				Path = new PropertyPath("Nope"),
				FallbackValue = "fallback",
			});
			Assert.Equal("fallback", missing.Text);

			var nullValue = new TextBlock();
			nullValue.SetBinding(TextBlock.TextProperty, new Binding
			{
				Source = new Person { Friend = null },
				Path = new PropertyPath("Friend"),
				TargetNullValue = "none",
			});
			Assert.Equal("none", nullValue.Text);
		});
	}

	[Fact]
	public void TwoWay_throws_NotSupportedException_naming_the_phase()
	{
		Run(() =>
		{
			var ex = Assert.Throws<NotSupportedException>(() =>
				new TextBlock().SetBinding(TextBlock.TextProperty, new Binding { Mode = BindingMode.TwoWay }));
			Assert.Contains("phase 4", ex.Message);
		});
	}
}
