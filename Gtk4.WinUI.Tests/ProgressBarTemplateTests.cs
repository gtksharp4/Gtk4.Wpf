using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The ProgressBar is drawn by its Fluent template: a 1 px track and a 3 px rounded indicator.</summary>
public class ProgressBarTemplateTests : GtkTestBase
{
	static Border Part(ProgressBar bar, string name) =>
		(Border)FrameworkElement.FindNameIn(bar.TemplateRoot!, name)!;

	[Fact]
	public void The_bar_is_3_high_with_a_1_px_track()
	{
		Run(() =>
		{
			var bar = new ProgressBar { Value = 40, Width = 240 };
			using var harness = new LayoutHarness(new StackPanel { Children = { bar } }, 300, 60);
			Assert.Equal(3, harness.Allocation(bar).Height, 1);
			Assert.Equal(1, harness.Allocation(Part(bar, "ProgressBarTrack")).Height, 1);
			Assert.Equal(3, harness.Allocation(Part(bar, "DeterminateProgressBarIndicator")).Height, 1);
		});
	}

	[Theory]
	[InlineData(0, 0)]
	[InlineData(40, 96)]
	[InlineData(100, 240)]
	public void The_indicator_is_the_values_share_of_the_bar(double value, double width)
	{
		Run(() =>
		{
			var bar = new ProgressBar { Value = value, Width = 240 };
			using var harness = new LayoutHarness(new StackPanel { Children = { bar } }, 300, 60);
			Assert.True(LayoutHarness.Pump(() => System.Math.Abs(Part(bar, "DeterminateProgressBarIndicator").Width - width) < 1),
				$"width {Part(bar, "DeterminateProgressBarIndicator").Width}");
			bar.Value = 50;
			Assert.Equal(120, Part(bar, "DeterminateProgressBarIndicator").Width, 1);
			bar.Maximum = 200;
			Assert.Equal(60, Part(bar, "DeterminateProgressBarIndicator").Width, 1);
		});
	}

	[Fact]
	public void An_indeterminate_bar_sweeps_a_segment_and_stops_when_determinate_again()
	{
		Run(() =>
		{
			var bar = new ProgressBar { IsIndeterminate = true, Width = 240 };
			using var harness = new LayoutHarness(new StackPanel { Children = { bar } }, 300, 60);
			var segment = Part(bar, "IndeterminateProgressBarIndicator");
			Assert.Equal(Visibility.Visible, segment.Visibility);
			Assert.Equal(Visibility.Collapsed, Part(bar, "DeterminateProgressBarIndicator").Visibility);
			Assert.True(LayoutHarness.Pump(() => bar.IsSweeping), "The sweep did not start.");
			var first = segment.Margin.Left;
			Assert.True(LayoutHarness.Pump(() => segment.Margin.Left != first), "The segment did not move.");
			bar.IsIndeterminate = false;
			Assert.False(bar.IsSweeping);
			Assert.Equal(Visibility.Collapsed, segment.Visibility);
		});
	}
}
