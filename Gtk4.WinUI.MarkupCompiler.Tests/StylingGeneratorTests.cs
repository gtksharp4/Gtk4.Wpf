using System;
using System.Linq;
using Gtk4.MarkupCompiler;
using Gtk4.MarkupCompiler.WinUI;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>The styling front end (Style, Setter, ControlTemplate, TemplateBinding, visual states), against the real runtime.</summary>
public class StylingGeneratorTests
{
	static string Resources(string content) => Gen(Page("<Page.Resources>" + content + "</Page.Resources><Grid/>"));

	[Fact]
	public void A_style_without_a_key_is_keyed_by_its_target_type_and_setters_name_dependency_properties()
	{
		string code = Resources("<Style TargetType=\"Button\"><Setter Property=\"Width\" Value=\"120\"/>"
			+ "<Setter Property=\"Grid.Row\" Value=\"2\"/></Style>");
		Assert.Contains("typeof(global::Microsoft.UI.Xaml.Controls.Button)", code);
		Assert.Contains("TargetType = typeof(global::Microsoft.UI.Xaml.Controls.Button)", code.Replace("\r", "").Replace("\n", " ")
			.Replace("\t", ""), StringComparison.Ordinal);
		Assert.Contains(".Property = global::Microsoft.UI.Xaml.Controls.Button.WidthProperty;", code);
		Assert.Contains(".Value = 120;", code);
		Assert.Contains(".Property = global::Microsoft.UI.Xaml.Controls.Grid.RowProperty;", code);
		Assert.Contains(".Value = 2;", code);
		AssertCompiles(code);
	}

	[Fact]
	public void A_keyed_style_with_BasedOn_and_a_template_setter_compiles()
	{
		string code = Resources(
			"<Style x:Key=\"Base\" TargetType=\"Button\"><Setter Property=\"Padding\" Value=\"4,2\"/></Style>"
			+ "<Style x:Key=\"Fancy\" TargetType=\"Button\" BasedOn=\"{StaticResource Base}\">"
			+ "<Setter Property=\"Template\"><Setter.Value><ControlTemplate TargetType=\"Button\">"
			+ "<Border x:Name=\"Root\" Background=\"{TemplateBinding Background}\"><ContentPresenter Content=\"{TemplateBinding Content}\"/>"
			+ "</Border></ControlTemplate></Setter.Value></Setter></Style>");
		Assert.Contains("[\"Base\"]", code);
		Assert.Contains("BasedOn = (global::Microsoft.UI.Xaml.Style)__GFStaticResource(\"Base\"", code);
		Assert.Contains("GtkTemplateRuntime.CreateControlTemplate(typeof(global::Microsoft.UI.Xaml.Controls.Button), __owner", code);
		Assert.Contains("RelativeSourceMode.TemplatedParent", code);
		Assert.DoesNotContain("this.Root", code);
		AssertCompiles(code);
	}

	[Fact]
	public void Names_inside_a_template_are_scoped_to_it_and_create_no_fields()
	{
		string template = "<ControlTemplate TargetType=\"Button\"><Grid x:Name=\"Root\"><TextBlock x:Name=\"Label\"/></Grid></ControlTemplate>";
		string code = Gen(Page("<Page.Resources><Style TargetType=\"Button\"><Setter Property=\"Template\"><Setter.Value>"
			+ template + "</Setter.Value></Setter></Style></Page.Resources><Button x:Name=\"Root\"/>"));
		Assert.DoesNotContain("Label;", code);
		Assert.Contains("this.Root = ", code);
		AssertCompiles(code);
	}

	[Fact]
	public void A_visual_state_setter_target_is_typed_from_the_named_element()
	{
		string code = Resources("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Border x:Name=\"Chrome\">"
			+ "<VisualStateManager.VisualStateGroups><VisualStateGroup x:Name=\"CommonStates\">"
			+ "<VisualState x:Name=\"PointerOver\"><VisualState.Setters><Setter Target=\"Chrome.Background\" Value=\"Red\"/>"
			+ "<Setter Target=\"Chrome.Opacity\" Value=\"0.5\"/></VisualState.Setters></VisualState>"
			+ "</VisualStateGroup></VisualStateManager.VisualStateGroups></Border></ControlTemplate>");
		Assert.Contains("VisualStateManager.GetVisualStateGroups(", code);
		Assert.Contains("GtkTemplateRuntime.SetName(", code);
		Assert.Contains("new global::Microsoft.UI.Xaml.PropertyPath(\"Chrome.Background\")", code);
		Assert.Contains(".Value = 0.5;", code);
		Assert.Contains("(global::Microsoft.UI.Xaml.Media.Brush)global::Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(typeof(global::Microsoft.UI.Xaml.Media.Brush), \"Red\")", code);
		AssertCompiles(code);
	}

	[Fact]
	public void Storyboards_with_attached_target_properties_triggers_and_easing_compile()
	{
		string code = Resources("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Border x:Name=\"Chrome\">"
			+ "<VisualStateManager.VisualStateGroups><VisualStateGroup>"
			+ "<VisualState x:Name=\"Wide\"><VisualState.StateTriggers><AdaptiveTrigger MinWindowWidth=\"720\"/></VisualState.StateTriggers>"
			+ "<Storyboard RepeatBehavior=\"2x\" AutoReverse=\"True\">"
			+ "<DoubleAnimation Storyboard.TargetName=\"Chrome\" Storyboard.TargetProperty=\"Opacity\" From=\"0\" To=\"1\" Duration=\"0:0:0.25\">"
			+ "<DoubleAnimation.EasingFunction><CubicEase EasingMode=\"EaseOut\"/></DoubleAnimation.EasingFunction></DoubleAnimation>"
			+ "<ColorAnimation Storyboard.TargetName=\"Chrome\" Storyboard.TargetProperty=\"(Border.Background).(SolidColorBrush.Color)\" To=\"Red\" Duration=\"0:0:1\"/>"
			+ "<DoubleAnimationUsingKeyFrames Storyboard.TargetName=\"Chrome\" Storyboard.TargetProperty=\"Width\">"
			+ "<EasingDoubleKeyFrame KeyTime=\"0:0:1\" Value=\"10\"/><SplineDoubleKeyFrame KeyTime=\"0:0:2\" Value=\"20\"/></DoubleAnimationUsingKeyFrames>"
			+ "</Storyboard></VisualState></VisualStateGroup></VisualStateManager.VisualStateGroups></Border></ControlTemplate>");
		Assert.Contains("Storyboard.SetTargetName(", code);
		Assert.Contains("Storyboard.SetTargetProperty(", code);
		Assert.Contains("\"(Border.Background).(SolidColorBrush.Color)\"", code);
		AssertCompiles(code);
	}

	[Fact]
	public void TemplateBinding_on_a_property_becomes_a_one_way_templated_parent_binding()
	{
		string code = Resources("<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><Border Background=\"{TemplateBinding Background}\" "
			+ "Padding=\"{TemplateBinding Padding}\"/></ControlTemplate>");
		Assert.Contains("BindingOperations.SetBinding(", code);
		Assert.Contains("Border.BackgroundProperty", code);
		Assert.Contains("BindingMode.OneWay", code);
		AssertCompiles(code);
	}

	[Fact]
	public void ContentTemplate_and_ContentTransitions_template_bindings_bind()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(RealPaths);
		string code = gen.Generate(Page("<Page.Resources><ControlTemplate x:Key=\"T\" TargetType=\"Button\">"
			+ "<ContentPresenter Content=\"{TemplateBinding Content}\" ContentTemplate=\"{TemplateBinding ContentTemplate}\""
			+ " ContentTransitions=\"{TemplateBinding ContentTransitions}\"/>"
			+ "</ControlTemplate></Page.Resources><Grid/>"), out _, "Test.xaml", "TestApp");
		Assert.Contains("ContentPresenter.ContentTemplateProperty", code);
		Assert.Contains("ContentPresenter.ContentTransitionsProperty", code);
		Assert.DoesNotContain(gen.Messages, m => m.Contains("ContentTransitions"));
		Assert.DoesNotContain(gen.Messages, m => m.Contains("'ContentTemplate'"));
		AssertCompiles(code);
	}

	[Fact]
	public void Style_and_template_mistakes_are_reported_with_the_line()
	{
		var e1 = Assert.Throws<XamlCodeGeneratorException>(() => Resources(
			"<Style TargetType=\"Button\"><Setter Property=\"NoSuchThing\" Value=\"1\"/></Style>"));
		Assert.Contains("NoSuchThing", e1.Message);
		var e2 = Assert.Throws<XamlCodeGeneratorException>(() => Resources(
			"<Style TargetType=\"Button\"><Setter Property=\"Content\" Value=\"1\"/></Style><Style TargetType=\"Button\"/>"
			+ "<ControlTemplate x:Key=\"T\"><Grid/><Grid/></ControlTemplate>"));
		Assert.Contains("exactly one root", e2.Message);
		var e3 = Assert.Throws<XamlCodeGeneratorException>(() => Resources(
			"<Style TargetType=\"Button\"><Setter Value=\"1\"/></Style>"));
		Assert.Contains("Property", e3.Message);
		var e4 = Assert.Throws<XamlCodeGeneratorException>(() => Resources(
			"<ControlTemplate x:Key=\"T\" TargetType=\"Button\"><TextBlock Text=\"{x:Bind Foo}\"/></ControlTemplate>"));
		Assert.Contains("ControlTemplate", e4.Message);
	}

	[Fact]
	public void A_project_control_can_be_the_target_of_a_style_and_a_template()
	{
		string code = Gen(Page("<Page.Resources><Style TargetType=\"local:Chip\"><Setter Property=\"Background\" Value=\"Red\"/>"
			+ "<Setter Property=\"Template\"><Setter.Value><ControlTemplate TargetType=\"local:Chip\"><Border/></ControlTemplate>"
			+ "</Setter.Value></Setter></Style></Page.Resources><local:Chip/>"));
		Assert.Contains("typeof(global::TestApp.Chip)", code);
		Assert.Contains("global::TestApp.Chip.BackgroundProperty", code);
		AssertCompiles(code, "namespace TestApp { public class Chip : global::Microsoft.UI.Xaml.Controls.ContentControl {} "
			+ "public partial class Sample : global::Microsoft.UI.Xaml.Controls.Page {} }");
	}
}
