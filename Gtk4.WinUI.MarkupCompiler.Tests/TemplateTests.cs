using System;
using System.Linq;
using Gtk4.MarkupCompiler;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>DataTemplate and ItemsPanelTemplate generation, compiled against the real runtime.</summary>
public class TemplateTests
{
	const string Model = @"
namespace TestApp
{
	public class Person : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;
		string _name = ""Ann"";
		public string Name { get => _name; set { _name = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name))); } }
		public int Age { get; set; }
		public System.Collections.Generic.List<string> Tags { get; } = new();
		public void Remove() { }
	}
}";

	const string CodeBehind = Usings + @"
namespace TestApp
{
	public partial class Sample : Page
	{
		public System.Collections.ObjectModel.ObservableCollection<Person> People { get; } = new();
		public Sample() { InitializeComponent(); }
		void Handle(object s, RoutedEventArgs e) { }
	}
}";

	static string Compiles(string body)
	{
		string code = Gen(Page(body));
		AssertCompiles(Usings + Model, CodeBehind, code);
		return code;
	}

	static string Fails(string body) => Assert.Throws<XamlCodeGeneratorException>(() => Gen(Page(body))).Message;

	[Fact]
	public void A_DataTemplate_becomes_a_nested_factory_class_attached_through_the_template_helper()
	{
		string code = Compiles(@"
<ListView ItemsSource=""{x:Bind People}"">
	<ListView.ItemTemplate>
		<DataTemplate x:DataType=""local:Person"">
			<TextBlock Text=""{x:Bind Name, Mode=OneWay}""/>
		</DataTemplate>
	</ListView.ItemTemplate>
</ListView>");
		Assert.Contains("sealed class __GFTpl1", code);
		Assert.Contains("GtkTemplateRuntime.CreateDataTemplate(__tp => new __GFTpl1(this,", code);
		Assert.Contains("__item.Name", code);
		Assert.Contains("DataContextChanged += (__s, __a) => this.Bindings.Update();", code);
		Assert.Contains("Unloaded", code);
	}

	[Fact]
	public void The_template_x_Bind_is_typed_against_x_DataType_and_defaults_to_OneTime()
	{
		string code = Compiles(@"
<ItemsControl ItemsSource=""{x:Bind People}"">
	<ItemsControl.ItemTemplate>
		<DataTemplate x:DataType=""local:Person"">
			<StackPanel>
				<TextBlock Text=""{x:Bind Age}""/>
				<TextBlock Text=""{x:Bind Name, Mode=OneWay}""/>
				<TextBlock Text=""{x:Bind Tags[0]}""/>
				<Button Click=""{x:Bind Remove}""/>
			</StackPanel>
		</DataTemplate>
	</ItemsControl.ItemTemplate>
</ItemsControl>");
		var modes = System.Text.RegularExpressions.Regex.Matches(code, @"Mode = (\d)")
			.Select(m => m.Groups[1].Value).ToArray();
		// The page binds ItemsSource (OneTime); the template: Age (OneTime), Name (OneWay), Tags[0] (OneTime).
		Assert.Equal(new[] { "0", "0", "1", "0" }, modes);
		Assert.Contains("__item.Remove", code);
	}

	[Fact]
	public void A_template_gets_its_own_binding_engine_and_name_fields()
	{
		string code = Compiles(@"
<StackPanel>
	<ItemsControl ItemsSource=""{x:Bind People}"">
		<ItemsControl.ItemTemplate>
			<DataTemplate x:DataType=""local:Person"">
				<TextBlock x:Name=""Same"" Text=""{x:Bind Name}""/>
			</DataTemplate>
		</ItemsControl.ItemTemplate>
	</ItemsControl>
	<ItemsControl ItemsSource=""{x:Bind People}"">
		<ItemsControl.ItemTemplate>
			<DataTemplate x:DataType=""local:Person"">
				<TextBlock x:Name=""Same"" Text=""{x:Bind Name}""/>
			</DataTemplate>
		</ItemsControl.ItemTemplate>
	</ItemsControl>
</StackPanel>");
		Assert.Contains("sealed class __GFTpl1", code);
		Assert.Contains("sealed class __GFTpl2", code);
		Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(code, "sealed class __GFBindings").Count);
	}

	[Fact]
	public void Handlers_resources_and_Binding_inside_a_template_compile()
	{
		string code = Compiles(@"
<ItemsControl ItemsSource=""{x:Bind People}"">
	<ItemsControl.Resources><x:String x:Key=""K"">v</x:String></ItemsControl.Resources>
	<ItemsControl.ItemTemplate>
		<DataTemplate>
			<StackPanel>
				<TextBlock Text=""{Binding Name}""/>
				<TextBlock Text=""{StaticResource K}""/>
				<Button Click=""Handle""/>
			</StackPanel>
		</DataTemplate>
	</ItemsControl.ItemTemplate>
</ItemsControl>");
		Assert.Contains("__owner.Handle", code);
		Assert.Contains("__outerScopes[0]", code);
	}

	[Fact]
	public void A_keyed_template_in_resources_and_an_ItemsPanelTemplate_compile()
	{
		Compiles(@"
<StackPanel>
	<StackPanel.Resources>
		<DataTemplate x:Key=""T"" x:DataType=""local:Person""><TextBlock Text=""{x:Bind Name}""/></DataTemplate>
	</StackPanel.Resources>
	<ListView ItemTemplate=""{StaticResource T}"">
		<ListView.ItemsPanel>
			<ItemsPanelTemplate><ItemsStackPanel Orientation=""Horizontal""/></ItemsPanelTemplate>
		</ListView.ItemsPanel>
		<ListViewItem Content=""a""/>
		<x:String>b</x:String>
	</ListView>
</StackPanel>");
	}

	[Fact]
	public void Templates_nest()
	{
		string code = Compiles(@"
<ItemsControl ItemsSource=""{x:Bind People}"">
	<ItemsControl.ItemTemplate>
		<DataTemplate x:DataType=""local:Person"">
			<ItemsControl ItemsSource=""{x:Bind Tags}"">
				<ItemsControl.ItemTemplate>
					<DataTemplate x:DataType=""x:String""><TextBlock Text=""{x:Bind}""/></DataTemplate>
				</ItemsControl.ItemTemplate>
			</ItemsControl>
		</DataTemplate>
	</ItemsControl.ItemTemplate>
</ItemsControl>");
		Assert.Contains("sealed class __GFTpl2", code);
	}

	[Fact]
	public void Template_errors_are_reported_with_a_line()
	{
		Assert.Contains("x:DataType", Fails(
			"<ItemsControl><ItemsControl.ItemTemplate><DataTemplate><TextBlock Text=\"{x:Bind Name}\"/></DataTemplate>"
			+ "</ItemsControl.ItemTemplate></ItemsControl>"));
		Assert.Contains("exactly one root", Fails(
			"<ItemsControl><ItemsControl.ItemTemplate><DataTemplate><TextBlock/><TextBlock/></DataTemplate>"
			+ "</ItemsControl.ItemTemplate></ItemsControl>"));
		Assert.Contains("exactly one root", Fails(
			"<ItemsControl><ItemsControl.ItemTemplate><DataTemplate/></ItemsControl.ItemTemplate></ItemsControl>"));
		Assert.Contains("not supported on a template", Fails(
			"<ItemsControl><ItemsControl.ItemTemplate><DataTemplate Foo=\"1\"><TextBlock/></DataTemplate>"
			+ "</ItemsControl.ItemTemplate></ItemsControl>"));
	}

	[Fact]
	public void Data_and_control_templates_nest_with_their_own_names()
	{
		string code = Compiles(@"
<StackPanel>
	<StackPanel.Resources>
		<ControlTemplate x:Key=""Chrome"" TargetType=""ContentControl"">
			<Border x:Name=""Frame"">
				<ItemsControl x:Name=""List"" ItemsSource=""{Binding}"">
					<ItemsControl.ItemTemplate>
						<DataTemplate>
							<TextBlock x:Name=""Row"" Text=""{Binding}""/>
						</DataTemplate>
					</ItemsControl.ItemTemplate>
				</ItemsControl>
			</Border>
		</ControlTemplate>
	</StackPanel.Resources>
	<ListView x:Name=""PeopleList"" ItemsSource=""{x:Bind People}"">
		<ListView.ItemTemplate>
			<DataTemplate x:DataType=""local:Person"">
				<Button x:Name=""Pick"" Click=""Handle"" Content=""{x:Bind Name}"">
					<Button.Template>
						<ControlTemplate TargetType=""Button"">
							<Border x:Name=""Frame""><ContentPresenter Content=""{TemplateBinding Content}""/></Border>
						</ControlTemplate>
					</Button.Template>
				</Button>
			</DataTemplate>
		</ListView.ItemTemplate>
	</ListView>
</StackPanel>");
		Assert.Contains("CreateControlTemplate(", code);
		Assert.Contains("CreateDataTemplate(", code);
		Assert.DoesNotContain(" Frame;", code);
	}
}
