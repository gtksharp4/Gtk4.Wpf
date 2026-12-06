using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>The automation attached properties in XAML, compiled against the real runtime.</summary>
public class AutomationRealRuntimeTests
{
	const string Body = @"
<StackPanel AutomationProperties.LandmarkType=""Main"" AutomationProperties.LocalizedLandmarkType=""Haupt""
            AutomationProperties.AutomationControlType=""Pane"" AutomationProperties.HeadingLevel=""Level2"">
  <TextBlock x:Name=""Title"" Text=""Hello"" AutomationProperties.FullDescription=""The title of the page""
             AutomationProperties.Level=""2"" AutomationProperties.PositionInSet=""1""
             AutomationProperties.SizeOfSet=""3"" AutomationProperties.IsDialog=""False""
             AutomationProperties.Culture=""1031"" AutomationProperties.LiveSetting=""Polite""
             AutomationProperties.AccessibilityView=""Content""/>
  <Button AutomationProperties.AutomationId=""go"" AutomationProperties.IsPeripheral=""True""
          AutomationProperties.IsDataValidForForm=""True"" AutomationProperties.ItemType=""Command""
          AutomationProperties.AccessKey=""Alt+G""/>
</StackPanel>";

	[Fact]
	public void The_automation_attached_properties_compile_against_the_real_runtime()
	{
		string code = Gen(Page(Body));
		AssertCompiles("global using global::System;", Usings + code, Usings + "namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }");
	}

	[Fact]
	public void The_new_attached_properties_are_set_through_their_setters()
	{
		string code = Gen(Page(Body));
		Assert.Contains("AutomationProperties.SetLandmarkType(", code);
		Assert.Contains("AutomationProperties.SetFullDescription(", code);
		Assert.Contains("AutomationProperties.SetAutomationControlType(", code);
	}
}
