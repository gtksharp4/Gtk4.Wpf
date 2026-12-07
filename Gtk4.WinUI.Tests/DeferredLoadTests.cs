using System;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>x:Load / x:DeferLoadStrategy written in XAML, compiled by the markup compiler and run on the real runtime.</summary>
public class DeferredLoadTests : GtkTestBase
{
	const string Code = @"
using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
namespace GenApp
{
	public partial class Sample : Page
	{
		public Sample() { InitializeComponent(); }
		public string Caption { get; set; } = ""cap"";
		public bool ShowIt { get; set; }
		public bool Realized; 
	}
}";

	const string Xaml = @"
<StackPanel>
	<TextBlock x:Name=""First"" Text=""first""/>
	<Border x:Name=""Lazy"" x:DeferLoadStrategy=""Lazy"" Tag=""lazy"">
		<TextBlock x:Name=""Inner"" Text=""{x:Bind Caption}""/>
	</Border>
	<TextBlock x:Name=""Off"" x:Load=""False"" Text=""off""/>
	<TextBlock x:Name=""On"" x:Load=""True"" Text=""on""/>
	<TextBlock x:Name=""Last"" Text=""last""/>
</StackPanel>";

	static T? Field<T>(object page, string name) where T : class =>
		(T?)(page.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			?? throw new InvalidOperationException(name)).GetValue(page);

	[Fact]
	public void A_deferred_element_is_not_created_until_FindName()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Xaml), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var panel = (StackPanel)page.Content;

			Assert.Null(Field<Border>(page, "Lazy"));
			Assert.Null(Field<TextBlock>(page, "Off"));
			Assert.Null(Field<TextBlock>(page, "Inner"));
			Assert.NotNull(Field<TextBlock>(page, "On"));
			Assert.Equal(5, panel.Children.Count);

			var lazy = Assert.IsType<Border>(page.FindName("Lazy"));
			Assert.Equal("lazy", lazy.Tag);
			Assert.Same(lazy, Field<Border>(page, "Lazy"));
			Assert.Same(lazy, panel.Children[1]);
			Assert.Equal(5, panel.Children.Count);
			Assert.Equal(Visibility.Visible, lazy.Visibility);
			Assert.Same(lazy, page.FindName("Lazy"));

			var inner = Field<TextBlock>(page, "Inner");
			Assert.NotNull(inner);
			Assert.Equal("cap", inner!.Text);

			var off = Assert.IsType<TextBlock>(page.FindName("Off"));
			Assert.Equal("off", off.Text);
			Assert.Same(off, panel.Children[2]);
		});
	}

	[Fact]
	public void UnloadObject_puts_the_placeholder_back_and_FindName_realizes_again()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Xaml), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var panel = (StackPanel)page.Content;
			var first = (TextBlock)page.FindName("Off");

			XamlMarkupHelper.UnloadObject(first);

			Assert.Null(Field<TextBlock>(page, "Off"));
			Assert.Equal(5, panel.Children.Count);
			Assert.NotSame(first, panel.Children[2]);
			var again = (TextBlock)page.FindName("Off");
			Assert.NotSame(first, again);
			Assert.Same(again, panel.Children[2]);
			Assert.Equal("off", again.Text);
		});
	}

	[Fact]
	public void A_bound_x_Load_realizes_and_unloads_with_the_binding()
	{
		const string xaml = @"
<StackPanel>
	<TextBlock x:Name=""Gate"" Text=""g""/>
	<TextBlock x:Name=""Maybe"" x:Load=""{x:Bind ShowIt, Mode=OneWay}"" Text=""{x:Bind Caption, Mode=OneWay}""/>
</StackPanel>";
		const string code = @"
using System.ComponentModel;
using Microsoft.UI.Xaml.Controls;
namespace GenApp
{
	public partial class Sample : Page, INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler PropertyChanged;
		bool _show; string _caption = ""one"";
		public bool ShowIt { get { return _show; } set { _show = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(""ShowIt"")); } }
		public string Caption { get { return _caption; } set { _caption = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(""Caption"")); } }
		public Sample() { InitializeComponent(); }
	}
}";
		var type = GeneratedPage.Build(GeneratedPage.Xaml(xaml), code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var panel = (StackPanel)page.Content;
			Assert.Null(Field<TextBlock>(page, "Maybe"));

			type.GetProperty("ShowIt")!.SetValue(page, true);
			var maybe = Field<TextBlock>(page, "Maybe");
			Assert.NotNull(maybe);
			Assert.Same(maybe, panel.Children[1]);
			Assert.Equal("one", maybe!.Text);

			type.GetProperty("Caption")!.SetValue(page, "two");
			Assert.Equal("two", maybe.Text);

			type.GetProperty("ShowIt")!.SetValue(page, false);
			Assert.Null(Field<TextBlock>(page, "Maybe"));
			Assert.NotSame(maybe, panel.Children[1]);
			Assert.Equal(2, panel.Children.Count);
		});
	}

	[Fact]
	public void A_deferred_element_in_a_grid_cell_keeps_its_cell()
	{
		const string xaml = @"
<Grid>
	<Grid.RowDefinitions><RowDefinition Height=""Auto""/><RowDefinition Height=""Auto""/></Grid.RowDefinitions>
	<TextBlock Text=""r0""/>
	<TextBlock x:Name=""Row1"" x:Load=""False"" Grid.Row=""1"" Text=""r1""/>
</Grid>";
		var type = GeneratedPage.Build(GeneratedPage.Xaml(xaml), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var row1 = (TextBlock)page.FindName("Row1");
			Assert.Equal(1, Grid.GetRow(row1));
			Assert.Equal(2, ((Grid)page.Content).Children.Count);
			Assert.Same(row1, ((Grid)page.Content).Children.Last());
		});
	}
}
