using System;
using System.Linq;
using Gtk4.MarkupCompiler.WinUI;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Theme animations, theme transitions and the new key frames written in XAML, against the real runtime.</summary>
public class ThemeAnimationXamlTests
{
	static string Gen(string body, out WinUIXamlCodeGenerator generator)
	{
		generator = new WinUIXamlCodeGenerator { ItemType = "Page" };
		generator.SetReferencePaths(RealPaths);
		return generator.Generate(Page(body), out _, "Test.xaml", "TestApp");
	}

	[Fact]
	public void Theme_animations_in_a_storyboard_compile_with_their_properties()
	{
		string code = Gen(
			"<Page.Resources><Storyboard x:Key=\"S\">"
			+ "<FadeInThemeAnimation TargetName=\"Box\"/>"
			+ "<FadeOutThemeAnimation Storyboard.TargetName=\"Box\"/>"
			+ "<PopInThemeAnimation TargetName=\"Box\" FromHorizontalOffset=\"10\" FromVerticalOffset=\"-4\"/>"
			+ "<PopOutThemeAnimation TargetName=\"Box\"/>"
			+ "<PointerDownThemeAnimation TargetName=\"Box\"/><PointerUpThemeAnimation TargetName=\"Box\"/>"
			+ "<RepositionThemeAnimation TargetName=\"Box\" FromHorizontalOffset=\"5\"/>"
			+ "<DrillInThemeAnimation EntranceTargetName=\"Box\" ExitTargetName=\"Box\"/>"
			+ "<DrillOutThemeAnimation EntranceTargetName=\"Box\" ExitTargetName=\"Box\"/>"
			+ "<SplitOpenThemeAnimation OpenedTargetName=\"Box\" ClosedTargetName=\"Box\" ContentTargetName=\"Box\" "
			+ "OpenedLength=\"200\" ClosedLength=\"40\" OffsetFromCenter=\"0\" ContentTranslationOffset=\"30\" "
			+ "ContentTranslationDirection=\"Left\"/>"
			+ "<SplitCloseThemeAnimation OpenedTargetName=\"Box\" ClosedTargetName=\"Box\" ContentTargetName=\"Box\"/>"
			+ "<SwipeBackThemeAnimation TargetName=\"Box\" FromHorizontalOffset=\"20\"/>"
			+ "<SwipeHintThemeAnimation TargetName=\"Box\" ToHorizontalOffset=\"-20\"/>"
			+ "<DragItemThemeAnimation TargetName=\"Box\"/>"
			+ "<DragOverThemeAnimation TargetName=\"Box\" Direction=\"Right\" ToOffset=\"12\"/>"
			+ "<DropTargetItemThemeAnimation TargetName=\"Box\"/>"
			+ "</Storyboard></Page.Resources><Border x:Name=\"Box\"/>", out var generator);
		Assert.Contains("new global::Microsoft.UI.Xaml.Media.Animation.FadeInThemeAnimation", code);
		Assert.Contains("new global::Microsoft.UI.Xaml.Media.Animation.SplitOpenThemeAnimation", code);
		Assert.Contains("new global::Microsoft.UI.Xaml.Media.Animation.DragOverThemeAnimation", code);
		Assert.DoesNotContain(generator.Messages, m => m.Contains("ThemeAnimation"));
		AssertCompiles(code);
	}

	[Fact]
	public void Theme_transitions_on_elements_panels_and_content_hosts_compile()
	{
		string code = Gen(
			"<Grid><Grid.ChildrenTransitions><TransitionCollection><AddDeleteThemeTransition/><ReorderThemeTransition/>"
			+ "<EntranceThemeTransition/><RepositionThemeTransition/></TransitionCollection></Grid.ChildrenTransitions>"
			+ "<Border><Border.Transitions><TransitionCollection>"
			+ "<EdgeUIThemeTransition Edge=\"Bottom\"/><PaneThemeTransition Edge=\"Right\"/>"
			+ "<PopupThemeTransition FromHorizontalOffset=\"3\" FromVerticalOffset=\"-3\"/>"
			+ "</TransitionCollection></Border.Transitions></Border>"
			+ "<ContentControl><ContentControl.ContentTransitions><TransitionCollection>"
			+ "<ContentThemeTransition HorizontalOffset=\"10\" VerticalOffset=\"20\"/>"
			+ "<NavigationThemeTransition><NavigationThemeTransition.DefaultNavigationTransitionInfo>"
			+ "<DrillInNavigationTransitionInfo/></NavigationThemeTransition.DefaultNavigationTransitionInfo>"
			+ "</NavigationThemeTransition></TransitionCollection></ContentControl.ContentTransitions></ContentControl>"
			+ "<ItemsControl><ItemsControl.ItemContainerTransitions><TransitionCollection><AddDeleteThemeTransition/>"
			+ "</TransitionCollection></ItemsControl.ItemContainerTransitions></ItemsControl></Grid>", out var generator);
		Assert.Contains("new global::Microsoft.UI.Xaml.Media.Animation.EdgeUIThemeTransition", code);
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.Primitives.EdgeTransitionLocation.Bottom", code);
		Assert.Contains("new global::Microsoft.UI.Xaml.Media.Animation.NavigationThemeTransition", code);
		Assert.DoesNotContain(generator.Messages, m => m.Contains("Transition"));
		AssertCompiles(code);
	}

	[Fact]
	public void Point_and_Color_key_frames_compile()
	{
		string code = Gen(
			"<Page.Resources><Storyboard x:Key=\"S\">"
			+ "<PointAnimationUsingKeyFrames Storyboard.TargetName=\"Box\" Storyboard.TargetProperty=\"RenderTransformOrigin\">"
			+ "<LinearPointKeyFrame KeyTime=\"0:0:1\" Value=\"1,0.5\"/><DiscretePointKeyFrame KeyTime=\"0:0:2\" Value=\"0,0\"/>"
			+ "<EasingPointKeyFrame KeyTime=\"0:0:3\" Value=\"1,1\"><EasingPointKeyFrame.EasingFunction><CubicEase/>"
			+ "</EasingPointKeyFrame.EasingFunction></EasingPointKeyFrame>"
			+ "<SplinePointKeyFrame KeyTime=\"0:0:4\" Value=\"0.5,0.5\" KeySpline=\"0.1,0.9 0.2,1\"/>"
			+ "</PointAnimationUsingKeyFrames>"
			+ "<ColorAnimationUsingKeyFrames Storyboard.TargetName=\"Box\" "
			+ "Storyboard.TargetProperty=\"(Border.Background).(SolidColorBrush.Color)\">"
			+ "<EasingColorKeyFrame KeyTime=\"0:0:1\" Value=\"Red\"><EasingColorKeyFrame.EasingFunction><QuadraticEase/>"
			+ "</EasingColorKeyFrame.EasingFunction></EasingColorKeyFrame>"
			+ "<SplineColorKeyFrame KeyTime=\"0:0:2\" Value=\"Blue\" KeySpline=\"0.1,0.9 0.2,1\"/>"
			+ "</ColorAnimationUsingKeyFrames></Storyboard></Page.Resources>"
			+ "<Border x:Name=\"Box\" Background=\"Black\"/>", out var generator);
		Assert.Contains("new global::Microsoft.UI.Xaml.Media.Animation.PointAnimationUsingKeyFrames", code);
		Assert.Contains("new global::Microsoft.UI.Xaml.Media.Animation.SplinePointKeyFrame", code);
		Assert.Contains("new global::Microsoft.UI.Xaml.Media.Animation.EasingColorKeyFrame", code);
		Assert.Contains("KeyFrames.Add(", code);
		Assert.DoesNotContain(generator.Messages, m => m.Contains("KeyFrame"));
		AssertCompiles(code);
	}
}
