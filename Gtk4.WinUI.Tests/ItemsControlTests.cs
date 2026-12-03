using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class Person : INotifyPropertyChanged
{
	string _name = "";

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

	public int Id { get; set; }

	public System.Collections.Generic.List<string> Tags { get; } = new System.Collections.Generic.List<string> { "x", "y" };

	public override string ToString() => "P:" + Name;
}

public class ItemsControlTests : GtkTestBase
{
	static DataTemplate NameTemplate()
	{
		var template = new DataTemplate();
		template.TreeFactory = _ =>
		{
			var text = new TextBlock();
			text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
			return text;
		};
		return template;
	}

	static string[] Texts(ItemsControl control) =>
		control.ItemsPanelRoot.Children.Select(c => c switch
		{
			ContentPresenter p => (p.Shown() as TextBlock)?.Text ?? p.Shown()?.ToString() ?? "",
			ContentControl cc => (cc.ContentTemplateRoot as TextBlock)?.Text ?? cc.Content?.ToString() ?? "",
			_ => "?",
		}).ToArray();

	[Fact]
	public void Items_added_in_code_get_containers_in_the_default_vertical_panel()
	{
		Run(() =>
		{
			var control = new ItemsControl();
			control.Items.Add("a");
			control.Items.Add("b");
			control.Items.Insert(1, "x");
			Assert.IsType<StackPanel>(control.ItemsPanelRoot);
			Assert.Equal(new[] { "a", "x", "b" }, Texts(control));
			Assert.IsAssignableFrom<ContentPresenter>(control.ContainerFromIndex(0));
			Assert.Equal("x", control.ItemFromContainer(control.ContainerFromIndex(1)));
			Assert.Equal(2, control.IndexFromContainer(control.ContainerFromItem("b")));
			control.Items.RemoveAt(0);
			Assert.Equal(new[] { "x", "b" }, Texts(control));
			control.Items.Clear();
			Assert.Empty(control.ItemsPanelRoot.Children);
		});
	}

	[Fact]
	public void UIElements_in_Items_are_their_own_containers()
	{
		Run(() =>
		{
			var control = new ItemsControl();
			var button = new Button();
			control.Items.Add(button);
			Assert.Same(button, control.ItemsPanelRoot.Children[0]);
			Assert.Same(button, control.ContainerFromIndex(0));
		});
	}

	[Fact]
	public void ItemsSource_changes_are_applied_incrementally_and_keep_untouched_containers()
	{
		Run(() =>
		{
			var source = new ObservableCollection<string> { "a", "b", "c" };
			var control = new ItemsControl { ItemsSource = source };
			Assert.Equal(new[] { "a", "b", "c" }, Texts(control));
			var a = control.ContainerFromIndex(0);
			var c = control.ContainerFromIndex(2);

			source.Insert(1, "x");
			Assert.Equal(new[] { "a", "x", "b", "c" }, Texts(control));
			Assert.Same(a, control.ContainerFromIndex(0));
			Assert.Same(c, control.ContainerFromIndex(3));

			source.RemoveAt(0);
			Assert.Equal(new[] { "x", "b", "c" }, Texts(control));
			Assert.Same(c, control.ContainerFromIndex(2));

			source[1] = "B";
			Assert.Equal(new[] { "x", "B", "c" }, Texts(control));
			Assert.Same(c, control.ContainerFromIndex(2));

			source.Move(0, 2);
			Assert.Equal(new[] { "B", "c", "x" }, Texts(control));
			Assert.Same(c, control.ContainerFromIndex(1));

			source.Clear();
			Assert.Empty(control.ItemsPanelRoot.Children);
			Assert.Equal(0, control.Items.Count);
		});
	}

	[Fact]
	public void Replacing_the_ItemsSource_swaps_the_items_and_stops_following_the_old_one()
	{
		Run(() =>
		{
			var first = new ObservableCollection<string> { "a" };
			var control = new ItemsControl { ItemsSource = first };
			var second = new List<string> { "p", "q" };
			control.ItemsSource = second;
			Assert.Equal(new[] { "p", "q" }, Texts(control));
			first.Add("late");
			Assert.Equal(new[] { "p", "q" }, Texts(control));
			control.ItemsSource = null!;
			Assert.Empty(control.ItemsPanelRoot.Children);
		});
	}

	[Fact]
	public void Items_cannot_be_edited_while_an_ItemsSource_is_set_and_a_source_needs_empty_Items()
	{
		Run(() =>
		{
			var control = new ItemsControl { ItemsSource = new[] { "a" } };
			Assert.Equal(1, control.Items.Count);
			Assert.Throws<InvalidOperationException>(() => control.Items.Add("b"));

			var other = new ItemsControl();
			other.Items.Add("x");
			Assert.Throws<InvalidOperationException>(() => other.ItemsSource = new[] { "a" });
		});
	}

	[Fact]
	public void An_ItemTemplate_builds_a_fresh_tree_per_item_with_the_item_as_DataContext()
	{
		Run(() =>
		{
			var people = new ObservableCollection<Person>
			{
				new Person { Name = "Ann" }, new Person { Name = "Bob" },
			};
			var control = new ItemsControl { ItemsSource = people, ItemTemplate = NameTemplate() };
			Assert.Equal(new[] { "Ann", "Bob" }, Texts(control));
			var first = ((ContentPresenter)control.ContainerFromIndex(0)).Shown();
			var second = ((ContentPresenter)control.ContainerFromIndex(1)).Shown();
			Assert.NotSame(first, second);

			people[0].Name = "Anna";
			Assert.Equal("Anna", Texts(control)[0]);
			people.Add(new Person { Name = "Cy" });
			Assert.Equal(new[] { "Anna", "Bob", "Cy" }, Texts(control));
		});
	}

	[Fact]
	public void Changing_the_ItemTemplate_rebuilds_the_containers()
	{
		Run(() =>
		{
			var control = new ItemsControl();
			control.Items.Add(new Person { Name = "Ann" });
			Assert.Equal(new[] { "P:Ann" }, Texts(control));
			control.ItemTemplate = NameTemplate();
			Assert.Equal(new[] { "Ann" }, Texts(control));
			control.ItemTemplate = null!;
			Assert.Equal(new[] { "P:Ann" }, Texts(control));
		});
	}

	[Fact]
	public void DisplayMemberPath_shows_a_property_and_follows_it()
	{
		Run(() =>
		{
			var ann = new Person { Name = "Ann" };
			var control = new ItemsControl { DisplayMemberPath = "Name" };
			control.Items.Add(ann);
			Assert.Equal(new[] { "Ann" }, Texts(control));
			ann.Name = "Anna";
			Assert.Equal(new[] { "Anna" }, Texts(control));
		});
	}

	sealed class Selector2 : DataTemplateSelector
	{
		public DataTemplate? Even;
		public DataTemplate? Odd;

		protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) =>
			(((Person)item).Id % 2 == 0 ? Even : Odd)!;
	}

	[Fact]
	public void An_ItemTemplateSelector_picks_the_template_per_item()
	{
		Run(() =>
		{
			var upper = new DataTemplate
			{
				TreeFactory = _ => { var t = new TextBlock(); t.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") }); t.Tag = "even"; return t; },
			};
			var plain = NameTemplate();
			var control = new ListView { ItemTemplateSelector = new Selector2 { Even = upper, Odd = plain } };
			control.Items.Add(new Person { Name = "A", Id = 0 });
			control.Items.Add(new Person { Name = "B", Id = 1 });
			var one = (ListViewItem)control.ContainerFromIndex(0);
			var two = (ListViewItem)control.ContainerFromIndex(1);
			Assert.Equal("even", ((TextBlock)one.ContentTemplateRoot).Tag);
			Assert.Null(((TextBlock)two.ContentTemplateRoot).Tag);
			Assert.Equal("B", ((TextBlock)two.ContentTemplateRoot).Text);
		});
	}

	[Fact]
	public void ItemsPanel_replaces_the_default_panel_and_moves_the_containers()
	{
		Run(() =>
		{
			var control = new ItemsControl();
			control.Items.Add("a");
			control.Items.Add("b");
			var panel = new ItemsPanelTemplate();
			panel.TreeFactory = _ => new StackPanel { Orientation = Orientation.Horizontal };
			control.ItemsPanel = panel;
			Assert.Equal(Orientation.Horizontal, ((StackPanel)control.ItemsPanelRoot).Orientation);
			Assert.Equal(new[] { "a", "b" }, Texts(control));
			control.Items.Add("c");
			Assert.Equal(3, control.ItemsPanelRoot.Children.Count);
		});
	}

	[Fact]
	public void Items_are_laid_out_one_below_the_other_in_a_real_window()
	{
		Run(() =>
		{
			var control = new ItemsControl { ItemsSource = new[] { "one", "two", "three" } };
			using var harness = new LayoutHarness(control, 200, 300);
			var rows = control.ItemsPanelRoot.Children.Select(c => harness.Allocation(c)).ToList();
			Assert.True(rows[0].Height > 0);
			Assert.True(rows[1].Y >= rows[0].Y + rows[0].Height - 1);
			Assert.True(rows[2].Y >= rows[1].Y + rows[1].Height - 1);
		});
	}
}
