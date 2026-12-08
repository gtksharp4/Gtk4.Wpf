using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class BindingRuntimeTests : GtkTestBase
{
	sealed class Item : INotifyPropertyChanged
	{
		string _name = "Ann";
		int _age = 7;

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

		public int Age
		{
			get => _age;
			set
			{
				_age = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Age)));
			}
		}

		public Item? Child { get; set; }

		public ObservableCollection<Item> Items { get; } = new ObservableCollection<Item>();

		public Dictionary<string, string> Map { get; } = new Dictionary<string, string> { ["k"] = "v" };

		public string ReadOnly => "ro";
	}

	sealed class Twice : IValueConverter
	{
		public string? LastLanguage;

		public object Convert(object value, Type targetType, object parameter, string language)
		{
			LastLanguage = language;
			return ((int)value * 2).ToString(CultureInfo.InvariantCulture);
		}

		public object ConvertBack(object value, Type targetType, object parameter, string language)
		{
			LastLanguage = language;
			return int.Parse((string)value, CultureInfo.InvariantCulture) / 2;
		}
	}

	[Fact]
	public void TwoWay_flows_both_ways_without_looping()
	{
		Run(() =>
		{
			var item = new Item();
			var block = new TextBlock();
			block.SetBinding(TextBlock.TextProperty,
				new Binding { Source = item, Path = new PropertyPath("Name"), Mode = BindingMode.TwoWay });
			Assert.Equal("Ann", block.Text);
			block.Text = "Bob";
			Assert.Equal("Bob", item.Name);
			item.Name = "Cy";
			Assert.Equal("Cy", block.Text);
		});
	}

	[Fact]
	public void OneWay_does_not_write_back_and_a_read_only_source_ignores_TwoWay()
	{
		Run(() =>
		{
			var item = new Item();
			var oneWay = new TextBlock();
			oneWay.SetBinding(TextBlock.TextProperty, new Binding { Source = item, Path = new PropertyPath("Name") });
			oneWay.Text = "local";
			Assert.Equal("Ann", item.Name);
			var readOnly = new TextBlock();
			readOnly.SetBinding(TextBlock.TextProperty,
				new Binding { Source = item, Path = new PropertyPath("ReadOnly"), Mode = BindingMode.TwoWay });
			readOnly.Text = "changed";
			Assert.Equal("ro", item.ReadOnly);
		});
	}

	[Fact]
	public void Explicit_waits_for_UpdateSource_and_GetBindingExpression_exposes_the_binding()
	{
		Run(() =>
		{
			var item = new Item();
			var block = new TextBlock();
			var binding = new Binding
			{
				Source = item,
				Path = new PropertyPath("Name"),
				Mode = BindingMode.TwoWay,
				UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
			};
			block.SetBinding(TextBlock.TextProperty, binding);
			block.Text = "later";
			Assert.Equal("Ann", item.Name);
			var expression = block.GetBindingExpression(TextBlock.TextProperty);
			Assert.Same(binding, expression.ParentBinding);
			Assert.Same(item, expression.DataItem);
			expression.UpdateSource();
			Assert.Equal("later", item.Name);
			Assert.Null(block.GetBindingExpression(FrameworkElement.TagProperty));
		});
	}

	[Fact]
	public void ConvertBack_gets_the_language_and_a_failing_conversion_leaves_the_source()
	{
		Run(() =>
		{
			var item = new Item { Age = 4 };
			var converter = new Twice();
			var block = new TextBlock();
			block.SetBinding(TextBlock.TextProperty, new Binding
			{
				Source = item,
				Path = new PropertyPath("Age"),
				Mode = BindingMode.TwoWay,
				Converter = converter,
				ConverterLanguage = "fr-FR",
			});
			Assert.Equal("8", block.Text);
			Assert.Equal("fr-FR", converter.LastLanguage);
			block.Text = "20";
			Assert.Equal(10, item.Age);
			block.Text = "not a number";
			Assert.Equal(10, item.Age);
		});
	}

	[Fact]
	public void A_value_is_converted_to_the_source_property_type_without_a_converter()
	{
		Run(() =>
		{
			var item = new Item();
			var block = new TextBlock();
			block.SetBinding(TextBlock.TextProperty,
				new Binding { Source = item, Path = new PropertyPath("Age"), Mode = BindingMode.TwoWay });
			Assert.Equal("7", block.Text);
			block.Text = "42";
			Assert.Equal(42, item.Age);
		});
	}

	[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
	static void CreateNamedBindings(int count)
	{
		for (int i = 0; i < count; i++)
		{
			var target = new TextBlock();
			target.SetBinding(TextBlock.TextProperty, new Binding { ElementName = "nobody", Path = new PropertyPath("Text") });
		}
	}

	[Fact]
	public void ElementName_registry_stays_bounded_without_x_Load()
	{
		Run(() =>
		{
			// The registry is process-wide: start from its own pruned state, not from what earlier tests left behind.
			GC.Collect();
			GC.WaitForPendingFinalizers();
			BindingExpression.PruneNamed();
			CreateNamedBindings(2000);
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.Collect();
			CreateNamedBindings(200);
			Assert.True(BindingExpression.NamedRegistryCount < 600, "registry count " + BindingExpression.NamedRegistryCount);
		});
	}

	[Fact]
	public void ElementName_TwoWay_and_RelativeSource_Self()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var source = new TextBlock { Name = "src", Text = "one" };
			var target = new TextBlock();
			panel.Children.Add(source);
			panel.Children.Add(target);
			target.SetBinding(TextBlock.TextProperty, new Binding
			{
				ElementName = "src",
				Path = new PropertyPath("Text"),
				Mode = BindingMode.TwoWay,
			});
			target.Text = "two";
			Assert.Equal("two", source.Text);

			var self = new TextBlock { Tag = "tag" };
			self.SetBinding(TextBlock.TextProperty, new Binding
			{
				RelativeSource = new RelativeSource { Mode = RelativeSourceMode.Self },
				Path = new PropertyPath("Tag"),
			});
			Assert.Equal("tag", self.Text);
			self.Tag = "next";
			Assert.Equal("next", self.Text);
		});
	}


	sealed class TwoIndexers
	{
		public string this[string key] => "string:" + key;
		public string this[int index] => "int:" + index;
	}

	[Fact]
	public void A_numeric_index_prefers_the_integer_indexer()
	{
		Run(() =>
		{
			var block = new TextBlock();
			block.SetBinding(TextBlock.TextProperty,
				new Binding { Source = new TwoIndexers(), Path = new PropertyPath("[0]") });
			Assert.Equal("int:0", block.Text);
			block.SetBinding(TextBlock.TextProperty,
				new Binding { Source = new TwoIndexers(), Path = new PropertyPath("[abc]") });
			Assert.Equal("string:abc", block.Text);
		});
	}
	[Fact]
	public void Indexers_follow_the_collection_and_dictionary_keys_work()
	{
		Run(() =>
		{
			var root = new Item();
			root.Items.Add(new Item { Name = "first" });
			var block = new TextBlock();
			block.SetBinding(TextBlock.TextProperty,
				new Binding { Source = root, Path = new PropertyPath("Items[0].Name") });
			Assert.Equal("first", block.Text);
			root.Items[0] = new Item { Name = "swapped" };
			Assert.Equal("swapped", block.Text);
			root.Items.Insert(0, new Item { Name = "head" });
			Assert.Equal("head", block.Text);
			root.Items.Clear();
			Assert.Equal("head", block.Text);

			var key = new TextBlock();
			key.SetBinding(TextBlock.TextProperty, new Binding { Source = root, Path = new PropertyPath("Map[k]") });
			Assert.Equal("v", key.Text);
			var missing = new TextBlock();
			missing.SetBinding(TextBlock.TextProperty, new Binding
			{
				Source = root,
				Path = new PropertyPath("Items[3].Name"),
				FallbackValue = "none",
			});
			Assert.Equal("none", missing.Text);
		});
	}

	[Fact]
	public void A_nested_path_follows_changes_on_every_level()
	{
		Run(() =>
		{
			var root = new Item { Child = new Item { Name = "c1" } };
			var block = new TextBlock();
			block.SetBinding(TextBlock.TextProperty, new Binding { Source = root, Path = new PropertyPath("Child.Name") });
			root.Child.Name = "c2";
			Assert.Equal("c2", block.Text);
			var panel = new StackPanel { DataContext = root };
			var inner = new TextBlock();
			panel.Children.Add(inner);
			inner.SetBinding(TextBlock.TextProperty, new Binding
			{
				Path = new PropertyPath("Child.Name"),
				FallbackValue = "no child",
			});
			Assert.Equal("c2", inner.Text);
			panel.DataContext = new Item { Child = null };
			Assert.Equal("no child", inner.Text);
		});
	}

	[Fact]
	public void A_null_source_value_resets_a_value_type_target_to_its_default()
	{
		Run(() =>
		{
			var item = new Item { Child = null };
			var block = new TextBlock { Opacity = 0.5 };
			block.SetBinding(UIElement.OpacityProperty,
				new Binding { Source = item, Path = new PropertyPath("Child") });
			Assert.Equal(1.0, block.Opacity);
		});
	}

	[Fact]
	public void DataContextChanged_fires_for_a_local_and_an_inherited_change()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var child = new TextBlock();
			panel.Children.Add(child);
			var seen = new List<object?>();
			child.DataContextChanged += (s, e) => seen.Add(e.NewValue);
			var one = new Item();
			panel.DataContext = one;
			Assert.Equal(new object?[] { one }, seen);
			var two = new Item();
			panel.DataContext = two;
			Assert.Equal(new object?[] { one, two }, seen);
			child.DataContext = two;
			Assert.Equal(2, seen.Count);
		});
	}

	[Fact]
	public void MVVM_style_view_model_drives_the_view_both_ways()
	{
		Run(() =>
		{
			var vm = new MainViewModel();
			var page = new StackPanel { DataContext = vm };
			var title = new TextBlock();
			var count = new TextBlock();
			page.Children.Add(title);
			page.Children.Add(count);
			title.SetBinding(TextBlock.TextProperty,
				new Binding { Path = new PropertyPath("Title"), Mode = BindingMode.TwoWay });
			count.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Count") });
			vm.Increment();
			vm.Increment();
			Assert.Equal("2", count.Text);
			title.Text = "edited";
			Assert.Equal("edited", vm.Title);
			vm.Title = "from vm";
			Assert.Equal("from vm", title.Text);
		});
	}
}
