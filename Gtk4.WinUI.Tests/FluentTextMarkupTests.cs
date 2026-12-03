using System;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// ComboBox, NumberBox and ListView written in XAML, compiled by the markup compiler and run on the real runtime.
/// </summary>
public class FluentTextMarkupTests : GtkTestBase
{
	const string Code = @"
using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
namespace GenApp
{
	public partial class Sample : Page
	{
		public double Amount { get; set; } = 3;
		public int Changes;
		public Sample() { InitializeComponent(); }
		void OnChanged(object sender, SelectionChangedEventArgs e) { Changes++; }
	}
}";

	const string Xaml = @"
<StackPanel>
	<ComboBox x:Name=""Box"" Header=""Fruit"" PlaceholderText=""Pick"" SelectedIndex=""1"" SelectionChanged=""OnChanged"">
		<ComboBoxItem Content=""Apple""/>
		<ComboBoxItem Content=""Banana""/>
		<ComboBoxItem Content=""Cherry""/>
	</ComboBox>
	<NumberBox x:Name=""Num"" Header=""Count"" Minimum=""0"" Maximum=""10"" SpinButtonPlacementMode=""Inline""
		Value=""{x:Bind Amount, Mode=OneWay}""/>
	<ListView x:Name=""Lst"" SelectionMode=""Multiple"">
		<ListView.ItemContainerStyle>
			<Style TargetType=""ListViewItem"">
				<Setter Property=""Height"" Value=""52""/>
			</Style>
		</ListView.ItemContainerStyle>
		<ListViewItem Content=""one""/>
		<ListViewItem Content=""two""/>
	</ListView>
</StackPanel>";

	static T Field<T>(object page, string name) =>
		(T)(page.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			?? throw new InvalidOperationException(name)).GetValue(page)!;

	[Fact]
	public void The_Fluent_controls_work_from_XAML()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Xaml), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var box = Field<ComboBox>(page, "Box");
			Assert.Equal("Fruit", box.Header);
			Assert.Equal(1, box.SelectedIndex);
			Assert.Equal("Banana", box.SelectionBoxItem);
			Assert.Equal(1, (int)type.GetField("Changes")!.GetValue(page)!);
			Assert.NotNull(box.TemplateRoot);

			var number = Field<NumberBox>(page, "Num");
			Assert.Equal(3.0, number.Value);
			Assert.Equal("3", number.Text);
			Assert.Equal(NumberBoxSpinButtonPlacementMode.Inline, number.SpinButtonPlacementMode);

			var list = Field<ListView>(page, "Lst");
			Assert.Equal(ListViewSelectionMode.Multiple, list.SelectionMode);
			Assert.Equal(52.0, ((ListViewItem)list.ContainerFromIndex(0)).Height);
			Assert.Equal(52.0, ((ListViewItem)list.ContainerFromIndex(1)).Height);
			Assert.NotNull(((ListViewItem)list.ContainerFromIndex(0)).TemplateRoot);
		});
	}
}
