using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class XBindRuntimeTests : GtkTestBase
{
	const string Code = @"
using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
namespace GenApp
{
	public class Upper : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, string language) =>
			((string)value).ToUpperInvariant() + parameter;
		public object ConvertBack(object value, Type targetType, object parameter, string language) =>
			((string)value).ToLowerInvariant();
	}
	public static class Helpers
	{
		public static string Shout(string s) => s + ""!"";
	}
	public partial class Sample : Page
	{
		public Gtk4.WinUI.Tests.MainViewModel ViewModel { get; set; }
		public Sample() { InitializeComponent(); }
		public void Update() { Bindings.Update(); }
		public void Stop() { Bindings.StopTracking(); }
		public void Start() { Bindings.Initialize(); }
	}
}";

	const string Body = @"
<StackPanel>
	<StackPanel.Resources><local:Upper x:Key=""up""/></StackPanel.Resources>
	<TextBlock x:Name=""Title"" Text=""{x:Bind ViewModel.Title, Mode=OneWay}""/>
	<TextBlock x:Name=""Count"" Text=""{x:Bind ViewModel.Count, Mode=OneWay}""/>
	<TextBlock x:Name=""Once"" Text=""{x:Bind ViewModel.Title}""/>
	<TextBlock x:Name=""Edit"" Text=""{x:Bind ViewModel.Title, Mode=TwoWay}""/>
	<TextBlock x:Name=""Fn"" Text=""{x:Bind ViewModel.Describe(ViewModel.Count, 'x'), Mode=OneWay}""/>
	<TextBlock x:Name=""Up"" Text=""{x:Bind ViewModel.Title, Mode=OneWay, Converter={StaticResource up}, ConverterParameter='?'}""/>
	<TextBlock x:Name=""Safe"" Text=""{x:Bind ViewModel.Friend.Name, Mode=OneWay, FallbackValue='none'}""/>
	<TextBlock x:Name=""Static"" Text=""{x:Bind local:Helpers.Shout(ViewModel.Title), Mode=OneWay}""/>
	<TextBlock x:Name=""Element"" Text=""{x:Bind Title.Text, Mode=OneWay}""/>
	<Button x:Name=""Btn"" Click=""{x:Bind ViewModel.Increment}""/>
</StackPanel>";

	static (FrameworkElement page, T vm) Create<T>(Type type, T vm) where T : class
	{
		var page = (FrameworkElement)Activator.CreateInstance(type)!;
		type.GetProperty("ViewModel")!.SetValue(page, vm);
		type.GetMethod("Update")!.Invoke(page, null);
		return (page, vm);
	}

	static TextBlock Field(FrameworkElement page, string name) =>
		(TextBlock)page.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
			| System.Reflection.BindingFlags.NonPublic)!.GetValue(page)!;

	[Fact]
	public void A_generated_page_binds_a_CommunityToolkit_style_view_model_both_ways()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		Run(() =>
		{
			var vm = new MainViewModel();
			var (page, _) = Create(type, vm);
			Assert.Equal("Hello", Field(page, "Title").Text);
			Assert.Equal("0", Field(page, "Count").Text);
			Assert.Equal("Hello", Field(page, "Once").Text);

			vm.Increment();
			vm.Increment();
			Assert.Equal("2", Field(page, "Count").Text);
			Assert.Equal("Hello2x".Replace("Hello", ""), Field(page, "Fn").Text.Replace("Hello", ""));
			Assert.Equal("2x", Field(page, "Fn").Text);

			vm.Title = "Hi";
			Assert.Equal("Hi", Field(page, "Title").Text);
			Assert.Equal("Hello", Field(page, "Once").Text);
			Assert.Equal("HI?", Field(page, "Up").Text);
			Assert.Equal("Hi!", Field(page, "Static").Text);
			Assert.Equal("Hi", Field(page, "Element").Text);

			Field(page, "Edit").Text = "typed";
			Assert.Equal("typed", vm.Title);
			Assert.Equal("typed", Field(page, "Title").Text);

			Assert.Equal("none", Field(page, "Safe").Text);
			vm.Friend = new FriendViewModel { Name = "Zed" };
			Assert.Equal("Zed", Field(page, "Safe").Text);
			vm.Friend.Name = "Yan";
			Assert.Equal("Yan", Field(page, "Safe").Text);
			vm.Friend = null;
			Assert.Equal("none", Field(page, "Safe").Text);
		});
	}


	[Fact]
	public void RelativeSource_Self_binds_in_xaml()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(
			"<TextBlock x:Name=\"T\" Tag=\"viaTag\" Text=\"{Binding Tag, RelativeSource={RelativeSource Self}}\"/>"),
			"namespace GenApp { public partial class Sample : Microsoft.UI.Xaml.Controls.Page "
			+ "{ public Sample() { InitializeComponent(); } } }");
		Run(() =>
		{
			var page = (FrameworkElement)Activator.CreateInstance(type)!;
			Assert.Equal("viaTag", Field(page, "T").Text);
		});
	}

	[Fact]
	public void A_null_reference_thrown_by_user_code_is_not_swallowed_by_a_binding()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(
			"<TextBlock x:Name=\"T\" Text=\"{x:Bind local:Bugs.Boom('x'), FallbackValue='hidden'}\"/>"),
			"namespace GenApp { public static class Bugs { public static string Boom(string s) "
			+ "{ string t = null; return t.Length.ToString(); } } "
			+ "public partial class Sample : Microsoft.UI.Xaml.Controls.Page { public Sample() { InitializeComponent(); } } }");
		Run(() =>
		{
			var ex = Assert.ThrowsAny<Exception>(() => Activator.CreateInstance(type));
			Exception? inner = ex;
			while (inner != null && inner is not NullReferenceException) inner = inner.InnerException;
			Assert.NotNull(inner);
		});
	}
	[Fact]
	public void An_event_binding_calls_the_view_model_and_is_a_no_op_without_one()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		Run(() =>
		{
			var vm = new MainViewModel();
			var (page, _) = Create(type, vm);
			var button = (Button)type.GetField("Btn", System.Reflection.BindingFlags.Instance
				| System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)!.GetValue(page)!;
			((System.Windows.Controls.Button)button.Peer).AutomationClick();
			Assert.Equal(1, vm.Count);
			Assert.Equal("1", Field(page, "Count").Text);
			type.GetProperty("ViewModel")!.SetValue(page, null);
			((System.Windows.Controls.Button)button.Peer).AutomationClick();
			Assert.Equal(1, vm.Count);
		});
	}

	[Fact]
	public void StopTracking_ends_updates_and_Initialize_resumes_them()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		Run(() =>
		{
			var vm = new MainViewModel();
			var (page, _) = Create(type, vm);
			type.GetMethod("Stop")!.Invoke(page, null);
			vm.Title = "silent";
			Assert.Equal("Hello", Field(page, "Title").Text);
			Field(page, "Edit").Text = "ignored";
			Assert.Equal("silent", vm.Title);
			type.GetMethod("Start")!.Invoke(page, null);
			Assert.Equal("silent", Field(page, "Title").Text);
			vm.Title = "again";
			Assert.Equal("again", Field(page, "Title").Text);
		});
	}

	[Fact]
	public void Update_rereads_OneTime_bindings_once_the_view_model_is_set_after_construction()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Body), Code);
		Run(() =>
		{
			var page = (FrameworkElement)Activator.CreateInstance(type)!;
			Assert.Equal(string.Empty, Field(page, "Once").Text);
			type.GetProperty("ViewModel")!.SetValue(page, new MainViewModel { Title = "late" });
			type.GetMethod("Update")!.Invoke(page, null);
			Assert.Equal("late", Field(page, "Once").Text);
			Assert.Equal("late", Field(page, "Title").Text);
		});
	}

	[Fact]
	public void A_project_declared_control_and_converter_resource_work()
	{
		string code = System.Text.RegularExpressions.Regex.Replace(Code, @"public void (Update|Stop|Start)\(\) \{[^}]*\}", "")
			.Replace("public static class Helpers", @"public class Badge : Button
	{
		public int Count { get; set; }
		public string Label { get; set; } = """";
	}
	public static class Helpers");
		var type = GeneratedPage.Build(GeneratedPage.Xaml(
			"<StackPanel><local:Badge x:Name=\"B\" Count=\"3\" Label=\"hi\"/></StackPanel>"), code);
		Run(() =>
		{
			var page = (FrameworkElement)Activator.CreateInstance(type)!;
			var badge = type.GetField("B", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
				| System.Reflection.BindingFlags.NonPublic)!.GetValue(page)!;
			Assert.Equal(3, badge.GetType().GetProperty("Count")!.GetValue(badge));
			Assert.Equal("hi", badge.GetType().GetProperty("Label")!.GetValue(badge));
			Assert.Equal("B", ((FrameworkElement)badge).Name);
		});
	}
}
