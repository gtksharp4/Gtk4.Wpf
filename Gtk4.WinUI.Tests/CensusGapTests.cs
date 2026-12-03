using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Members added to close census gaps (docs/winui/census.md).</summary>
public class CensusGapTests : GtkTestBase
{
	[Fact]
	public void FlowDirection_defaults_to_LeftToRight_and_is_inherited_by_children()
	{
		Run(() =>
		{
			var parent = new StackPanel();
			var child = new Button();
			parent.Children.Add(child);
			Assert.Equal(FlowDirection.LeftToRight, parent.FlowDirection);
			parent.FlowDirection = FlowDirection.RightToLeft;
			Assert.Equal(FlowDirection.RightToLeft, parent.FlowDirection);
			Assert.Equal(FlowDirection.RightToLeft, child.FlowDirection);
			parent.FlowDirection = FlowDirection.LeftToRight;
			Assert.Equal(FlowDirection.LeftToRight, child.FlowDirection);
		});
	}

	[Fact]
	public void ActualSize_is_zero_before_layout_and_matches_ActualWidth_and_Height_after_it()
	{
		Run(() =>
		{
			var button = new Button { Width = 120, Height = 40 };
			Assert.Equal(System.Numerics.Vector2.Zero, button.ActualSize);
			using var h = new LayoutHarness(button, 300, 100);
			Assert.True(LayoutHarness.Pump(() => button.ActualWidth > 0));
			Assert.Equal((float)button.ActualWidth, button.ActualSize.X);
			Assert.Equal((float)button.ActualHeight, button.ActualSize.Y);
			Assert.Equal(120f, button.ActualSize.X);
			Assert.Equal(40f, button.ActualSize.Y);
		});
	}
}
