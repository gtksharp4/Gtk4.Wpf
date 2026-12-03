using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Templates compiled from XAML by the markup compiler, run against the real runtime.</summary>
public class DataTemplateRuntimeTests : GtkTestBase
{
	const string Code = @"
using System;
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
namespace GenApp
{
	public partial class Sample : Page
	{
		public ObservableCollection<Gtk4.WinUI.Tests.Person> People { get; } = new ObservableCollection<Gtk4.WinUI.Tests.Person>
		{
			new Gtk4.WinUI.Tests.Person { Name = ""Ann"", Id = 1 }, new Gtk4.WinUI.Tests.Person { Name = ""Bob"", Id = 2 },
		};
		public int Clicks;
		public string Suffix = ""!"";
		public Sample() { InitializeComponent(); }
		void OnClick(object sender, RoutedEventArgs e) { Clicks++; }
	}
}";

	const string Ns = " xmlns:t=\"using:Gtk4.WinUI.Tests\"";

	static Type Build(string body) =>
		GeneratedPage.Build(GeneratedPage.Xaml(body).Replace("<Page ", "<Page" + Ns + " "), Code);

	static T Field<T>(object page, string name) => page.GetType().GetProperty(name) is { } p ? (T)p.GetValue(page)! : Field2<T>(page, name);

	static T Field2<T>(object page, string name) =>
		(T)page.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
			.GetValue(page)!;

	static string[] Rows(ItemsControl list) =>
		list.ItemsPanelRoot.Children.Select(c => TextsOf(((ContentControl)c).ContentTemplateRoot)).ToArray();

	static string TextsOf(UIElement root) =>
		string.Join("|", Descend(root).OfType<TextBlock>().Select(t => t.Text));

	static System.Collections.Generic.IEnumerable<UIElement> Descend(UIElement e)
	{
		yield return e;
		foreach (var child in e.LogicalChildren.OfType<UIElement>())
			foreach (var d in Descend(child))
				yield return d;
	}

	const string ListXaml = @"
<ListView x:Name=""Lst"" ItemsSource=""{x:Bind People}"">
	<ListView.ItemTemplate>
		<DataTemplate x:DataType=""t:Person"">
			<StackPanel Orientation=""Horizontal"">
				<TextBlock x:Name=""NameText"" Text=""{x:Bind Name, Mode=OneWay}""/>
				<TextBlock Text=""{x:Bind Id}""/>
			</StackPanel>
		</DataTemplate>
	</ListView.ItemTemplate>
</ListView>";

	[Fact]
	public void A_DataTemplate_is_generated_as_a_factory_with_x_Bind_against_the_item()
	{
		var type = Build(ListXaml);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var list = Field<ListView>(page, "Lst");
			var people = Field<ObservableCollection<Person>>(page, "People");
			Assert.Equal(new[] { "Ann|1", "Bob|2" }, Rows(list));

			people[0].Name = "Anna";
			Assert.Equal("Anna|1", Rows(list)[0]);
			people.Add(new Person { Name = "Cy", Id = 3 });
			Assert.Equal(new[] { "Anna|1", "Bob|2", "Cy|3" }, Rows(list));
			people[2].Name = "Cyd";
			Assert.Equal("Cyd|3", Rows(list)[2]);
			people.RemoveAt(0);
			Assert.Equal(new[] { "Bob|2", "Cyd|3" }, Rows(list));
		});
	}

	[Fact]
	public void The_default_x_Bind_mode_in_a_template_is_OneTime_and_each_item_has_its_own_tree()
	{
		var type = Build(@"
<ListView x:Name=""Lst"" ItemsSource=""{x:Bind People}"">
	<ListView.ItemTemplate>
		<DataTemplate x:DataType=""t:Person"">
			<TextBlock Text=""{x:Bind Name}""/>
		</DataTemplate>
	</ListView.ItemTemplate>
</ListView>");
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var list = Field<ListView>(page, "Lst");
			var people = Field<ObservableCollection<Person>>(page, "People");
			people[0].Name = "Changed";
			Assert.Equal(new[] { "Ann", "Bob" }, Rows(list));
			var first = ((ContentControl)list.ContainerFromIndex(0)).ContentTemplateRoot;
			var second = ((ContentControl)list.ContainerFromIndex(1)).ContentTemplateRoot;
			Assert.NotSame(first, second);
		});
	}

	[Fact]
	public void A_keyed_DataTemplate_resource_is_applied_through_StaticResource()
	{
		var type = Build(@"
<StackPanel>
	<StackPanel.Resources>
		<DataTemplate x:Key=""PersonTemplate"" x:DataType=""t:Person"">
			<TextBlock Text=""{x:Bind Name, Mode=OneWay}""/>
		</DataTemplate>
	</StackPanel.Resources>
	<ItemsControl x:Name=""Items"" ItemsSource=""{x:Bind People}"" ItemTemplate=""{StaticResource PersonTemplate}""/>
</StackPanel>");
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var items = Field<ItemsControl>(page, "Items");
			Assert.Equal(new[] { "Ann", "Bob" }, items.ItemsPanelRoot.Children
				.Select(c => ((TextBlock)((ContentPresenter)c).Shown()).Text).ToArray());
		});
	}

	[Fact]
	public void Binding_StaticResource_and_event_handlers_work_inside_a_template()
	{
		var type = Build(@"
<ItemsControl x:Name=""Items"" ItemsSource=""{x:Bind People}"">
	<ItemsControl.Resources><x:String x:Key=""Prefix"">#</x:String></ItemsControl.Resources>
	<ItemsControl.ItemTemplate>
		<DataTemplate>
			<StackPanel>
				<TextBlock Text=""{Binding Name}""/>
				<TextBlock Text=""{StaticResource Prefix}""/>
				<Button x:Name=""Go"" Click=""OnClick""/>
			</StackPanel>
		</DataTemplate>
	</ItemsControl.ItemTemplate>
</ItemsControl>");
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var items = Field<ItemsControl>(page, "Items");
			Assert.Equal(2, items.ItemsPanelRoot.Children.Count);
			var root = (UIElement)((ContentPresenter)items.ItemsPanelRoot.Children[1]).Shown();
			var texts = Descend(root).OfType<TextBlock>().Select(t => t.Text).ToArray();
			Assert.Equal(new[] { "Bob", "#" }, texts);
			var button = Descend(root).OfType<Button>().Single();
			((System.Windows.Controls.Button)button.Peer).AutomationClick();
			Assert.Equal(1, Field<int>(page, "Clicks"));
		});
	}

	[Fact]
	public void An_ItemsPanelTemplate_in_XAML_lays_the_items_out_horizontally()
	{
		var type = Build(@"
<ItemsControl x:Name=""Items"" ItemsSource=""{x:Bind People}"">
	<ItemsControl.ItemsPanel>
		<ItemsPanelTemplate>
			<StackPanel Orientation=""Horizontal"" Spacing=""4""/>
		</ItemsPanelTemplate>
	</ItemsControl.ItemsPanel>
</ItemsControl>");
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var items = Field<ItemsControl>(page, "Items");
			var panel = Assert.IsType<StackPanel>(items.ItemsPanelRoot);
			Assert.Equal(Orientation.Horizontal, panel.Orientation);
			Assert.Equal(4, panel.Spacing);
			Assert.Equal(2, panel.Children.Count);
		});
	}

	[Fact]
	public void ListView_items_selection_and_mode_can_be_declared_in_XAML()
	{
		var type = Build(@"
<ListView x:Name=""Lst"" SelectionMode=""Multiple"" SelectedIndex=""1"" IsItemClickEnabled=""True"">
	<ListViewItem Content=""one""/>
	<ListViewItem Content=""two""/>
	<x:String>three</x:String>
</ListView>");
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var list = Field<ListView>(page, "Lst");
			Assert.Equal(ListViewSelectionMode.Multiple, list.SelectionMode);
			Assert.Equal(3, list.Items.Count);
			Assert.Equal("two", ((ListViewItem)list.SelectedItem).Content);
			Assert.IsType<ListViewItem>(list.ContainerFromIndex(2));
			Assert.True(list.IsItemClickEnabled);
		});
	}

	[Fact]
	public void Nested_templates_each_get_their_own_class_and_owner()
	{
		var type = Build(@"
<ItemsControl x:Name=""Outer"" ItemsSource=""{x:Bind People}"">
	<ItemsControl.ItemTemplate>
		<DataTemplate x:DataType=""t:Person"">
			<ItemsControl ItemsSource=""{x:Bind Tags}"">
				<ItemsControl.ItemTemplate>
					<DataTemplate x:DataType=""x:String"">
						<TextBlock Text=""{x:Bind}""/>
					</DataTemplate>
				</ItemsControl.ItemTemplate>
			</ItemsControl>
		</DataTemplate>
	</ItemsControl.ItemTemplate>
</ItemsControl>");
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var outer = Field<ItemsControl>(page, "Outer");
			var first = (ItemsControl)((ContentPresenter)outer.ItemsPanelRoot.Children[0]).Shown();
			Assert.Equal(new[] { "x", "y" }, first.ItemsPanelRoot.Children
				.Select(c => ((TextBlock)((ContentPresenter)c).Shown()).Text).ToArray());
		});
	}

	[Fact]
	public void x_Bind_in_a_template_without_x_DataType_is_a_compile_error()
	{
		var ex = Assert.ThrowsAny<Exception>(() => Build(@"
<ItemsControl ItemsSource=""{x:Bind People}"">
	<ItemsControl.ItemTemplate>
		<DataTemplate><TextBlock Text=""{x:Bind Name}""/></DataTemplate>
	</ItemsControl.ItemTemplate>
</ItemsControl>"));
		Assert.Contains("x:DataType", ex.Message);
	}
}
