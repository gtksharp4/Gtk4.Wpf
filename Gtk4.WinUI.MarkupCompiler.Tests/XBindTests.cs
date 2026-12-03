using System;
using System.Linq;
using Gtk4.MarkupCompiler;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

public class XBindTests
{
	const string ViewModel = @"
namespace TestApp
{
	public class Person : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;
		string _name = ""Ann"";
		public string Name { get => _name; set { _name = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name))); } }
		public int Count { get; set; }
		public bool IsOn { get; set; }
		public Person? Friend { get; set; }
		public System.Collections.Generic.List<string> Items { get; } = new();
		public void OnClick() { }
		public void OnClickArgs(object sender, RoutedEventArgs e) { }
		public string Format(int n, string suffix) => n + suffix;
		public void SetName(string name) { Name = name; }
	}
	public static class Helpers
	{
		public static string Shout(string s) => s.ToUpperInvariant();
		public static string Twice(int n) => (n * 2).ToString();
	}
	public class Upper : IValueConverter
	{
		public object Convert(object value, Type targetType, object parameter, string language) => ((string)value).ToUpperInvariant();
		public object ConvertBack(object value, Type targetType, object parameter, string language) => ((string)value).ToLowerInvariant();
	}
}";

	const string CodeBehind = Usings + @"
namespace TestApp
{
	public partial class Sample : Page
	{
		public Person ViewModel { get; set; } = new Person();
		public Sample() { InitializeComponent(); }
		void Handle(object s, RoutedEventArgs e) { }
	}
}";

	static string Compiles(string body, string extraNs = "", string vm = ViewModel, string behind = CodeBehind)
	{
		string code = Gen(Page(body, extraNs));
		AssertCompiles(Usings + vm, behind, code);
		return code;
	}

	static string Fails(string body)
		=> Assert.Throws<XamlCodeGeneratorException>(() => Gen(Page(body))).Message;

	[Fact]
	public void OneTime_is_the_default_mode_and_emits_no_tracking()
	{
		string code = Compiles("<TextBlock Text=\"{x:Bind ViewModel.Name}\"/>");
		Assert.Contains("Mode = 0", code);
		Assert.DoesNotContain("Steps =", code);
		Assert.Contains("this.Bindings.Initialize();", code);
	}

	[Fact]
	public void OneWay_tracks_every_property_of_the_path()
	{
		string code = Compiles("<TextBlock Text=\"{x:Bind ViewModel.Friend.Name, Mode=OneWay}\"/>");
		Assert.Contains("Mode = 1", code);
		Assert.Contains("Name = \"ViewModel\"", code);
		Assert.Contains("Name = \"Friend\"", code);
		Assert.Contains("Name = \"Name\"", code);
	}

	[Fact]
	public void TwoWay_writes_back_through_the_path()
	{
		string code = Compiles("<TextBlock Text=\"{x:Bind ViewModel.Name, Mode=TwoWay}\"/>");
		Assert.Contains("AssignBack(() => this.ViewModel.Name", code);
		Assert.Contains("Property = global::Microsoft.UI.Xaml.Controls.TextBlock.TextProperty", code);
	}

	[Fact]
	public void x_DefaultBindMode_applies_to_the_subtree_and_an_explicit_Mode_wins()
	{
		string code = Compiles("<StackPanel><StackPanel x:DefaultBindMode=\"OneWay\">"
			+ "<TextBlock Text=\"{x:Bind ViewModel.Name}\"/>"
			+ "<TextBlock Text=\"{x:Bind ViewModel.Name, Mode=OneTime}\"/></StackPanel>"
			+ "<TextBlock Text=\"{x:Bind ViewModel.Name}\"/></StackPanel>");
		var modes = System.Text.RegularExpressions.Regex.Matches(code, @"Mode = (\d)")
			.Select(m => m.Groups[1].Value).ToArray();
		Assert.Equal(new[] { "1", "0", "0" }, modes);
	}

	[Fact]
	public void Function_bindings_with_arguments_and_static_functions_compile()
	{
		string code = Compiles("<StackPanel>"
			+ "<TextBlock Text=\"{x:Bind ViewModel.Format(ViewModel.Count, 'x'), Mode=OneWay}\"/>"
			+ "<TextBlock Text=\"{x:Bind local:Helpers.Shout(ViewModel.Name)}\"/>"
			+ "<TextBlock Text=\"{x:Bind local:Helpers.Twice(5)}\"/></StackPanel>");
		Assert.Contains("this.ViewModel.Format(this.ViewModel.Count, \"x\")", code);
		Assert.Contains("global::TestApp.Helpers.Shout(this.ViewModel.Name)", code);
		Assert.Contains("global::TestApp.Helpers.Twice(5)", code);
	}

	[Fact]
	public void Indexers_casts_and_named_elements_compile()
	{
		Compiles("<StackPanel><TextBlock x:Name=\"Src\" Text=\"s\"/>"
			+ "<TextBlock Text=\"{x:Bind ViewModel.Items[0]}\"/>"
			+ "<TextBlock Text=\"{x:Bind Src.Text, Mode=OneWay}\"/>"
			+ "<TextBlock Text=\"{x:Bind ((local:Person)ViewModel).Name}\"/></StackPanel>");
	}

	[Fact]
	public void Converter_FallbackValue_and_TargetNullValue_compile()
	{
		string code = Compiles("<Page.Resources><local:Upper x:Key=\"up\"/></Page.Resources>"
			+ "<TextBlock Text=\"{x:Bind ViewModel.Friend.Name, Mode=OneWay, Converter={StaticResource up}, "
			+ "FallbackValue='none', TargetNullValue='nil', ConverterLanguage=fr}\"/>");
		Assert.Contains("Fallback = () => (object)(\"none\")", code);
		Assert.Contains("TargetNull = () => (object)(\"nil\")", code);
		Assert.Contains("IValueConverter", code);
	}

	[Fact]
	public void The_root_object_as_an_empty_path_and_Path_named_are_accepted()
	{
		Compiles("<StackPanel><TextBlock Tag=\"{x:Bind}\"/><TextBlock Text=\"{x:Bind Path=ViewModel.Name}\"/></StackPanel>");
	}

	[Fact]
	public void Event_bindings_accept_a_parameterless_method_and_one_with_event_arguments()
	{
		string code = Compiles("<StackPanel><Button Click=\"{x:Bind ViewModel.OnClick}\"/>"
			+ "<Button Click=\"{x:Bind ViewModel.OnClickArgs}\"/><Button Click=\"Handle\"/></StackPanel>");
		Assert.Contains("__GFHandler1(this.ViewModel.OnClick)", code);
	}

	[Fact]
	public void BindBack_calls_the_named_method()
	{
		string code = Compiles("<TextBlock Text=\"{x:Bind ViewModel.Name, Mode=TwoWay, BindBack=ViewModel.SetName}\"/>");
		Assert.Contains("CallBack((object)this.ViewModel, null, \"SetName\")", code);
	}

	[Fact]
	public void x_Phase_is_accepted()
		=> Compiles("<TextBlock x:Phase=\"1\" Text=\"{x:Bind ViewModel.Name}\"/>");

	[Fact]
	public void Unknown_options_and_bad_modes_and_read_only_targets_are_errors()
	{
		Assert.Contains("Bogus", Fails("<TextBlock Text=\"{x:Bind ViewModel.Name, Bogus=1}\"/>"));
		Assert.Contains("mode", Fails("<TextBlock Text=\"{x:Bind ViewModel.Name, Mode=Sideways}\"/>"));
		Assert.Contains("BindBack", Fails("<TextBlock Text=\"{x:Bind ViewModel.Name, BindBack=ViewModel.SetName}\"/>"));
		Assert.Contains("writable", Fails("<TextBlock Text=\"{x:Bind ViewModel.Format(1, 'a'), Mode=TwoWay}\"/>"));
	}

	[Fact]
	public void A_wrong_member_is_reported_by_the_C_sharp_compiler()
	{
		string code = Gen(Page("<TextBlock Text=\"{x:Bind ViewModel.Nope}\"/>"));
		var errors = Compile(Usings + ViewModel, CodeBehind, code).GetDiagnostics(TestContext.Current.CancellationToken)
			.Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).ToList();
		Assert.Contains(errors, d => d.GetMessage().Contains("Nope"));
	}

	// ---- types declared in the project ----

	[Fact]
	public void A_project_type_is_created_named_and_given_attributes()
	{
		const string control = @"
namespace TestApp
{
	public class Badge : Microsoft.UI.Xaml.Controls.Button
	{
		public int Count { get; set; }
		public string Label { get; set; } = """";
		public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(""Label"", typeof(string),
			typeof(Badge), new PropertyMetadata(""""));
	}
}";
		string code = Compiles("<StackPanel><local:Badge x:Name=\"B\" Count=\"3\" Label=\"hi\" Tag=\"{x:Null}\"/></StackPanel>",
			vm: ViewModel + control);
		Assert.Contains("new global::TestApp.Badge()", code);
		Assert.Contains("__GFSet(() => __e2.Count", code);
	}

	[Fact]
	public void A_project_type_works_as_a_resource_and_as_a_binding_target()
	{
		Compiles("<Page.Resources><local:Upper x:Key=\"up\"/></Page.Resources>"
			+ "<TextBlock Text=\"{Binding Name, Converter={StaticResource up}}\"/>");
	}


	[Fact]
	public void A_project_namespace_that_merely_starts_with_System_is_a_project_type()
		=> Assert.Contains("global::SystemMonitor.Gauge", Gen(Page("<s:Gauge/>", "xmlns:s=\"using:SystemMonitor\"")));
	[Fact]
	public void A_framework_namespace_typo_is_still_an_error()
		=> Assert.Contains("Nope", Assert.Throws<XamlCodeGeneratorException>(
			() => Gen(Page("<c:Nope/>", "xmlns:c=\"using:Microsoft.UI.Xaml.Controls\""))).Message);
}
