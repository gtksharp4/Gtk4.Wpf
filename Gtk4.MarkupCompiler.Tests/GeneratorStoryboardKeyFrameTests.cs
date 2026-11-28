using Xunit;

namespace Gtk4.MarkupCompiler.Tests;

/// <summary>Key-frame animations, bound animation values and named freezables in storyboards (KeySplineAnimations).</summary>
public class GeneratorStoryboardKeyFrameTests : GeneratorV2TestBase
{
	const string Stub = "namespace App { public partial class P { } }";

	const string Xaml = "<Page " + Head + @" x:Class=""App.P"">
<Page.Resources>
	<Storyboard x:Key=""sb"">
		<DoubleAnimationUsingKeyFrames Storyboard.TargetName=""T"" Storyboard.TargetProperty=""Y"" Duration=""0:0:4"">
			<DiscreteDoubleKeyFrame Value=""100"" KeyTime=""0%"" />
			<SplineDoubleKeyFrame x:Name=""spl"" Value=""10"" KeyTime=""100%"" KeySpline=""0.1,0.2 0.3,0.4"" />
		</DoubleAnimationUsingKeyFrames>
		<DoubleAnimation Storyboard.TargetName=""b"" Storyboard.TargetProperty=""Width""
			To=""{Binding ElementName=b, Path=ActualWidth}"" Duration=""0:0:1"" />
	</Storyboard>
</Page.Resources>
<StackPanel>
	<Button Name=""b"" />
	<Path><Path.Data><GeometryGroup><LineGeometry><LineGeometry.Transform>
		<TranslateTransform x:Name=""T"" Y=""1"" /></LineGeometry.Transform></LineGeometry></GeometryGroup></Path.Data></Path>
</StackPanel>
</Page>";

	[Fact]
	public void Key_frame_animation_is_emitted_with_its_frames_and_names()
	{
		string code = Gen(Xaml, sources: new[] { Stub });

		Assert.Contains("new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames()", code);
		Assert.Contains("DiscreteDoubleKeyFrame()", code);
		Assert.Contains("SplineDoubleKeyFrame()", code);
		Assert.Contains(".KeyFrames.Add(", code);
		Assert.Contains("this.spl = ", code);
		AssertCompiles(code, Stub);
	}

	[Fact]
	public void Binding_on_an_animation_value_binds_the_dependency_property()
	{
		string code = Gen(Xaml, sources: new[] { Stub });

		Assert.Contains("NonElementBinding.TrySetBinding(__anim", code);
		Assert.Contains("DoubleAnimation.ToProperty", code);
		Assert.DoesNotContain(".To = \"{Binding", code);
	}

	[Fact]
	public void Name_on_a_freezable_in_a_geometry_property_element_is_registered()
	{
		string code = Gen(Xaml, sources: new[] { Stub });

		Assert.Contains("RegisterName(\"T\"", code);
		Assert.Contains("this.T = ", code);
	}

	[Fact]
	public void A_binding_on_a_non_element_is_reported_as_not_evaluated()
	{
		var msgs = Messages("<Page " + Head + @" x:Class=""App.P""><StackPanel><TextBox x:Name=""t""/>
<Border><Border.RenderTransform><RotateTransform Angle=""{Binding Text, ElementName=t}""/></Border.RenderTransform>
</Border></StackPanel></Page>");

		Assert.Contains(msgs, m => m.Contains("binding on non-element") && m.Contains("RotateTransform.Angle")
			&& m.Contains("is not evaluated"));
	}

	const string PathXaml = "<Page " + Head + @" x:Class=""App.P""><Page.Resources>
	<Storyboard x:Key=""sb"">
		<MatrixAnimationUsingPath Storyboard.TargetName=""m"" Storyboard.TargetProperty=""Matrix"" Duration=""0:0:5""
			DoesRotateWithTangent=""True"" IsOffsetCumulative=""True"" IsAdditive=""False"">
			<MatrixAnimationUsingPath.PathGeometry>
				<PathGeometry Figures=""M 10,100 C 35,0 135,0 160,100"" />
			</MatrixAnimationUsingPath.PathGeometry>
		</MatrixAnimationUsingPath>
	</Storyboard>
</Page.Resources><Button><Button.RenderTransform><MatrixTransform x:Name=""m"" /></Button.RenderTransform></Button></Page>";

	[Fact]
	public void Other_animation_attributes_are_set_as_dependency_properties()
	{
		string code = Gen(PathXaml, sources: new[] { Stub });

		Assert.Contains(".SetValue(System.Windows.Media.Animation.MatrixAnimationUsingPath" +
			".DoesRotateWithTangentProperty, true);", code);
		Assert.Contains("MatrixAnimationUsingPath.IsOffsetCumulativeProperty, true);", code);
		Assert.Contains("MatrixAnimationUsingPath.IsAdditiveProperty, false);", code);
		AssertCompiles(code, Stub);
	}

	[Fact]
	public void An_unknown_animation_attribute_is_reported_not_silently_dropped()
	{
		var msgs = Messages("<Page " + Head + @" x:Class=""App.P""><Page.Resources><Storyboard x:Key=""sb"">
<MatrixAnimationUsingPath Bogus=""1"" Duration=""0:0:1"" /></Storyboard></Page.Resources></Page>");

		Assert.Contains(msgs, m => m.Contains("attribute Bogus") && m.Contains("not supported"));
	}

	[Fact]
	public void An_animation_property_element_is_built_and_set()
	{
		string code = Gen(PathXaml, sources: new[] { Stub });

		Assert.Contains("new System.Windows.Media.PathGeometry()", code);
		Assert.Contains(".SetValue(System.Windows.Media.Animation.MatrixAnimationUsingPath.PathGeometryProperty, ",
			code);
	}

	[Fact]
	public void A_PathGeometry_in_a_button_trigger_storyboard_reaches_the_animation()
	{
		// The structure of WPF-Samples Animation/PathAnimations/MatrixAnimationUsingPathExample.xaml.
		string code = Gen("<Page " + Head + @" x:Class=""App.P""><Button>
<Button.RenderTransform><MatrixTransform x:Name=""myMatrixTransform"" /></Button.RenderTransform>
<Button.Triggers><EventTrigger RoutedEvent=""Button.Click""><BeginStoryboard><Storyboard>
<MatrixAnimationUsingPath Storyboard.TargetName=""myMatrixTransform"" Storyboard.TargetProperty=""Matrix""
	Duration=""0:0:5"" RepeatBehavior=""Forever"" AutoReverse=""True"">
<MatrixAnimationUsingPath.PathGeometry><PathGeometry Figures=""M 10,100 C 35,0 135,0 160,100"" />
</MatrixAnimationUsingPath.PathGeometry></MatrixAnimationUsingPath>
</Storyboard></BeginStoryboard></EventTrigger></Button.Triggers></Button></Page>", sources: new[] { Stub });

		Assert.Contains("MatrixAnimationUsingPath.PathGeometryProperty, __e", code);
		AssertCompiles(code, Stub);
	}

	[Fact]
	public void A_float_property_of_an_animation_property_element_gets_a_float_literal()
	{
		// WPF-Samples Animation/OpacityAnimation: <ColorAnimation.By><Color ScA="-1" .../></ColorAnimation.By>.
		string code = Gen("<Page " + Head + @" x:Class=""App.P""><Page.Resources><Storyboard x:Key=""sb"">
<ColorAnimation Storyboard.TargetName=""r"" Storyboard.TargetProperty=""Color"" Duration=""0:0:5"">
<ColorAnimation.By><Color ScA=""-1"" ScR=""0"" ScG=""0.5"" ScB=""0"" /></ColorAnimation.By></ColorAnimation>
</Storyboard></Page.Resources><Rectangle><Rectangle.Fill><SolidColorBrush x:Name=""r"" /></Rectangle.Fill>
</Rectangle></Page>", sources: new[] { Stub });

		Assert.Contains("ColorAnimation.ByProperty", code);
		Assert.DoesNotContain(".ScA = -1.0;", code);
		AssertCompiles(code, Stub);
	}
}
