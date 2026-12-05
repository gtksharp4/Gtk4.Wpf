using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Transforms, manipulation modes and RenderTransformOrigin written in XAML.</summary>
public class TransformMarkupTests : GtkTestBase
{
	const string Code = "namespace GenApp { public sealed partial class Sample { public Sample() { InitializeComponent(); } } }";

	const string Transforms = @"
<Grid>
	<Border x:Name=""Box"" RenderTransformOrigin=""0.5,0.5"" ManipulationMode=""TranslateX,TranslateY"">
		<Border.RenderTransform>
			<TransformGroup>
				<ScaleTransform ScaleX=""2"" ScaleY=""3""/>
				<RotateTransform Angle=""90""/>
				<TranslateTransform X=""10"" Y=""20""/>
				<SkewTransform AngleX=""10""/>
			</TransformGroup>
		</Border.RenderTransform>
	</Border>
	<Border x:Name=""Moved"">
		<Border.RenderTransform>
			<CompositeTransform TranslateX=""5"" Rotation=""45"" ScaleX=""0.5""/>
		</Border.RenderTransform>
	</Border>
</Grid>";

	const string MatrixXaml = @"
<Border x:Name=""Box"" ManipulationMode=""All"">
	<Border.RenderTransform>
		<MatrixTransform Matrix=""1,0,0,1,7,9""/>
	</Border.RenderTransform>
</Border>";

	[Fact]
	public void Property_element_transforms_attribute_origin_and_manipulation_mode_load_from_XAML()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(Transforms), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var box = (Border)page.FindName("Box");
			var group = Assert.IsType<TransformGroup>(box.RenderTransform);
			Assert.Equal(4, group.Children.Count);
			Assert.Equal(2.0, ((ScaleTransform)group.Children[0]).ScaleX);
			Assert.Equal(90.0, ((RotateTransform)group.Children[1]).Angle);
			Assert.Equal(20.0, ((TranslateTransform)group.Children[2]).Y);
			Assert.Equal(new Windows.Foundation.Point(0.5, 0.5), box.RenderTransformOrigin);
			Assert.Equal(ManipulationModes.TranslateX | ManipulationModes.TranslateY, box.ManipulationMode);
			var moved = (Border)page.FindName("Moved");
			var composite = Assert.IsType<CompositeTransform>(moved.RenderTransform);
			Assert.Equal(5.0, composite.TranslateX);
			Assert.Equal(45.0, composite.Rotation);
		});
	}

	[Fact]
	public void A_MatrixTransform_matrix_attribute_loads_from_XAML()
	{
		var type = GeneratedPage.Build(GeneratedPage.Xaml(MatrixXaml), Code);
		Run(() =>
		{
			var page = (Page)Activator.CreateInstance(type)!;
			var box = (Border)page.FindName("Box");
			var matrix = Assert.IsType<MatrixTransform>(box.RenderTransform).Matrix;
			Assert.Equal(new Matrix(1, 0, 0, 1, 7, 9), matrix);
			Assert.Equal(ManipulationModes.All, box.ManipulationMode);
		});
	}
}
